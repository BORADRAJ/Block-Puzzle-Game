using System;
using System.Collections;
using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Single entry point for interstitial ads. Every placement (next level,
    /// level exit, level failed, play-time) goes through here so the rules live
    /// in one place. No ad is shown on level completion itself: the next-level
    /// ad plays only after the player taps NEXT, behind the loading screen.
    /// </summary>
    public static class InterstitialAds
    {
        /// <summary>
        /// Shortest allowed gap between two interstitials (Remote Config "IntertitialTimeInSec"). Stops two ads
        /// from appearing back to back, for example a play-time ad followed a few seconds later by the next-level ad.
        /// </summary>
        public static float MinSecondsBetweenAds => RemoteAdConfig.InterstitialIntervalSeconds;

        private static float lastShownAt = float.NegativeInfinity;

        /// <summary>Why no interstitial may show right now, or null. Used for logs and the debug view.</summary>
        public static string LastSkipReason { get; private set; }

        /// <summary>True when an interstitial could be shown right now.</summary>
        public static bool IsAvailable()
        {
            LastSkipReason = CheckAvailability();
            return LastSkipReason == null;
        }

        private static string CheckAvailability()
        {
            if (AdsManagerBase.Instance == null)
                return "no ads manager";

            // Remote Config: global switch and the first-launch rule.
            string remoteBlock = RemoteAdConfig.InterstitialBlockReason;
            if (remoteBlock != null)
                return remoteBlock;

            float now = Time.realtimeSinceStartup;
            if (now < lastShownAt)
                lastShownAt = float.NegativeInfinity; // Editor play session restarted.

            float gap = MinSecondsBetweenAds;
            if (now - lastShownAt < gap)
                return "interval (" + gap + "s since the last interstitial)";

            // Never stack on another full-screen ad, and keep the same gap after any of them closes (for example
            // the Level Completed "watch ad for bonus coins" rewarded ad right before NEXT).
            if (AdsManagerBase.IsFullscreenAdShowing)
                return "another full-screen ad is open";
            float lastClosed = AdsManagerBase.LastFullscreenClosedAt;
            if (lastClosed <= now && now - lastClosed < gap)
                return "interval (" + gap + "s since the last full-screen ad)";

            return AdsManagerBase.Instance.IsReadyInterstitial() ? null : "no interstitial loaded";
        }

        /// <summary>
        /// Shows an interstitial if one is available. <paramref name="onFinished"/>
        /// always runs exactly once: after the ad closes, or immediately when no
        /// ad was shown.
        /// </summary>
        public static bool TryShow(string placement, Action onFinished = null)
        {
            if (!IsAvailable())
            {
                Debug.Log("[Interstitial] " + placement + " skipped: " + LastSkipReason);
                Report("INTERSTITIAL_SKIPPED", placement);
                onFinished?.Invoke();
                return false;
            }

            lastShownAt = Time.realtimeSinceStartup;
            Debug.Log("[Interstitial] " + placement + " shown");
            Report("INTERSTITIAL_SHOWN", placement);

            bool finished = false;
            Action finishOnce = () =>
            {
                if (finished)
                    return;
                finished = true;
                onFinished?.Invoke();
            };

            if (!AdsManagerBase.Instance.ShowInterstitial(finishOnce))
            {
                finishOnce();
                return false;
            }

            return true;
        }

        /// <summary>
        /// Longest time the game keeps waiting, while it is running, for an ad's close callback. On Android the
        /// game is paused while the ad covers it, so this only counts time the player could otherwise be stuck.
        /// </summary>
        public const float MaxActiveWaitSeconds = 45f;

        /// <summary>
        /// Once the game is back in focus after an ad, how long the close callback still gets before the game
        /// carries on without it.
        /// </summary>
        public const float CloseCallbackGraceSeconds = 2f;

        /// <summary>
        /// Coroutine form of <see cref="TryShow"/>: shows an interstitial if one is available and eligible, then
        /// waits until it has closed. Returns at once when no ad is shown, and never waits forever: a missing
        /// close callback or a failed show ends the wait so a loading screen can always continue.
        /// </summary>
        public static IEnumerator ShowAndWait(string placement)
        {
            bool finished = false;
            if (!TryShow(placement, () => finished = true))
                yield break; // unavailable, capped or failed to start: onFinished already ran

            float activeWait = 0f;
            bool lostFocus = false;
            float refocusedFor = 0f;
            while (!finished)
            {
                // Clamp each frame so the jump in time after the app resumes does not count as waiting.
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                activeWait += dt;

                if (!Application.isFocused)
                {
                    lostFocus = true;
                    refocusedFor = 0f;
                }
                else if (lostFocus)
                {
                    refocusedFor += dt;
                    if (refocusedFor >= CloseCallbackGraceSeconds)
                    {
                        Debug.LogWarning("[InterstitialAds] " + placement + ": no close callback after the ad; continuing.");
                        break;
                    }
                }

                if (activeWait >= MaxActiveWaitSeconds)
                {
                    Debug.LogWarning("[InterstitialAds] " + placement + ": ad did not close in time; continuing.");
                    break;
                }

                yield return null;
            }
        }

        private static void Report(string eventName, string placement)
        {
            GameManager.Instance?.ReportEvent(
                eventName,
                new Dictionary<string, string> { { "Placement", placement } });
        }
    }
}
