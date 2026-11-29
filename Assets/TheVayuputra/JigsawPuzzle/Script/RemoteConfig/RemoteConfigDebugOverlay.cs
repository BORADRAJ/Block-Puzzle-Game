using UnityEngine;
using RC = JigsawPuzzleGame.FirebaseRemoteConfigManager;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Development builds only: tap the top-left corner of the screen 5 times quickly to show or hide the active
    /// Remote Config values on the device. Never created in release builds.
    /// </summary>
    public sealed class RemoteConfigDebugOverlay : MonoBehaviour
    {
        private const int TapsToToggle = 5;
        private const float TapWindowSeconds = 2f;

        private bool visible;
        private int taps;
        private float firstTapAt;
        private GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Application.isEditor || !Debug.isDebugBuild)
                return; // the Editor has Tools > Jigsaw > Remote Config
            GameObject go = new GameObject("RemoteConfigDebugOverlay");
            DontDestroyOnLoad(go);
            go.AddComponent<RemoteConfigDebugOverlay>();
        }

        private void Update()
        {
            if (!Input.GetMouseButtonDown(0))
                return;
            Vector2 p = Input.mousePosition;
            if (p.x > Screen.width * 0.15f || p.y < Screen.height * 0.88f)
                return;
            if (Time.unscaledTime - firstTapAt > TapWindowSeconds)
            {
                taps = 0;
                firstTapAt = Time.unscaledTime;
            }
            if (++taps >= TapsToToggle)
            {
                taps = 0;
                visible = !visible;
            }
        }

        private void OnGUI()
        {
            if (!visible)
                return;
            if (style == null)
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.Max(18, Screen.height / 70), wordWrap = true };

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("Remote Config  (" + RC.LastFetchStatus + ")");
            sb.AppendLine("first launch: " + RC.IsFirstSession);
            foreach (string key in RC.Keys.All)
                sb.AppendLine(key + " = " + RC.GetStringValue(key) + "  [" + RC.GetSource(key).ToString().ToLowerInvariant() + "]");
            sb.AppendLine();
            sb.AppendLine("interstitials: " + (RemoteAdConfig.InterstitialBlockReason ?? "on, " + RemoteAdConfig.InterstitialIntervalSeconds + " s"));
            sb.AppendLine("app open: " + (RemoteAdConfig.AppOpenBlockReason ?? "on"));
            sb.AppendLine("banner: " + (RemoteAdConfig.BannerAllowed ? "on" : "off"));
            sb.AppendLine("(tap the corner 5x to close)");
            GUI.Box(new Rect(10, 10, Screen.width - 20, Screen.height * 0.6f), sb.ToString(), style);
        }
    }
}
