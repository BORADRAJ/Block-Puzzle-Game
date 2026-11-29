package com.playcity.cloudsave;

import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.net.Uri;
import android.util.Log;

import com.google.android.play.core.review.ReviewInfo;
import com.google.android.play.core.review.ReviewManager;
import com.google.android.play.core.review.ReviewManagerFactory;

/**
 * Google Play's in-app review sheet, with the store page as the fallback. Google decides whether the sheet is
 * actually shown (quotas, install source), and never says whether a rating was given.
 */
public final class PlayReview {
    private static final String TAG = "PlayReview";

    public interface Listener {
        /** "launched" once the review flow has finished, or "failed: reason" when it could not run. */
        void onResult(String result);
    }

    private PlayReview() {
    }

    public static void request(final Activity activity, final Listener listener) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    final ReviewManager manager = ReviewManagerFactory.create(activity);
                    manager.requestReviewFlow().addOnCompleteListener(request -> {
                        if (!request.isSuccessful()) {
                            listener.onResult("failed: " + reason(request.getException()));
                            return;
                        }
                        ReviewInfo info = request.getResult();
                        manager.launchReviewFlow(activity, info).addOnCompleteListener(flow ->
                                listener.onResult(flow.isSuccessful() ? "launched" : "failed: " + reason(flow.getException())));
                    });
                } catch (RuntimeException e) {
                    Log.w(TAG, "Review flow could not start", e);
                    listener.onResult("failed: " + e);
                }
            }
        });
    }

    /** Opens the game's page in the Play Store app, or in the browser when the store app is missing. */
    public static void openStore(final Activity activity) {
        final String id = activity.getPackageName();
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                Intent store = new Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=" + id));
                store.setPackage("com.android.vending");
                store.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                try {
                    activity.startActivity(store);
                } catch (ActivityNotFoundException noStore) {
                    open(activity, "https://play.google.com/store/apps/details?id=" + id);
                }
            }
        });
    }

    /** Opens a web link: the matching app (e.g. Discord) when installed, otherwise the browser. */
    public static void openLink(final Activity activity, final String url) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                open(activity, url);
            }
        });
    }

    private static void open(Activity activity, String url) {
        try {
            Intent view = new Intent(Intent.ACTION_VIEW, Uri.parse(url));
            view.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(view);
        } catch (ActivityNotFoundException e) {
            Log.w(TAG, "Nothing can open " + url);
        }
    }

    private static String reason(Exception e) {
        return e == null ? "unknown" : e.getClass().getSimpleName() + " " + e.getMessage();
    }
}
