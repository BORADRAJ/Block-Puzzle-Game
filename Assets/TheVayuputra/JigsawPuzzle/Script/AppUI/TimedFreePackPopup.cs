using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// The timed reward shown after the Offers popup is dismissed. Coins are granted only
    /// after the rewarded-ad SDK calls its earned-reward callback.
    /// </summary>
    public sealed class TimedFreePackPopup : MonoBehaviour
    {
        private const int RewardCoins = 100;
        private const string ButtonText = "GET FREE COINS";

        private AppPopupHost host;
        private Button watchButton;
        private TextMeshProUGUI watchLabel;
        private bool adPending;

        public static void Show(AppPopupHost host)
        {
            if (host == null)
                return;

            GameObject existing = host.Get(AppPopupId.FreePack);
            if (existing == null)
            {
                existing = new GameObject("TimedFreePackPopup", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                existing.transform.SetParent(host.PopupLayer, false);
                TimedFreePackPopup popup = existing.AddComponent<TimedFreePackPopup>();
                popup.host = host;
                popup.Build();
                host.Register(AppPopupId.FreePack, existing);
            }

            host.Open(AppPopupId.FreePack);
        }

        /// <summary>The popup object is reused: every opening starts with a working button.</summary>
        private void OnEnable()
        {
            if (watchButton == null || adPending)
                return;
            watchButton.interactable = true;
            SetButtonText(ButtonText);
        }

        private void Build()
        {
            RectTransform panel = RuntimePopupKit.BuildFrame(transform, "FREE PACK", 1000f, 1190f,
                () => host.Close(AppPopupId.FreePack));

            Image sack = UiKit.MakeImage("CoinSack", panel, UiKit.LoadSprite("UI/Coins/coin_sack"), Color.white);
            sack.preserveAspect = true;
            RuntimePopupKit.FromTop(sack.rectTransform, 0f, 392f, 420f, 440f);

            TextMeshProUGUI body = RuntimePopupKit.InkText("Message", panel,
                "Watch a recommended ad\nto get " + RewardCoins + " coins FREE", 76f, TextAlignmentOptions.Center);
            body.lineSpacing = -48f;
            body.characterSpacing = -2f;
            RuntimePopupKit.FromTop(body.rectTransform, 0f, 728f, 880f, 200f);

            BuildButton(panel);
            RuntimePopupKit.AddEntrance(panel);
        }

        private void BuildButton(RectTransform panel)
        {
            watchButton = RuntimePopupKit.GlossyButton("WatchAdButton", panel, 0f, 988f, 778f, 216f, "free-pack-button",
                new Color32(170, 44, 236, 255), new Color32(118, 24, 182, 255), new Color32(188, 92, 248, 255),
                new Color32(78, 8, 142, 255), 18f);
            watchButton.onClick.AddListener(WatchAd);
            RectTransform button = (RectTransform)watchButton.transform;

            Image glint = UiKit.MakeImage("Glint", button, UiKit.Rounded("free-pack-glint", 32, 8, Color.white, Color.white,
                Color.white, 0, false), new Color(1f, 1f, 1f, 0.55f));
            UiKit.Place(glint.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -36f), new Vector2(34f, 16f));
            glint.rectTransform.localEulerAngles = new Vector3(0f, 0f, 42f);

            Image clapper = UiKit.MakeImage("AdIcon", button, UiKit.LoadSprite("UI/Coins/ad_clapper"), Color.white);
            clapper.preserveAspect = true;
            UiKit.Place(clapper.rectTransform, new Vector2(0f, 0.5f), new Vector2(122f, 6f), new Vector2(162f, 162f));

            watchLabel = RuntimePopupKit.ButtonLabel(button, ButtonText, 78f);
            UiKit.Box(watchLabel.rectTransform, 0.262f, 0.14f, 0.958f, 0.94f);
        }

        private void WatchAd()
        {
            if (adPending)
                return;
            if (AdsManagerBase.Instance == null || !AdsManagerBase.Instance.IsReadyRewarded())
            {
                SetButtonText("NO AD AVAILABLE");
                return;
            }

            adPending = true;
            watchButton.interactable = false;
            SetButtonText("LOADING AD...");
            bool rewarded = false;
            bool started = AdsManagerBase.Instance.ShowRewarded(() => rewarded = true, () =>
            {
                adPending = false;
                if (!rewarded)
                {
                    watchButton.interactable = true;
                    SetButtonText(ButtonText);
                    return;
                }

                CoinCollectionManager.Collect(RewardCoins, (RectTransform)watchButton.transform,
                    () => host.Close(AppPopupId.FreePack));
            });

            if (!started)
            {
                adPending = false;
                watchButton.interactable = true;
                SetButtonText("NO AD AVAILABLE");
            }
        }

        private void SetButtonText(string text)
        {
            if (watchLabel != null)
                watchLabel.text = text;
        }
    }
}
