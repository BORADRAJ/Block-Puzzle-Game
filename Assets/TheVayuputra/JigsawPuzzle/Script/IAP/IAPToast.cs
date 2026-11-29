using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.IAP
{
    /// <summary>Short purchase message (success, cancelled, pending, failed) over any screen.</summary>
    public sealed class IAPToast : MonoBehaviour
    {
        private static IAPToast instance;
        private CanvasGroup group;
        private TextMeshProUGUI label;
        private Image card;

        public static void Show(string message, bool positive)
        {
            if (instance == null)
            {
                var go = new GameObject("IAPToast");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<IAPToast>();
                instance.Build();
            }
            instance.Play(message, positive);
        }

        private void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4600; // above popups and the coin animation, below the loading screen
            CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1080f, 1920f);
            cs.matchWidthOrHeight = 0.5f;
            group = canvasGo.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;

            Sprite sprite = UiKit.Rounded("iap_toast", 96, 40, new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255), 0, false);
            card = UiKit.MakeImage("Card", canvasGo.transform, sprite, new Color32(74, 20, 120, 235));
            card.type = Image.Type.Sliced;
            UiKit.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(860f, 150f));
            label = UiKit.MakeText("Text", card.transform, "", 46f, Color.white, TextAlignmentOptions.Center, false);
            if (UiKit.BoldFont != null)
                label.font = UiKit.BoldFont;
            label.enableAutoSizing = true;
            label.fontSizeMin = 26f;
            label.fontSizeMax = 46f;
            UiKit.Stretch(label.rectTransform, 24f);
        }

        private void Play(string message, bool positive)
        {
            label.text = message;
            card.color = positive ? new Color32(34, 140, 40, 240) : new Color32(74, 20, 120, 235);
            group.DOKill();
            card.rectTransform.DOKill();
            group.alpha = 0f;
            card.rectTransform.localScale = Vector3.one * 0.85f;
            Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(group);
            s.Append(group.DOFade(1f, 0.18f));
            s.Join(card.rectTransform.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
            s.AppendInterval(positive ? 1.8f : 2.4f);
            s.Append(group.DOFade(0f, 0.3f));
        }
    }
}
