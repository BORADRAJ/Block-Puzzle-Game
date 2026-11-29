package com.playcity.cloudsave;

import android.app.Activity;
import android.app.AlarmManager;
import android.app.Application;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.drawable.BitmapDrawable;
import android.graphics.drawable.Drawable;
import android.os.Build;
import android.os.Bundle;
import android.provider.Settings;
import android.util.Log;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.Calendar;
import java.util.Random;
import java.util.TimeZone;

/**
 * Three daily local reminders (morning, afternoon, evening) at fixed local times. Each slot is a single inexact,
 * Doze-safe alarm (no exact-alarm permission) that re-arms itself for the next day when it fires, so the schedule
 * follows time zone and clock changes. Reboots and app updates re-arm through {@link DailyNotificationReceiver}.
 * Nothing runs in the background between alarms.
 */
public final class DailyNotifications {
    static final String TAG = "DailyNotify";
    static final String ACTION_FIRE = "com.playcity.cloudsave.DAILY_NOTIFICATION";
    static final String EXTRA_SLOT = "daily_slot";
    static final String EXTRA_AT = "daily_at";
    /** Set on the activity intent when the game was opened from a reminder. */
    public static final String EXTRA_OPENED = "opened_from_daily_notification";

    private static final String PREFS = "daily_notifications";
    private static final String CHANNEL = "daily_reminders";
    // A reminder that arrives this late (device off or asleep at the time) is skipped instead of shown out of place.
    // (Normal delivery is at most ~1 hour late: the Doze-safe alarm's window.)
    private static final long LATE_LIMIT_MS = 90L * 60 * 1000;
    private static final long WINDOW_MS = 10L * 60 * 1000;

    private static volatile boolean foreground;

    private DailyNotifications() {
    }

    // ---------------------------------------------------------------- called from Unity

    /**
     * Stores the reminder texts and (re)arms every slot. Config JSON:
     * {"channelName":..,"channelDescription":..,"slots":[{"id":1,"hour":10,"minute":0,"messages":[["title","body"],..]},..]}
     * Calling it again replaces the previous schedule (same alarm per slot), so there are never duplicates.
     */
    public static boolean schedule(Context context, String configJson) {
        Context app = context.getApplicationContext();
        try {
            new JSONObject(configJson); // reject a broken config before replacing the old one
        } catch (Exception e) {
            Log.w(TAG, "Bad config", e);
            return false;
        }
        cancelAlarms(app); // drop slots the new config no longer has
        prefs(app).edit().putString("config", configJson).putBoolean("enabled", true).apply();
        createChannel(app);
        armAll(app);
        return true;
    }

    /** Turns the reminders off: no alarm stays armed and nothing already shown is left in the shade. */
    public static void cancelAll(Context context) {
        Context app = context.getApplicationContext();
        prefs(app).edit().putBoolean("enabled", false).apply();
        cancelAlarms(app);
        NotificationManager manager = (NotificationManager) app.getSystemService(Context.NOTIFICATION_SERVICE);
        if (manager != null) {
            for (int id : slotIds(app))
                manager.cancel(id);
        }
    }

    private static boolean tracking;
    private static int started;

    /**
     * Starts following whether any of the game's screens (game, ads, sign-in) is visible, so a reminder due while
     * the player is playing is not shown. Call once from the running game.
     */
    public static synchronized void init(Activity activity) {
        if (tracking)
            return;
        tracking = true;
        started = 1; // the calling activity is already on screen
        foreground = true;
        activity.getApplication().registerActivityLifecycleCallbacks(new Application.ActivityLifecycleCallbacks() {
            @Override
            public void onActivityStarted(Activity a) {
                synchronized (DailyNotifications.class) {
                    started++;
                    foreground = true;
                }
            }

            @Override
            public void onActivityStopped(Activity a) {
                synchronized (DailyNotifications.class) {
                    started = Math.max(0, started - 1);
                    foreground = started > 0;
                }
            }

            @Override
            public void onActivityCreated(Activity a, Bundle b) {
            }

            @Override
            public void onActivityResumed(Activity a) {
            }

            @Override
            public void onActivityPaused(Activity a) {
            }

            @Override
            public void onActivitySaveInstanceState(Activity a, Bundle b) {
            }

            @Override
            public void onActivityDestroyed(Activity a) {
            }
        });
    }

