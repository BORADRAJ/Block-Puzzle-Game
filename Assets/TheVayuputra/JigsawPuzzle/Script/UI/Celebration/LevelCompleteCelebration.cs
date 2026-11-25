using System.Collections.Generic;
using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The Level Completed celebration, played once per completed level:
    /// confetti from both sides + fireworks, the dim fading in, the card bouncing in, the title popping with a star
    /// burst, three gold stars landing one by one with sparkles, the coin reward counting up inside a soft glow, and
    /// the reward buttons sliding in - with the party-popper and sparkle sounds (respecting the sound setting).
    /// <see cref="Arm"/> hides the elements before the popup opens; <see cref="Play"/> runs only if armed, so
    /// re-opening the popup never replays it. Layout, rewards and progression are untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelCompleteCelebration : MonoBehaviour
    {
        private RectTransform card, plaque, title, coinStack, amount, adButton, claimButton;
        private Graphic dim;
        private TMP_Text amountText;
        private readonly List<Graphic> softFade = new List<Graphic>();
        private RectTransform starRow;
        private readonly List<RectTransform> stars = new List<RectTransform>();
        private Image glow;
        private float dimAlpha = 1f;
        private bool built, armed;
        private Sequence sequence;
        private Tween glowPulse;

        // ------------------------------------------------------------------ API

        /// <summary>Hides the animated elements (call just before the popup opens for a new completion).</summary>
        public void Arm()
        {
            Build();
            Kill();
            armed = true;
            if (dim != null) SetAlpha(dim, 0f);
            Scale(card, 0.86f);
            Scale(plaque, 0f);
            Scale(title, 0f);
            foreach (RectTransform s in stars) Scale(s, 0f);
            Scale(coinStack, 0f);
            Scale(amount, 0f);
            Hide(adButton);
            Hide(claimButton);
            foreach (Graphic g in softFade) SetAlpha(g, 0f);
            if (glow != null) SetAlpha(glow, 0f);
        }

        /// <summary>Plays the celebration if this completion has not celebrated yet; otherwise just shows the popup.</summary>
        public void Play()
        {
            Build();
            if (!armed)
            {
                ShowFinal();
                return;
            }
            armed = false;
            Kill();

            CelebrationSounds.Play(CelebrationSounds.Popper);
            CelebrationFX fx = CelebrationFX.Instance;
            fx.Confetti();

            int reward = 0;
            if (amountText != null) int.TryParse(amountText.text.Replace(",", ""), out reward);

            Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            if (dim != null) s.Insert(0f, dim.DOFade(dimAlpha, 0.3f));
            if (card != null) s.Insert(0.05f, card.DOScale(1f, 0.4f).SetEase(Ease.OutBack));
            foreach (Graphic g in softFade) s.Insert(0.1f, g.DOFade(1f, 0.35f));

            // Title pops with a burst of golden stars.
            if (plaque != null) s.Insert(0.22f, plaque.DOScale(1f, 0.42f).SetEase(Ease.OutBack, 2.2f));
            if (title != null) s.Insert(0.28f, title.DOScale(1f, 0.42f).SetEase(Ease.OutBack, 2.2f));
            s.InsertCallback(0.32f, () =>
            {
                fx.StarBurst(title != null ? title : plaque);
                CelebrationSounds.Play(CelebrationSounds.Sparkle);
            });

            // Stars land one by one.
            for (int i = 0; i < stars.Count; i++)
            {
                RectTransform star = stars[i];
                float t = 0.6f + i * 0.17f;
                s.Insert(t, star.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 3f));
                s.Insert(t, star.DOLocalRotate(Vector3.zero, 0.35f).From(new Vector3(0f, 0f, i == 1 ? 0f : (i == 0 ? 60f : -60f))));
                s.InsertCallback(t + 0.1f, () => fx.Sparkle(star, 8));
            }

            // Coin reward: pops, counts up and glows.
            float coinsAt = 1.15f;
            if (glow != null) s.Insert(coinsAt, glow.DOFade(0.55f, 0.3f));
            if (coinStack != null) s.Insert(coinsAt, coinStack.DOScale(1f, 0.38f).SetEase(Ease.OutBack, 2.5f));
            if (amount != null) s.Insert(coinsAt + 0.08f, amount.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2.5f));
            if (amountText != null && reward > 0)
            {
                int shown = 0;
                s.Insert(coinsAt + 0.08f, DOTween.To(() => shown, v => { shown = v; amountText.text = v.ToString("N0"); }, reward, 0.45f));
            }
            s.InsertCallback(coinsAt + 0.12f, () => fx.Sparkle(coinStack, 16));

            // Buttons slide up into place.
            Enter(s, adButton, coinsAt + 0.35f);
            Enter(s, claimButton, coinsAt + 0.45f);
            s.OnComplete(StartGlowPulse);
            sequence = s;
        }

        // ------------------------------------------------------------------ lifecycle

        private void OnDisable()
        {
            // Never leave the popup half-animated (e.g. it closed mid-sequence).
            if (sequence != null && sequence.IsActive())
                ShowFinal();
            glowPulse?.Kill();
        }

        private void ShowFinal()
        {
            Kill();
            armed = false;
            if (dim != null) SetAlpha(dim, dimAlpha);
            Scale(card, 1f);
            Scale(plaque, 1f);
            Scale(title, 1f);
            foreach (RectTransform s in stars) { Scale(s, 1f); s.localEulerAngles = Vector3.zero; }
            Scale(coinStack, 1f);
            Scale(amount, 1f);
            Show(adButton);
            Show(claimButton);
            foreach (Graphic g in softFade) SetAlpha(g, 1f);
            if (glow != null) SetAlpha(glow, 0.55f);
        }

        private void Kill()
        {
            sequence?.Kill();
            sequence = null;
            glowPulse?.Kill();
            DOTween.Kill(this);
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            if (built)
                return;
            built = true;

            Transform dimT = transform.Find("Dim");
            dim = dimT != null ? dimT.GetComponent<Graphic>() : null;
            if (dim != null) dimAlpha = dim.color.a;

            card = Find("CardArea/PurpleCard");
            plaque = Find("CardArea/PurpleCard/TitlePlaque");
            title = Find("CardArea/PurpleCard/Title");
            coinStack = Find("CardArea/PurpleCard/CoinStack");
            amount = Find("CardArea/PurpleCard/Amount");
            amountText = amount != null ? amount.GetComponent<TMP_Text>() : null;
            adButton = Find("CardArea/PurpleCard/RewardAdButton");
            claimButton = Find("CardArea/PurpleCard/ClaimButton");
            foreach (string n in new[] { "CardArea/PurpleCard/Confetti", "CardArea/PurpleCard/PhotoFrame" })
            {
                RectTransform r = Find(n);
                if (r != null && r.GetComponent<Graphic>() != null)
                    softFade.Add(r.GetComponent<Graphic>());
            }

            if (card == null)
                return;

            // Three gold stars resting on top of the title plaque (middle one larger and higher).
            Sprite starSprite = UiKit.LoadSprite("UI/Loading/Transitions/star_gold") ?? UiKit.SoftCircle();
            starRow = UiKit.NewRect("CelebrationStars", card);
            starRow.anchorMin = new Vector2(0.27f, 0.965f);
            starRow.anchorMax = new Vector2(0.73f, 1.075f);
            starRow.offsetMin = starRow.offsetMax = Vector2.zero;
            float[] xs = { 0.17f, 0.5f, 0.83f }, ys = { 0.38f, 0.6f, 0.38f }, sizes = { 0.78f, 1f, 0.78f };
            for (int i = 0; i < 3; i++)
            {
                Image img = UiKit.MakeImage("Star" + i, starRow, starSprite, Color.white);
                img.preserveAspect = true;
                img.raycastTarget = false;
                RectTransform r = img.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(xs[i], ys[i]);
                float side = 124f * sizes[i];
                r.sizeDelta = new Vector2(side, side);
                r.localEulerAngles = new Vector3(0f, 0f, i == 0 ? 12f : (i == 2 ? -12f : 0f));
                stars.Add(r);
            }
            starRow.SetAsLastSibling();

            // Soft golden glow behind the coin reward.
            if (coinStack != null)
            {
                glow = UiKit.MakeImage("RewardGlow", card, UiKit.SoftCircle(), new Color(1f, 0.85f, 0.35f, 0.55f));
                glow.raycastTarget = false;
                RectTransform g = glow.rectTransform;
                g.anchorMin = new Vector2(coinStack.anchorMin.x - 0.12f, coinStack.anchorMin.y - 0.07f);
                g.anchorMax = new Vector2(coinStack.anchorMax.x + 0.12f, coinStack.anchorMax.y + 0.07f);
                g.offsetMin = g.offsetMax = Vector2.zero;
                g.SetSiblingIndex(coinStack.GetSiblingIndex());
            }
        }

        private RectTransform Find(string path) => transform.Find(path) as RectTransform;

        // ------------------------------------------------------------------ helpers

        private void StartGlowPulse()
        {
            if (glow == null || !isActiveAndEnabled)
                return;
            glowPulse?.Kill();
            glow.rectTransform.localScale = Vector3.one;
            glowPulse = glow.rectTransform.DOScale(1.08f, 1.1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }

        private static void Enter(Sequence s, RectTransform button, float at)
        {
            if (button == null)
                return;
            CanvasGroup group = Group(button);
            Vector2 rest = button.anchoredPosition;
            s.Insert(at, group.DOFade(1f, 0.25f));
            s.Insert(at, button.DOAnchorPos(rest, 0.35f).From(rest + new Vector2(0f, -70f)).SetEase(Ease.OutBack));
        }

        private static void Hide(RectTransform button)
        {
            if (button == null) return;
            Group(button).alpha = 0f;
        }

        private static void Show(RectTransform button)
        {
            if (button == null) return;
            Group(button).alpha = 1f;
        }

        private static CanvasGroup Group(RectTransform r)
        {
            CanvasGroup g = r.GetComponent<CanvasGroup>();
            return g != null ? g : r.gameObject.AddComponent<CanvasGroup>();
        }

        private static void Scale(RectTransform r, float value)
        {
            if (r != null)
                r.localScale = Vector3.one * value;
        }

        private static void SetAlpha(Graphic g, float a)
        {
            Color c = g.color;
            c.a = a;
            g.color = c;
        }
    }
}
