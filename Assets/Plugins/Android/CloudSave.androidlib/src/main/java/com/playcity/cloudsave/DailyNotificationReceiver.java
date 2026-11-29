package com.playcity.cloudsave;

import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.util.Log;

/**
 * Shows a due daily reminder, and re-arms the schedule after a reboot, an app update, or a clock / time zone change
 * (alarms are planned in local time, so those changes move them).
 */
public final class DailyNotificationReceiver extends BroadcastReceiver {
    @Override
    public void onReceive(Context context, Intent intent) {
        if (intent == null || intent.getAction() == null)
            return;
        Context app = context.getApplicationContext();
        String action = intent.getAction();
        try {
            if (DailyNotifications.ACTION_FIRE.equals(action)) {
                DailyNotifications.fire(app, intent.getIntExtra(DailyNotifications.EXTRA_SLOT, 0),
                        intent.getLongExtra(DailyNotifications.EXTRA_AT, 0L));
            } else {
                Log.i(DailyNotifications.TAG, "Re-arming after " + action);
                DailyNotifications.armAll(app);
            }
        } catch (RuntimeException e) {
            Log.w(DailyNotifications.TAG, "Receiver failed for " + action, e);
        }
    }
}