    /** False when the player (or Android 13's permission) has blocked this app's notifications in system settings. */
    public static boolean systemAllows(Context context) {
        NotificationManager manager = (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE);
        if (manager == null || !manager.areNotificationsEnabled())
            return false;
        if (Build.VERSION.SDK_INT >= 26) {
            NotificationChannel channel = manager.getNotificationChannel(CHANNEL);
            return channel == null || channel.getImportance() != NotificationManager.IMPORTANCE_NONE;
        }
        return true;
    }

    /** Opens this app's notification page in system settings. */
    public static void openSystemSettings(Activity activity) {
        try {
            Intent intent;
            if (Build.VERSION.SDK_INT >= 26) {
                intent = new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS)
                        .putExtra(Settings.EXTRA_APP_PACKAGE, activity.getPackageName());
            } else {
                intent = new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS)
                        .setData(android.net.Uri.parse("package:" + activity.getPackageName()));
            }
            activity.startActivity(intent);
        } catch (RuntimeException e) {
            Log.w(TAG, "Settings page unavailable", e);
        }
    }

    /** Returns the slot id when this launch (or resume) came from a reminder tap, once; 0 otherwise. */
    public static int consumeOpened(Activity activity) {
        Intent intent = activity.getIntent();
        if (intent == null || !intent.hasExtra(EXTRA_OPENED))
            return 0;
        int slot = intent.getIntExtra(EXTRA_OPENED, 0);
        intent.removeExtra(EXTRA_OPENED);
        return slot;
    }

    /** Next planned time of every armed slot, for checks: {"1":1764219600000,...}. */
    public static String describe(Context context) {
        SharedPreferences p = prefs(context.getApplicationContext());
        JSONObject out = new JSONObject();
        try {
            out.put("enabled", p.getBoolean("enabled", false));
            for (int id : slotIds(context))
                out.put(String.valueOf(id), p.getLong("next_" + id, 0));
        } catch (Exception ignored) {
        }
        return out.toString();
    }

    // ---------------------------------------------------------------- alarms

    static void armAll(Context app) {
        if (!prefs(app).getBoolean("enabled", false))
            return;
        JSONArray slots = slots(app);
        for (int i = 0; i < slots.length(); i++) {
            JSONObject slot = slots.optJSONObject(i);
            if (slot != null)
                arm(app, slot.optInt("id"), slot.optInt("hour"), slot.optInt("minute"));
        }
    }

    static void arm(Context app, int id, int hour, int minute) {
        AlarmManager alarms = (AlarmManager) app.getSystemService(Context.ALARM_SERVICE);
        if (alarms == null || id == 0)
            return;
        TimeZone.setDefault(null); // pick up a time zone change made while this process was alive
        Calendar next = Calendar.getInstance();
        next.set(Calendar.HOUR_OF_DAY, hour);
        next.set(Calendar.MINUTE, minute);
        next.set(Calendar.SECOND, 0);
        next.set(Calendar.MILLISECOND, 0);
        if (next.getTimeInMillis() <= System.currentTimeMillis() + 60_000L)
            next.add(Calendar.DAY_OF_YEAR, 1);
        long at = next.getTimeInMillis();
        // Two inexact alarms per reminder (no SCHEDULE_EXACT_ALARM permission): a 10-minute window for normal use, and a
        // Doze-safe one (Android gives it up to an hour) for a phone in deep sleep. Whichever fires first shows the
        // reminder and re-arms both for the next day, which replaces the other one, so it is never shown twice.
        alarms.setWindow(AlarmManager.RTC_WAKEUP, at, WINDOW_MS, alarmIntent(app, id, at, false));
        if (Build.VERSION.SDK_INT >= 23)
            alarms.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, at, alarmIntent(app, id, at, true));
        prefs(app).edit().putLong("next_" + id, at).apply();
    }

    private static void cancelAlarms(Context app) {
        AlarmManager alarms = (AlarmManager) app.getSystemService(Context.ALARM_SERVICE);
        SharedPreferences.Editor edit = prefs(app).edit();
        for (int id : slotIds(app)) {
            if (alarms != null) {
                alarms.cancel(alarmIntent(app, id, 0, false));
                alarms.cancel(alarmIntent(app, id, 0, true));
            }
            edit.remove("next_" + id);
        }
        edit.apply();
    }

    private static PendingIntent alarmIntent(Context app, int id, long at, boolean dozeSafe) {
        Intent intent = new Intent(app, DailyNotificationReceiver.class).setAction(ACTION_FIRE)
                .putExtra(EXTRA_SLOT, id).putExtra(EXTRA_AT, at);
        int request = dozeSafe ? id + 500 : id;
        return PendingIntent.getBroadcast(app, request, intent, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }

    // ---------------------------------------------------------------- firing

    /** An alarm went off: show the slot's reminder (unless it would be out of place) and arm tomorrow's. */
    static void fire(Context app, int id, long plannedAt) {
        SharedPreferences p = prefs(app);
        if (!p.getBoolean("enabled", false))
            return;
        JSONObject slot = slot(app, id);
        if (slot == null)
            return;
        // The pair's second alarm, if it was already on its way: this reminder has been handled.
        if (plannedAt > 0 && p.getLong("handled_" + id, 0) == plannedAt)
            return;
        p.edit().putLong("handled_" + id, plannedAt).apply();
        arm(app, id, slot.optInt("hour"), slot.optInt("minute"));

        long late = System.currentTimeMillis() - plannedAt;
        if (foreground) {
            Log.i(TAG, "Slot " + id + " skipped: the game is on screen");
            return;
        }
        if (plannedAt > 0 && late > LATE_LIMIT_MS) {
            Log.i(TAG, "Slot " + id + " skipped: " + (late / 60000) + " min late");
            return;
        }
        if (!systemAllows(app)) {
            Log.i(TAG, "Slot " + id + " skipped: notifications are blocked");
            return;
        }
        show(app, id, slot);
    }

    private static void show(Context app, int id, JSONObject slot) {
        JSONArray messages = slot.optJSONArray("messages");
        if (messages == null || messages.length() == 0)
            return;
        // A different message than last time for this slot, picked at random.
        int count = messages.length();
        int last = prefs(app).getInt("last_" + id, -1);
        int pick = new Random().nextInt(count);
        if (count > 1 && pick == last)
            pick = (pick + 1 + new Random().nextInt(count - 1)) % count;
        prefs(app).edit().putInt("last_" + id, pick).apply();
        JSONArray message = messages.optJSONArray(pick);
        String title = message == null ? "" : message.optString(0);
        String body = message == null ? "" : message.optString(1);

        createChannel(app);
        Notification.Builder builder = Build.VERSION.SDK_INT >= 26
                ? new Notification.Builder(app, CHANNEL)
                : new Notification.Builder(app);
        builder.setSmallIcon(smallIcon(app))
                .setContentTitle(title)
                .setContentText(body)
                .setStyle(new Notification.BigTextStyle().bigText(body))
                .setAutoCancel(true)
                .setShowWhen(true)
                .setColor(0xFF8E2DE2)
                .setCategory(Notification.CATEGORY_REMINDER)
                .setContentIntent(openGame(app, id));
        Bitmap icon = appIcon(app);
        if (icon != null)
            builder.setLargeIcon(icon);
        if (Build.VERSION.SDK_INT < 26)
            builder.setPriority(Notification.PRIORITY_DEFAULT);

        NotificationManager manager = (NotificationManager) app.getSystemService(Context.NOTIFICATION_SERVICE);
        if (manager != null) {
            try {
                manager.notify(id, builder.build());
                Log.i(TAG, "Slot " + id + " shown");
            } catch (SecurityException e) {
                Log.w(TAG, "Not allowed to post", e); // permission withdrawn meanwhile
            }
        }
    }

    /** Brings the existing game forward (no second copy, saved progress untouched) and marks the tap. */
    private static PendingIntent openGame(Context app, int id) {
        Intent launch = app.getPackageManager().getLaunchIntentForPackage(app.getPackageName());
        ComponentName game = launch == null ? null : launch.getComponent();
        Intent intent = new Intent(Intent.ACTION_MAIN);
        if (game != null)
            intent.setComponent(game);
        else
            intent.setPackage(app.getPackageName());
        intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_SINGLE_TOP);
        intent.putExtra(EXTRA_OPENED, id);
        return PendingIntent.getActivity(app, 1000 + id, intent, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }

    // ---------------------------------------------------------------- helpers

    static void createChannel(Context app) {
        if (Build.VERSION.SDK_INT < 26)
            return;
        NotificationManager manager = (NotificationManager) app.getSystemService(Context.NOTIFICATION_SERVICE);
        if (manager == null)
            return;
        JSONObject config = config(app);
        String name = config.optString("channelName", "Daily Reminders");
        NotificationChannel channel = new NotificationChannel(CHANNEL, name, NotificationManager.IMPORTANCE_DEFAULT);
        channel.setDescription(config.optString("channelDescription", ""));
        channel.setShowBadge(true);
        manager.createNotificationChannel(channel); // updates the name/description; keeps the player's own choices
    }

    private static int smallIcon(Context app) {
        int id = app.getResources().getIdentifier("ic_stat_daily_puzzle", "drawable", app.getPackageName());
        return id != 0 ? id : app.getApplicationInfo().icon;
    }

    private static Bitmap appIcon(Context app) {
        try {
            Drawable d = app.getPackageManager().getApplicationIcon(app.getPackageName());
            if (d instanceof BitmapDrawable)
                return ((BitmapDrawable) d).getBitmap();
            int size = Math.max(1, Math.min(256, Math.max(d.getIntrinsicWidth(), d.getIntrinsicHeight())));
            Bitmap bitmap = Bitmap.createBitmap(size, size, Bitmap.Config.ARGB_8888);
            Canvas canvas = new Canvas(bitmap);
            d.setBounds(0, 0, size, size);
            d.draw(canvas);
            return bitmap;
        } catch (Exception e) {
            return null;
        }
    }

    private static SharedPreferences prefs(Context context) {
        return context.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
    }

    private static JSONObject config(Context app) {
        try {
            return new JSONObject(prefs(app).getString("config", "{}"));
        } catch (Exception e) {
            return new JSONObject();
        }
    }

    private static JSONArray slots(Context app) {
        JSONArray slots = config(app).optJSONArray("slots");
        return slots == null ? new JSONArray() : slots;
    }

    private static JSONObject slot(Context app, int id) {
        JSONArray slots = slots(app);
        for (int i = 0; i < slots.length(); i++) {
            JSONObject slot = slots.optJSONObject(i);
            if (slot != null && slot.optInt("id") == id)
                return slot;
        }
        return null;
    }

    private static int[] slotIds(Context app) {
        JSONArray slots = slots(app);
        int[] ids = new int[slots.length()];
        for (int i = 0; i < ids.length; i++) {
            JSONObject slot = slots.optJSONObject(i);
            ids[i] = slot == null ? 0 : slot.optInt("id");
        }
        return ids;
    }
}
