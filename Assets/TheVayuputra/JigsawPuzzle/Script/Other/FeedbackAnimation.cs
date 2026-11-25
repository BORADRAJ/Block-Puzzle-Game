using System.Collections.Generic;
using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Appreciation text ("PERFECT!") shown when pieces are matched: pops in with a bounce over a soft golden glow and
    /// a few sparkles, holds long enough to read, then fades. One message at a time: a new match fades the current
    /// message out first, and several quick matches collapse into one. Look (font, material, gradients, words) is
    /// serialized and set by Tools/Jigsaw/Apply Appreciation Text Style; position by GameplayReferenceSkin.
    /// </summary>
    public class FeedbackAnimation : MonoBehaviour
    {
        [Header("References")]
        public TextMeshProUGUI textLabel;

        [Header("Text Gradients")]
        public List<VertexGradient> colorGradients = new List<VertexGradient>();

        public List<string> feedbackWords = new List<string>
        {
            "PERFECT!", "AWESOME!", "EXCELLENT!", "GREAT JOB!", "AMAZING!", "WELL DONE!", "FANTASTIC!", "SUPERB!"
        };

        [Header("Animation")]
        public float popDuration = 0.32f;
        public float holdDuration = 0.9f;
        public float fadeDuration = 0.3f;

        private const float QuickFade = 0.12f;
        private const float MinReadable = 0.65f; // a message stays at least this long before the next may replace it
        private static readonly Vector2[] SparkleSpots =
        {
            new Vector2(-0.05f, 0.62f), new Vector2(0.3f, 0.86f), new Vector2(0.72f, 0.06f), new Vector2(1.0f, 0.78f)
        };

        private Sequence currentSequence;
        private Image glow;
        private readonly List<Image> sparkles = new List<Image>();
        private bool showing, pending, built;
        private int lastWord = -1;
        private float shownAt;

        [ContextMenu("PlayFeedbackAnimation")]
        public void PlayFeedbackAnimation()
        {
            if (textLabel == null || feedbackWords.Count == 0 || !isActiveAndEnabled)
                return;
            Build();

            if (!showing)
            {
                Show();
                return;
            }
            if (pending)
                return; // a new message is already on its way

            pending = true;
            float wait = Mathf.Max(0f, MinReadable - (Time.time - shownAt));
            DOVirtual.DelayedCall(wait, ReplaceCurrent, false).SetTarget(this);
        }

        /// <summary>Fades the current message out before the next one appears, so two never overlap.</summary>
        private void ReplaceCurrent()
        {
            currentSequence?.Kill();
            currentSequence = DOTween.Sequence().SetTarget(this);
            currentSequence.Append(textLabel.DOFade(0f, QuickFade));
            currentSequence.Join(glow.DOFade(0f, QuickFade));
            foreach (Image s in sparkles)
                currentSequence.Join(s.DOFade(0f, QuickFade));
            currentSequence.OnComplete(() =>
            {
                pending = false;
                Show();
            });
        }

        private void Show()
        {
            showing = true;
            shownAt = Time.time;
            textLabel.text = feedbackWords[NextWord()];
            if (colorGradients.Count > 0)
            {
                textLabel.enableVertexGradient = true;
                textLabel.colorGradient = colorGradients[Random.Range(0, colorGradients.Count)];
            }
            SetAlpha(textLabel, 0f);
            SetAlpha(glow, 0f);

            RectTransform label = textLabel.rectTransform;
            label.localScale = Vector3.one * 0.3f;
            FitEffects();

            currentSequence?.Kill();
            Sequence s = DOTween.Sequence().SetTarget(this);
            // Pop past full size, then settle: a small bounce.
            s.Append(label.DOScale(1.1f, popDuration * 0.65f).SetEase(Ease.OutQuad));
            s.Join(textLabel.DOFade(1f, popDuration * 0.4f));
            s.Join(glow.DOFade(0.6f, popDuration * 0.65f));
            s.Append(label.DOScale(1f, popDuration * 0.5f).SetEase(Ease.OutBack));

            for (int i = 0; i < sparkles.Count; i++)
            {
                Image star = sparkles[i];
                float at = popDuration * 0.4f + i * 0.09f;
                SetAlpha(star, 0f);
                star.rectTransform.localScale = Vector3.one * 0.2f;
                star.rectTransform.localEulerAngles = Vector3.zero;
                s.Insert(at, star.DOFade(1f, 0.12f));
                s.Insert(at, star.rectTransform.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
                s.Insert(at, star.rectTransform.DOLocalRotate(new Vector3(0f, 0f, 60f), 0.5f));
                s.Insert(at + 0.24f, star.DOFade(0f, 0.28f));
            }

            float fadeAt = popDuration * 1.15f + holdDuration;
            s.Insert(fadeAt, textLabel.DOFade(0f, fadeDuration));
            s.Insert(fadeAt, glow.DOFade(0f, fadeDuration));
            s.OnComplete(() => showing = false);
            currentSequence = s;
        }

        private int NextWord()
        {
            int next = Random.Range(0, feedbackWords.Count);
            if (next == lastWord && feedbackWords.Count > 1)
                next = (next + 1 + Random.Range(0, feedbackWords.Count - 1)) % feedbackWords.Count;
            lastWord = next;
            return next;
        }

        private void OnDisable()
        {
            DOTween.Kill(this);
            currentSequence = null;
            showing = pending = false;
            if (textLabel != null) SetAlpha(textLabel, 0f);
            if (glow != null) SetAlpha(glow, 0f);
            foreach (Image s in sparkles)
                if (s != null) SetAlpha(s, 0f);
        }

        // ------------------------------------------------------------------ glow and sparkles

        private void Build()
        {
            if (built)
                return;
            built = true;

            RectTransform label = textLabel.rectTransform;
            Transform parent = label.parent;
            // The label grows from its right edge, so the pop never leaves the upper-right corner.
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.pivot = new Vector2(1f, 0.5f);
            // Baloo's line box is far taller than its capitals: let it extend past the strip so the letters themselves
            // (about 60% of the font size) fill it. Only empty line space overhangs.
            float overhang = ((RectTransform)parent).rect.height * 0.5f;
            label.offsetMin = new Vector2(0f, -overhang);
            label.offsetMax = new Vector2(0f, overhang);
            textLabel.raycastTarget = false;

            glow = UiKit.MakeImage("Glow", parent, UiKit.SoftCircle(), new Color(1f, 0.78f, 0.2f, 0f));
            glow.rectTransform.SetSiblingIndex(label.GetSiblingIndex());

            Sprite star = UiKit.LoadSprite("UI/Loading/Startup/sparkle") ?? UiKit.SoftCircle();
            for (int i = 0; i < SparkleSpots.Length; i++)
            {
                Image image = UiKit.MakeImage("Sparkle" + i, parent, star, new Color(1f, 0.93f, 0.55f, 0f));
                image.preserveAspect = true;
                sparkles.Add(image);
            }
        }

        /// <summary>Places the glow and sparkles around the word that is about to be shown.</summary>
        private void FitEffects()
        {
            RectTransform parent = (RectTransform)textLabel.rectTransform.parent;
            textLabel.ForceMeshUpdate();
            float height = parent.rect.height;
            float width = Mathf.Min(parent.rect.width, Mathf.Max(height, textLabel.textBounds.size.x));

            RectTransform g = glow.rectTransform;
            g.anchorMin = g.anchorMax = new Vector2(1f, 0.5f);
            g.pivot = new Vector2(0.5f, 0.5f);
            g.sizeDelta = new Vector2(width * 1.15f, height * 1.5f);
            g.anchoredPosition = new Vector2(-width * 0.5f, 0f);

            for (int i = 0; i < sparkles.Count; i++)
            {
                RectTransform r = sparkles[i].rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
                r.pivot = new Vector2(0.5f, 0.5f);
                float side = height * (i % 2 == 0 ? 0.5f : 0.38f);
                r.sizeDelta = new Vector2(side, side);
                r.anchoredPosition = new Vector2(-width * (1f - SparkleSpots[i].x), height * SparkleSpots[i].y);
            }
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color c = graphic.color;
            c.a = alpha;
            graphic.color = c;
        }
    }
}
