using System;
using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Single entry point for interstitial ads. Every placement (level complete,
    /// level exit, level failed, play-time) goes through here so the rules live
    /// in one place.
    /// </summary>
    public static class InterstitialAds
    {
        /// <summary>
        /// Shortest allowed gap between two interstitials. Stops two ads from
        /// appearing back to back, for example a play-time ad followed a few
        /// seconds later by the level-complete ad.
        /// </summary>
        public const float MinSecondsBetweenAds = 30f;

        private static float lastShownAt = float.NegativeInfinity;

        /// <summary>True when an interstitial could be shown right now.</summary>
        public static bool IsAvailable()
        {
            if (AdsManagerBase.Instance == null)
                return false;

            float now = Time.realtimeSinceStartup;
            if (now < lastShownAt)
                lastShownAt = float.NegativeInfinity; // Editor play session restarted.

            if (now - lastShownAt < MinSecondsBetweenAds)
                return false;

            return AdsManagerBase.Instance.IsReadyInterstitial();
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
                Report("INTERSTITIAL_SKIPPED", placement);
                onFinished?.Invoke();
                return false;
            }

            lastShownAt = Time.realtimeSinceStartup;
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

        private static void Report(string eventName, string placement)
        {
            GameManager.Instance?.ReportEvent(
                eventName,
                new Dictionary<string, string> { { "Placement", placement } });
        }
    }
}
