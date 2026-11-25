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

        private void Build()
        {
            RectTransform root = (RectTransform)transform;
            UiKit.Stretch(root);
            GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            Image panel = UiKit.MakeImage("Panel", transform,
                UiKit.Rounded("free-pack-panel", 256, 34, new Color32(255, 251, 237, 255), new Color32(255, 229, 191, 255),
                    new Color32(145, 57, 198, 255), 7, true), Color.white, true);
            RectTransform panelRect = panel.rectTransform;
            panelRect.anchorMin = new Vector2(0.055f, 0.18f);
            panelRect.anchorMax = new Vector2(0.945f, 0.80f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;

            Image plaque = UiKit.MakeImage("TitlePlaque", transform,
                UiKit.Rounded("free-pack-title", 256, 34, new Color32(190, 76, 247, 255), new Color32(103, 20, 172, 255),
                    new Color32(103, 30, 151, 255), 6, true), Color.white);
            RectTransform plaqueRect = plaque.rectTransform;
            plaqueRect.anchorMin = new Vector2(0.18f, 0.755f);
            plaqueRect.anchorMax = new Vector2(0.82f, 0.855f);
            plaqueRect.offsetMin = plaqueRect.offsetMax = Vector2.zero;
            TextMeshProUGUI title = UiKit.MakeText("Title", plaque.transform, "FREE PACK", 86f, Color.white, TextAlignmentOptions.Center);
            title.font = UiKit.BoldFont;
            title.fontStyle = FontStyles.Normal;
            UiKit.Stretch(title.rectTransform, 8f);

            CreateCoinCluster(panel.transform);

            TextMeshProUGUI body = UiKit.MakeText("Message", panel.transform,
                "Watch a rewarded ad\nto get 100 coins FREE", 52f, new Color32(76, 25, 93, 255), TextAlignmentOptions.Center, false);
            body.font = UiKit.BoldFont;
            body.fontStyle = FontStyles.Normal;
            body.lineSpacing = -18f;
            body.rectTransform.anchorMin = new Vector2(0.08f, 0.29f);
            body.rectTransform.anchorMax = new Vector2(0.92f, 0.43f);
            body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;

            Image rewardButton = UiKit.MakeImage("WatchAdButton", panel.transform,
                UiKit.Rounded("free-pack-button", 256, 34, new Color32(195, 72, 247, 255), new Color32(109, 23, 172, 255),
                    new Color32(86, 20, 130, 255), 7, true), Color.white, true);
            RectTransform rewardRect = rewardButton.rectTransform;
            rewardRect.anchorMin = new Vector2(0.12f, 0.075f);
            rewardRect.anchorMax = new Vector2(0.88f, 0.235f);
            rewardRect.offsetMin = rewardRect.offsetMax = Vector2.zero;
            watchButton = rewardButton.gameObject.AddComponent<Button>();
            watchButton.targetGraphic = rewardButton;
            watchButton.onClick.AddListener(WatchAd);
            watchLabel = UiKit.MakeText("Label", rewardButton.transform, "GET FREE COINS", 54f, Color.white, TextAlignmentOptions.Center);
            watchLabel.font = UiKit.BoldFont;
            watchLabel.fontStyle = FontStyles.Normal;
            UiKit.Stretch(watchLabel.rectTransform, 12f);

            Image closeImage = UiKit.MakeImage("Close", transform, UiKit.SoftCircle(), new Color32(238, 48, 51, 255), true);
            RectTransform closeRect = closeImage.rectTransform;
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.91f, 0.81f);
            closeRect.sizeDelta = new Vector2(112f, 112f);
            Button close = closeImage.gameObject.AddComponent<Button>();
            close.targetGraphic = closeImage;
            close.onClick.AddListener(() => host.Close(AppPopupId.FreePack));
            TextMeshProUGUI closeLabel = UiKit.MakeText("X", closeImage.transform, "×", 92f, Color.white, TextAlignmentOptions.Center, false);
            closeLabel.font = UiKit.BoldFont;
            closeLabel.fontStyle = FontStyles.Normal;
            UiKit.Stretch(closeLabel.rectTransform);
        }

        private static void CreateCoinCluster(Transform parent)
        {
            Sprite coin = UiKit.LoadSprite("UI/Coins/coin") ?? UiKit.SoftCircle();
            Vector2[] positions = { new Vector2(-110f, -10f), new Vector2(-45f, 45f), new Vector2(35f, 38f), new Vector2(108f, -7f), new Vector2(20f, -55f) };
            for (int i = 0; i < positions.Length; i++)
            {
                Image image = UiKit.MakeImage("Coin" + i, parent, coin, Color.white);
                image.preserveAspect = true;
                RectTransform rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.59f);
                rect.anchoredPosition = positions[i];
                rect.sizeDelta = new Vector2(118f, 118f);
                rect.localEulerAngles = new Vector3(0f, 0f, (i - 2) * 9f);
            }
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
                    SetButtonText("GET FREE COINS");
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
