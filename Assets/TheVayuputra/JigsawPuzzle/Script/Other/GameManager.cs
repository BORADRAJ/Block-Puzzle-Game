using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace JigsawPuzzleGame
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        [SerializeField] private bool enableAnalyticsLog = true;
        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
        // --------------------------------------------------
        // ANALYTICS / REPORT EVENTS
        // --------------------------------------------------

        public void ReportEvent(string eventName)
        {
            if (!enableAnalyticsLog) return;

            if (enableAnalyticsLog)
                Debug.Log($"[Analytics] Event: {eventName}");

            // Example hooks (enable when needed)
            // Add YourAnalyticsSDK.TrackEvent(eventName);
        }
        public void ReportEvent(string eventName, Dictionary<string, string> data)
        {
            if (!enableAnalyticsLog) return;

            if (enableAnalyticsLog)
            {
                string dataLog = "";
                foreach (var pair in data)
                    dataLog += $"{pair.Key}:{pair.Value}, ";

                Debug.Log($"[Analytics] Event: {eventName} | Data: {dataLog}");
            }

            // Example hooks
            // Add YourAnalyticsSDK.TrackEvent(eventName, data);
        }

    }
}
