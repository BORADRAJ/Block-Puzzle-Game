package com.playcity.cloudsave;

import android.app.Activity;
import android.os.Build;
import android.util.Log;
import android.view.View;

import androidx.activity.ComponentActivity;
import androidx.activity.EdgeToEdge;
import androidx.core.view.ViewCompat;
import androidx.core.view.WindowInsetsCompat;

/**
 * Android 15 edge-to-edge for the Unity activity, the way Google asks for it: AndroidX {@link EdgeToEdge#enable}
 * (transparent system bars, content drawn behind them and the display cutout, on every Android version, without the
 * deprecated status/navigation bar colour calls). The game keeps its full-screen look; Unity reports the system bars
 * and cutout through Screen.safeArea, which the game's SafeAreaManager uses to keep buttons clear of them.
 */
public final class EdgeToEdgeSupport {
    private static final String TAG = "EdgeToEdge";
    private static boolean enabled;

    private EdgeToEdgeSupport() {
    }

    public static void enable(final Activity activity) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                if (enabled)
                    return;
                enabled = true;
                try {
                    if (activity instanceof ComponentActivity) {
                        EdgeToEdge.enable((ComponentActivity) activity);
                        Log.i(TAG, "EdgeToEdge.enable applied (API " + Build.VERSION.SDK_INT + ")");
                    } else {
                        Log.w(TAG, "Activity is not a ComponentActivity: " + activity.getClass().getName());
                    }
                    logInsets(activity);
                } catch (RuntimeException e) {
                    Log.w(TAG, "Edge-to-edge could not be applied", e);
                }
            }
        });
    }

    /** One log line with the system bar, cutout and gesture insets, for device checks. */
    private static void logInsets(Activity activity) {
        View root = activity.getWindow().getDecorView();
        WindowInsetsCompat insets = ViewCompat.getRootWindowInsets(root);
        if (insets == null)
            return;
        Log.i(TAG, "Insets: systemBars=" + insets.getInsets(WindowInsetsCompat.Type.systemBars())
                + " cutout=" + insets.getInsets(WindowInsetsCompat.Type.displayCutout())
                + " gestures=" + insets.getInsets(WindowInsetsCompat.Type.systemGestures()));
    }
}
