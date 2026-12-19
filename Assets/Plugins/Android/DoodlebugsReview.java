// DoodlebugsReview.java
// Google Play In-App Review for Doodlebugs Revival (Prompts/39). Called from
// StoreReview.cs once its rules allow a request; Play decides whether the
// rating sheet actually shows and draws it itself. Failures are logged only:
// the game never learns whether the player rated.

package com.doodlebugs.review;

import android.app.Activity;
import android.util.Log;

import com.google.android.play.core.review.ReviewInfo;
import com.google.android.play.core.review.ReviewManager;
import com.google.android.play.core.review.ReviewManagerFactory;

public final class DoodlebugsReview {

    private static final String TAG = "DoodlebugsReview";

    private DoodlebugsReview() {}

    public static void request(final Activity activity) {
        activity.runOnUiThread(() -> {
            try {
                final ReviewManager manager = ReviewManagerFactory.create(activity);
                manager.requestReviewFlow().addOnCompleteListener(task -> {
                    if (!task.isSuccessful()) {
                        Log.w(TAG, "requestReviewFlow failed", task.getException());
                        return;
                    }
                    ReviewInfo info = task.getResult();
                    manager.launchReviewFlow(activity, info);
                });
            } catch (Exception e) {
                Log.w(TAG, "in-app review unavailable", e);
            }
        });
    }
}
