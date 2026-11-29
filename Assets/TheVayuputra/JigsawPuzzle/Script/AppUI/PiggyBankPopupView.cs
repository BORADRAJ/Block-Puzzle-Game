using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// The existing Piggy Bank popup, driven by <see cref="PiggyBankManager"/> (same art and layout).
    /// Locked: coins inside, a bar filling toward the next milestone, "N levels to go", Break disabled.
    /// Full: the pig wobbles and glows, Break pulses; tapping it shakes and cracks the pig, bursts it into shards,
    /// sends the coins to the wallet (coin sound), shows the reward and starts the next milestone.
    /// </summary>
    public sealed class PiggyBankPopupView : MonoBehaviour
    {
        private static readonly Color32 FillLocked = new Color32(255, 132, 176, 255);
        private static readonly Color32 FillFull = new Color32(255, 196, 40, 255);

        private RectTransform hero, bar, fill;
        private Image heroImage, fillImage, glow, crack;
        private TMP_Text count, barText, progress, body, breakLabel;
        private Button breakButton;
        private Image breakImage;
        private bool built, breaking;
        private Tween countTween, heroLoop, buttonLoop;
        private Vector3 heroScale = Vector3.one;

        private void Awake() => Build();

        private void OnEnable()
        {
            Build();
            PiggyBankManager.Changed += OnChanged;
            LanguageManager.Changed += OnChanged;
            breaking = false;
            Refresh(true);
        }

        private void OnDisable()
        {
            PiggyBankManager.Changed -= OnChanged;
            LanguageManager.Changed -= OnChanged;
            countTween?.Kill();
            heroLoop?.Kill();
            buttonLoop?.Kill();
            if (hero != null)
            {
                hero.DOKill();
                hero.localScale = heroScale;
                hero.localRotation = Quaternion.identity;
            }
        }

        private void OnChanged()
        {
            if (!breaking)
                Refresh(false);
        }

        // ------------------------------------------------------------------ build (on the existing popup)

        private void Build()
        {
            if (built)
                return;
            built = true;
            hero = Find<RectTransform>("Hero");
            heroImage = hero != null ? hero.GetComponent<Image>() : null;
            if (hero != null)
                heroScale = hero.localScale;
            count = Find<TMP_Text>("Count");
            bar = Find<RectTransform>("Bar");
            barText = Find<TMP_Text>("BarText");
            progress = Find<TMP_Text>("Progress");
            body = Find<TMP_Text>("Body");
            breakButton = Find<Button>("BreakButton");
            breakImage = breakButton != null ? breakButton.GetComponent<Image>() : null;
            breakLabel = breakButton != null ? breakButton.GetComponentInChildren<TMP_Text>(true) : null;
            if (breakButton != null)
                breakButton.onClick.AddListener(OnBreakClicked);

            // Bar fill: inside the existing bar frame, under its text.
            if (bar != null)
            {
                Sprite round = UiKit.Rounded("piggy_fill", 64, 28, Color.white, new Color32(235, 235, 235, 255),
                    new Color32(255, 255, 255, 0), 0, true);
                fillImage = UiKit.MakeImage("Fill", bar, round, FillLocked);
                fillImage.type = Image.Type.Sliced;
                fill = fillImage.rectTransform;
                fill.anchorMin = new Vector2(0f, 0f);
                fill.anchorMax = new Vector2(0f, 1f);
                fill.pivot = new Vector2(0f, 0.5f);
                fill.offsetMin = new Vector2(10f, 10f);
                fill.offsetMax = new Vector2(10f, -10f);
            }

            // Soft golden glow behind the pig (shown when full) and a crack overlay (when breaking).
            if (hero != null)
            {
                glow = UiKit.MakeImage("PiggyGlow", hero.parent, UiKit.SoftCircle(), new Color32(255, 214, 90, 0));
                glow.rectTransform.anchorMin = hero.anchorMin;
                glow.rectTransform.anchorMax = hero.anchorMax;
                glow.rectTransform.offsetMin = new Vector2(-60f, -40f);
                glow.rectTransform.offsetMax = new Vector2(60f, 40f);
                glow.transform.SetSiblingIndex(hero.GetSiblingIndex());
                crack = UiKit.MakeImage("Crack", hero, CrackSprite(), new Color(1f, 1f, 1f, 0f));
                crack.preserveAspect = true;
                UiKit.Box(crack.rectTransform, 0.22f, 0.18f, 0.78f, 0.82f);
            }
        }

        private T Find<T>(string name) where T : Component
        {
            Transform t = transform.Find(name);
            return t != null ? t.GetComponent<T>() : null;
        }

        // ------------------------------------------------------------------ state

        private void Refresh(bool animate)
        {
            int coins = PiggyBankManager.Coins;
            int capacity = PiggyBankManager.Capacity;
            bool full = PiggyBankManager.IsFull;
            float fillTo = PiggyBankManager.Fill;

            countTween?.Kill();
            if (count != null)
            {
                if (animate && coins > 0)
                {
                    int shown = 0;
                    countTween = DOTween.To(() => shown, v => { shown = v; count.text = v.ToString("N0"); }, coins, 0.7f)
                        .SetEase(Ease.OutCubic).SetUpdate(true);
                }
                else
                    count.text = coins.ToString("N0");
            }

            if (fill != null)
            {
                fillImage.color = full ? FillFull : FillLocked;
                fill.DOKill();
                float width = bar.rect.width > 0f ? bar.rect.width - 20f : 0f;
                Vector2 target = new Vector2(Mathf.Max(fillTo > 0f ? 40f : 0f, width * fillTo), 0f);
                fill.gameObject.SetActive(fillTo > 0f);
                fill.sizeDelta = new Vector2(animate ? 0f : target.x, fill.sizeDelta.y);
                if (animate)
                    fill.DOSizeDelta(new Vector2(target.x, fill.sizeDelta.y), 0.8f).SetEase(Ease.OutCubic).SetUpdate(true);
                else
                    fill.sizeDelta = new Vector2(target.x, fill.sizeDelta.y);
            }

            if (barText != null)
                barText.text = full ? LanguageManager.T("piggy_full")
                    : coins == 0 ? LanguageManager.T("piggy_empty")
                    : string.Format(LanguageManager.T("piggy_levels_to_go"), PiggyBankManager.LevelsToGo);
            if (progress != null)
                progress.text = coins.ToString("N0") + " / " + capacity.ToString("N0");
            if (body != null)
                body.text = full ? LanguageManager.T("piggy_body_full")
                    : string.Format(LanguageManager.T("piggy_body_locked"), PiggyBankManager.LevelsToGo);
            if (breakLabel != null)
                breakLabel.text = LanguageManager.T("piggy_break");

            SetBreakEnabled(full);
            PlayHeroState(full);
        }

        private void SetBreakEnabled(bool on)
        {
            buttonLoop?.Kill();
            if (breakButton == null)
                return;
            // Stays clickable while locked so a tap explains how far the piggy is; it only breaks when full.
            breakButton.interactable = true;
            if (breakImage != null)
                breakImage.color = on ? Color.white : new Color(0.62f, 0.62f, 0.66f, 1f);
            RectTransform r = (RectTransform)breakButton.transform;
            r.localScale = Vector3.one;
            if (on)
                buttonLoop = r.DOScale(1.05f, 0.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }

        private void PlayHeroState(bool full)
        {
            heroLoop?.Kill();
            if (hero == null)
                return;
            hero.DOKill();
            hero.localScale = heroScale;
            hero.localRotation = Quaternion.identity;
            if (heroImage != null)
                heroImage.color = Color.white;
            if (crack != null)
                crack.color = new Color(1f, 1f, 1f, 0f);
            if (glow != null)
            {
                glow.DOKill();
                glow.color = new Color32(255, 214, 90, 0);
            }

            if (full)
            {
                // Ready to break: wobble with a golden glow.
                Sequence s = DOTween.Sequence().SetUpdate(true).SetLoops(-1);
                s.Append(hero.DOLocalRotate(new Vector3(0, 0, 6f), 0.12f));
                s.Append(hero.DOLocalRotate(new Vector3(0, 0, -6f), 0.24f));
                s.Append(hero.DOLocalRotate(new Vector3(0, 0, 4f), 0.18f));
                s.Append(hero.DOLocalRotate(Vector3.zero, 0.12f));
                s.AppendInterval(1.1f);
                heroLoop = s;
                glow?.DOFade(0.85f, 0.7f).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
            }
            else
            {
                // Filling: a calm breathing bounce.
                heroLoop = hero.DOScale(heroScale * 1.03f, 1.1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
            }
        }

        // ------------------------------------------------------------------ break

        private void OnBreakClicked()
        {
            if (breaking)
                return; // rapid taps: one break only
            if (!PiggyBankManager.IsFull)
            {
                // Locked: say how far it is, gently shake the pig.
                IAP.IAPToast.Show(string.Format(LanguageManager.T("piggy_body_locked"), PiggyBankManager.LevelsToGo), false);
                hero?.DOKill(true);
                hero?.DOShakeRotation(0.4f, new Vector3(0, 0, 8f), 14, 90f).SetUpdate(true);
                return;
            }
            StartCoroutine(BreakSequence());
        }

        private IEnumerator BreakSequence()
        {
            breaking = true;
            heroLoop?.Kill();
            buttonLoop?.Kill();
            breakButton.interactable = false;
            hero.DOKill();
            hero.localRotation = Quaternion.identity;

            // 1. Shake harder and harder.
            hero.DOShakePosition(0.55f, new Vector3(22f, 10f, 0f), 30, 90f).SetUpdate(true);
            hero.DOScale(heroScale * 1.08f, 0.55f).SetUpdate(true);
            yield return new WaitForSecondsRealtime(0.45f);

            // 2. Crack.
            crack.transform.localScale = Vector3.one * 0.6f;
            crack.DOFade(1f, 0.08f).SetUpdate(true);
            crack.transform.DOScale(1f, 0.15f).SetEase(Ease.OutBack).SetUpdate(true);
            CelebrationSounds.Play(CelebrationSounds.Popper);
            yield return new WaitForSecondsRealtime(0.28f);

            // 3. Burst: the payout is saved here (milestone + coins in one save) and the coins fly to the wallet.
            int coins = PiggyBankManager.Break(hero);
            SpawnShards();
            hero.DOScale(heroScale * 1.25f, 0.18f).SetUpdate(true);
            heroImage.DOFade(0f, 0.18f).SetUpdate(true);
            crack.DOFade(0f, 0.18f).SetUpdate(true);
            if (glow != null)
            {
                glow.DOKill();
                glow.color = new Color32(255, 214, 90, 230);
                glow.DOFade(0f, 0.6f).SetUpdate(true);
            }
            if (count != null)
            {
                int shown = coins;
                DOTween.To(() => shown, v => { shown = v; count.text = v.ToString("N0"); }, 0, 0.8f).SetUpdate(true);
            }
            if (coins > 0)
                IAP.IAPToast.Show(string.Format(LanguageManager.T("piggy_reward"), coins.ToString("N0")), true);
            yield return new WaitForSecondsRealtime(1.3f);

            // 4. A fresh piggy for the next milestone.
            hero.localScale = heroScale * 0.4f;
            heroImage.color = Color.white;
            hero.DOScale(heroScale, 0.45f).SetEase(Ease.OutBack).SetUpdate(true);
            yield return new WaitForSecondsRealtime(0.45f);
            breaking = false;
            Refresh(true);
        }

        private void SpawnShards()
        {
            Sprite shard = ShardSprite();
            Transform parent = hero.parent;
            Vector2 centre = hero.anchoredPosition + new Vector2(
                (hero.anchorMin.x + hero.anchorMax.x - 1f) * 0.5f * ((RectTransform)parent).rect.width,
                (hero.anchorMin.y + hero.anchorMax.y - 1f) * 0.5f * ((RectTransform)parent).rect.height);
            for (int i = 0; i < 14; i++)
            {
                Image piece = UiKit.MakeImage("Shard", parent, shard, i % 3 == 0 ? new Color32(255, 196, 214, 255) : new Color32(255, 140, 176, 255));
                RectTransform r = piece.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                float size = Random.Range(40f, 90f);
                r.sizeDelta = new Vector2(size, size);
                r.anchoredPosition = centre + Random.insideUnitCircle * 60f;
                r.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                Vector2 dir = Random.insideUnitCircle.normalized;
                float dist = Random.Range(220f, 420f);
                Sequence s = DOTween.Sequence().SetUpdate(true);
                s.Join(r.DOAnchorPos(r.anchoredPosition + dir * dist + Vector2.down * 120f, 0.75f).SetEase(Ease.OutQuad));
                s.Join(r.DOLocalRotate(new Vector3(0, 0, Random.Range(-360f, 360f)), 0.75f, RotateMode.FastBeyond360));
                s.Join(piece.DOFade(0f, 0.75f).SetEase(Ease.InQuad));
                s.OnComplete(() => Destroy(piece.gameObject));
            }
        }

        // ------------------------------------------------------------------ procedural art

        private static Sprite crackSprite, shardSprite;

        /// <summary>White jagged cracks with a dark edge, radiating from the centre.</summary>
        private static Sprite CrackSprite()
        {
            if (crackSprite != null)
                return crackSprite;
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            var rnd = new System.Random(7);
            void Dot(float x, float y, float r, Color32 c)
            {
                for (int dy = -(int)r; dy <= r; dy++)
                    for (int dx = -(int)r; dx <= r; dx++)
                    {
                        int ix = (int)x + dx, iy = (int)y + dy;
                        if (ix < 0 || iy < 0 || ix >= S || iy >= S || dx * dx + dy * dy > r * r)
                            continue;
                        px[iy * S + ix] = c;
                    }
            }
            void Line(float x, float y, float angle, float length, int depth)
            {
                float step = 3f;
                for (float t = 0; t < length; t += step)
                {
                    angle += (float)(rnd.NextDouble() - 0.5) * 0.5f;
                    x += Mathf.Cos(angle) * step;
                    y += Mathf.Sin(angle) * step;
                    Dot(x, y, 3.2f - depth * 0.6f, new Color32(90, 30, 60, 255));
                    Dot(x, y, 1.6f - depth * 0.3f, new Color32(255, 255, 255, 255));
                }
                if (depth < 2)
                    Line(x, y, angle + 0.7f, length * 0.5f, depth + 1);
            }
            for (int i = 0; i < 6; i++)
                Line(S / 2f, S / 2f, i * Mathf.PI / 3f + (float)rnd.NextDouble() * 0.6f, 95f, 0);
            tex.SetPixels32(px);
            tex.Apply();
            crackSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return crackSprite;
        }

        private static Sprite ShardSprite()
        {
            if (shardSprite != null)
                return shardSprite;
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            Vector2 a = new Vector2(6, 8), b = new Vector2(58, 18), c = new Vector2(24, 58);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
                    bool inside = (d1 >= 0 && d2 >= 0 && d3 >= 0) || (d1 <= 0 && d2 <= 0 && d3 <= 0);
                    byte shade = (byte)(200 + 55 * y / S);
                    px[y * S + x] = inside ? new Color32(shade, shade, shade, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply();
            shardSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return shardSprite;
        }

        private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
    }
}
