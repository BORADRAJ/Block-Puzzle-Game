package com.playcity.cloudsave;

import android.app.Activity;
import android.os.CancellationSignal;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;

import androidx.credentials.ClearCredentialStateRequest;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.ClearCredentialException;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.NoCredentialException;

import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;

import java.util.concurrent.Executor;

/** Google's sign-in sheet. Only a Google ID token is returned; no password or access token is ever seen here. */
public final class GoogleSignIn {
    private static final String TAG = "CloudSave";

    public interface Listener {
        void onResult(String idToken, String error);
    }

    private GoogleSignIn() {
    }

    // Activity.getMainExecutor needs Android 9; this works on every supported version.
    private static Executor mainThread() {
        final Handler handler = new Handler(Looper.getMainLooper());
        return handler::post;
    }

    public static void signIn(final Activity activity, final String webClientId, final Listener listener) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    open(activity, webClientId, listener);
                } catch (RuntimeException e) {
                    Log.w(TAG, "Sign-in could not start", e);
                    listener.onResult("", "failed");
                }
            }
        });
    }

    private static void open(Activity activity, String webClientId, final Listener listener) {
        GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(webClientId).build();
        GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(option).build();
        Executor executor = mainThread();
        CredentialManager.create(activity).getCredentialAsync(activity, request, new CancellationSignal(), executor,
                new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                    @Override
                    public void onResult(GetCredentialResponse response) {
                        Credential credential = response.getCredential();
                        if (credential instanceof CustomCredential
                                && GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
                            try {
                                listener.onResult(GoogleIdTokenCredential.createFrom(credential.getData()).getIdToken(), "");
                                return;
                            } catch (RuntimeException e) {
                                Log.w(TAG, "Unreadable Google credential", e);
                            }
                        }
                        listener.onResult("", "failed");
                    }

                    @Override
                    public void onError(GetCredentialException e) {
                        String message = e.getMessage() == null ? "" : e.getMessage();
                        Log.w(TAG, "Sign-in: " + e.getType() + " " + message);
                        // Google also reports set-up problems (e.g. "[16] Account reauth failed") as a cancellation:
                        // only a sheet closed by the player counts as cancelled.
                        boolean byPlayer = e instanceof GetCredentialCancellationException
                                && (message.isEmpty() || message.toLowerCase().contains("cancelled by the user"));
                        if (byPlayer) {
                            listener.onResult("", "cancelled");
                        } else if (e instanceof NoCredentialException) {
                            listener.onResult("", "no account: " + message);
                        } else {
                            listener.onResult("", "failed: " + e.getType() + " " + message);
                        }
                    }
                });
    }

    public static void signOut(final Activity activity) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    CredentialManager.create(activity).clearCredentialStateAsync(new ClearCredentialStateRequest(),
                            new CancellationSignal(), mainThread(),
                            new CredentialManagerCallback<Void, ClearCredentialException>() {
                                @Override
                                public void onResult(Void ignored) {
                                }

                                @Override
                                public void onError(ClearCredentialException e) {
                                    Log.w(TAG, "Sign-out: " + e.getMessage());
                                }
                            });
                } catch (RuntimeException e) {
                    Log.w(TAG, "Sign-out", e);
                }
            }
        });
    }
}
