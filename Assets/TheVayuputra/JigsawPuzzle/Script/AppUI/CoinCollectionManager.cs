using System;
using System.Collections.Generic;
using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The one way coins are given to the player. <see cref="Collect"/> saves the coins exactly once, then plays the
    /// shared collection animation: a burst of glossy coins at the claim spot, a floating "+N", the coins flying up
    /// to the visible coin balance, a sparkle on arrival and the balance counting up as each coin lands.
    ///
    /// Coin balance displays show <see cref="DisplayBalance"/> (saved balance minus coins still in flight) and
    /// listen to <see cref="DisplayChanged"/>, so the number on screen lands on the saved value when the last coin
    /// arrives. Spending still updates the display immediately.
    /// </summary>
    public sealed class CoinCollectionManager : MonoBehaviour
    {
        private static Action<int> displayChanged;
        private static bool hooked;

        /// <summary>Raised whenever the number shown on coin balance displays changes.</summary>
        public static event Action<int> DisplayChanged
        {
            add { Hook(); displayChanged += value; }
            remove { displayChanged -= value; }
        }

        /// <summary>What coin displays should show right now.</summary>
        public static int DisplayBalance => Mathf.Max(0, CurrencyManager.Balance - pending);

        private static int pending;          // coins already saved but not yet "landed" on the display
        private static CoinCollectionManager instance;
        private static readonly List<RectTransform> targets = new List<RectTransform>();

        private const int SortingOrder = 4500; // above popups and Settings (4000), below the loading screen (5000)
        private const float CoinSize = 96f;

        private Canvas canvas;
        private RectTransform layer;
        private Sprite coinSprite, sparkleSprite;
        private readonly Stack<Image> coinPool = new Stack<Image>();

        // No static constructor: Unity may construct this MonoBehaviour while loading scripts, and saved data
        // (PlayerPrefs) must not be touched there. The balance hook is installed on first real use instead.
        private static void Hook()
        {
            if (hooked)
                return;
            hooked = true;
            CurrencyManager.BalanceChanged += _ => displayChanged?.Invoke(DisplayBalance);
        }

        // ------------------------------------------------------------------ public API

        /// <summary>
        /// Gives <paramref name="amount"/> coins and plays the collection animation from <paramref name="from"/>
        /// (null: screen centre). <paramref name="onComplete"/> runs after the last coin landed (or at once if the
        /// animation cannot play). Returns false and does nothing for a non-positive amount.
        /// </summary>
        public static bool Collect(int amount, RectTransform from, Action onComplete = null)
        {
            if (amount <= 0)
            {
                onComplete?.Invoke();
                return false;
            }

            Hook();
            pending += amount;               // hold the display back before the saved value changes
            CurrencyManager.AddCoins(amount); // the single save of this reward
            GameData.Flush();

            CoinCollectionManager manager = Ensure();
            if (manager == null)
            {
                Land(amount);
                onComplete?.Invoke();
                return true;
            }

            manager.Play(amount, from, onComplete);
            return true;
        }

        /// <summary>Coin balance displays register here so coins know where to fly.</summary>
        public static void RegisterTarget(RectTransform target)
        {
            if (target != null && !targets.Contains(target))
                targets.Add(target);
        }

        public static void UnregisterTarget(RectTransform target)
        {
            targets.Remove(target);
        }

        // ------------------------------------------------------------------ setup

        private static CoinCollectionManager Ensure()
        {
            if (instance != null)
                return instance;
            GameObject go = new GameObject("CoinCollection");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CoinCollectionManager>();
            return instance;
        }

        private void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            // No GraphicRaycaster: coins never block taps.

            layer = UiKit.NewRect("Layer", transform);
            UiKit.Stretch(layer);
            coinSprite = UiKit.LoadSprite("UI/Coins/coin") ?? UiKit.SoftCircle();
            sparkleSprite = UiKit.LoadSprite("UI/Loading/Startup/sparkle") ?? UiKit.SoftCircle();
        }

        private void OnDestroy()
        {
            // Never leave the display behind the saved balance.
            if (instance == this)
            {
                instance = null;
                Land(pending);
            }
        }

        // ------------------------------------------------------------------ animation

        private void Play(int amount, RectTransform from, Action onComplete)
        {
            Vector2 start = ToLayer(from != null ? (Vector3)RectCentre(from) : new Vector3(Screen.width * 0.5f, Screen.height * 0.45f));
            int coins = Mathf.Clamp(amount / 5, 6, 14);
            int perCoin = amount / coins;
            int remainder = amount - perCoin * coins;
            int landed = 0;

            FloatingText(amount, start);

            for (int i = 0; i < coins; i++)
            {
                int share = perCoin + (i == coins - 1 ? remainder : 0);
                Image coin = Rent();
                RectTransform rect = coin.rectTransform;
                rect.anchoredPosition = start;
                rect.localScale = Vector3.zero;
                rect.localEulerAngles = new Vector3(0f, 0f, UnityEngine.Random.Range(-25f, 25f));

                // Burst: pop out around the claim spot.
                Vector2 burst = start + UnityEngine.Random.insideUnitCircle * 110f + new Vector2(0f, 40f);
                float delay = i * 0.045f;
                Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(rect);
                s.AppendInterval(delay);
                s.Append(rect.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
                s.Join(rect.DOAnchorPos(burst, 0.28f).SetEase(Ease.OutQuad));
                s.AppendInterval(0.08f);

                // Fly: a curved path that rises to the coin balance (looked up at flight time, so it follows layout).
                Vector2 from2 = burst;
                float side = (i % 2 == 0 ? 1f : -1f) * UnityEngine.Random.Range(60f, 160f);
                float t = 0f;
                s.Append(DOTween.To(() => t, v =>
                {
                    t = v;
                    Vector2 to = TargetPoint();
                    Vector2 control = new Vector2(Mathf.Lerp(from2.x, to.x, 0.3f) + side, Mathf.Max(from2.y, to.y) + 120f);
                    rect.anchoredPosition = Bezier(from2, control, to, v);
                    rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, v);
                    // 2.5D flip: the coin turns as it flies.
                    rect.localScale = new Vector3(rect.localScale.x * Mathf.Abs(Mathf.Cos(v * Mathf.PI * 3f)) + 0.15f, rect.localScale.y, 1f);
                }, 1f, 0.62f).SetEase(Ease.InCubic));

                bool last = i == coins - 1;
                s.OnComplete(() =>
                {
                    Return(coin);
                    Land(share);
                    CelebrationSounds.Coin(); // reward collection sound (respects the sound setting)
                    landed++;
                    Sparkle(TargetPoint());
                    PunchTarget();
                    if (last)
                    {
                        // Confirm the final value: the display equals the saved balance once nothing is in flight.
                        if (pending == 0)
                            displayChanged?.Invoke(CurrencyManager.Balance);
                        onComplete?.Invoke();
                    }
                });
            }
        }

        private static void Land(int share)
        {
            if (share <= 0)
                return;
            pending = Mathf.Max(0, pending - share);
            displayChanged?.Invoke(DisplayBalance);
        }

        private void FloatingText(int amount, Vector2 at)
        {
            TextMeshProUGUI text = UiKit.MakeText("Plus", layer, "+" + amount.ToString("N0"), 84f, new Color32(255, 222, 70, 255),
                TextAlignmentOptions.Center, false);
            TitleStyle.Apply(text, false); // shared white/purple title look, kept gold below
            text.color = new Color32(255, 226, 80, 255);
            text.fontSizeMax = 84f;
            RectTransform r = text.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(420f, 120f);
            r.anchoredPosition = at + new Vector2(0f, 60f);
            r.localScale = Vector3.one * 0.6f;
            Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(r);
            s.Append(r.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
            s.Join(r.DOAnchorPosY(at.y + 170f, 1.1f).SetEase(Ease.OutCubic));
            s.Insert(0.75f, text.DOFade(0f, 0.35f));
            s.OnComplete(() => Destroy(r.gameObject));
        }

        private void Sparkle(Vector2 at)
        {
            Image glow = UiKit.MakeImage("Glow", layer, UiKit.SoftCircle(), new Color(1f, 0.92f, 0.5f, 0.85f));
            RectTransform g = glow.rectTransform;
            g.anchorMin = g.anchorMax = new Vector2(0.5f, 0.5f);
            g.anchoredPosition = at;
            g.sizeDelta = new Vector2(90f, 90f);
            Image star = UiKit.MakeImage("Sparkle", layer, sparkleSprite, Color.white);
            star.preserveAspect = true;
            RectTransform sr = star.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = at;
            sr.sizeDelta = new Vector2(80f, 80f);
            sr.localScale = Vector3.one * 0.4f;

            Sequence s = DOTween.Sequence().SetUpdate(true);
            s.Append(g.DOScale(1.8f, 0.3f).SetEase(Ease.OutQuad));
            s.Join(glow.DOFade(0f, 0.3f));
            s.Join(sr.DOScale(1.2f, 0.2f).SetEase(Ease.OutBack));
            s.Join(sr.DOLocalRotate(new Vector3(0f, 0f, 90f), 0.35f));
            s.Insert(0.15f, star.DOFade(0f, 0.2f));
            s.OnComplete(() => { Destroy(g.gameObject); Destroy(sr.gameObject); });
        }

        private void PunchTarget()
        {
            RectTransform target = CurrentTarget();
            if (target == null)
                return;
            target.DOKill(true);
            target.DOPunchScale(Vector3.one * 0.12f, 0.2f, 6, 0.6f).SetUpdate(true);
        }

        // ------------------------------------------------------------------ helpers

        private static RectTransform CurrentTarget()
        {
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                RectTransform t = targets[i];
                if (t == null)
                {
                    targets.RemoveAt(i);
                    continue;
                }
                Canvas c = t.GetComponentInParent<Canvas>();
                if (t.gameObject.activeInHierarchy && (c == null || c.enabled))
                    return t;
            }
            return null;
        }

        /// <summary>Where coins land, in this canvas' space: the coin icon end of the current balance display.</summary>
        private Vector2 TargetPoint()
        {
            RectTransform target = CurrentTarget();
            if (target == null)
                return ToLayer(new Vector3(Screen.width * 0.15f, Screen.height * 0.95f));
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Canvas c = target.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 left = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[1]) * 0.5f);
            Vector2 right = RectTransformUtility.WorldToScreenPoint(cam, (corners[2] + corners[3]) * 0.5f);
            return ToLayer(Vector2.Lerp(left, right, 0.18f)); // the coin icon sits at the left of the bar
        }

        private static Vector2 RectCentre(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Canvas c = rect.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[2]) * 0.5f);
        }

        private Vector2 ToLayer(Vector3 screen)
        {
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, cam, out Vector2 local);
            return local;
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        private Image Rent()
        {
            Image coin = coinPool.Count > 0 ? coinPool.Pop() : null;
            if (coin == null)
            {
                coin = UiKit.MakeImage("Coin", layer, coinSprite, Color.white);
                coin.preserveAspect = true;
                coin.raycastTarget = false;
                coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                coin.rectTransform.sizeDelta = new Vector2(CoinSize, CoinSize);
            }
            coin.gameObject.SetActive(true);
            coin.rectTransform.SetAsLastSibling();
            return coin;
        }

        private void Return(Image coin)
        {
            coin.rectTransform.DOKill();
            coin.gameObject.SetActive(false);
            coinPool.Push(coin);
        }
    }
}
