using System;
using System.Collections.Generic;
using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The booster collection animation (visual only: the caller has already saved the booster). The booster's icon pops
    /// up with a glow, golden sparkles and "+1 HINT / BOOSTER ADDED!", flies along a curve to its button, and the button
    /// bounces and glows when it lands. It never blocks taps and ignores time scale. With no button on screen
    /// (Lucky Spin) the icon bursts in place.
    /// </summary>
    public sealed class BoosterCollectionFX : MonoBehaviour
    {
        private const int SortingOrder = 4500; // same level as coin flights: above popups, below the loading screen
        private const float IconSize = 220f;
        private const float PopSeconds = 0.4f, HoldUntil = 1.0f, FlySeconds = 0.6f;

        private static readonly Color Gold = new Color32(255, 226, 80, 255);
        private static readonly Color Cream = new Color32(255, 246, 226, 255);

        private static BoosterCollectionFX instance;

        private RectTransform layer;
        private Sprite sparkleSprite;
        private readonly List<Flight> flights = new List<Flight>();

        private sealed class Flight
        {
            public RectTransform root;
            public Sequence sequence;
            public Action onLanded;

            /// <summary>Runs the landing callback once, whether the icon arrived or was cut short.</summary>
            public void Land()
            {
                Action action = onLanded;
                onLanded = null;
                action?.Invoke();
            }
        }

        /// <summary>
        /// Plays the collection of <paramref name="amount"/> boosters. <paramref name="slot"/> is the booster's button
        /// (null: none on screen), <paramref name="from"/> is where the icon appears (null: screen centre).
        /// <paramref name="onLanded"/> runs exactly once, when the booster arrives or the animation is cut short.
        /// </summary>
        public static void Play(Sprite icon, string boosterName, int amount, RectTransform slot, RectTransform from,
            Action onLanded = null)
        {
            if (icon == null || amount <= 0)
            {
                onLanded?.Invoke();
                return;
            }

            if (instance == null)
            {
                GameObject go = new GameObject("BoosterCollection");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<BoosterCollectionFX>();
            }
            instance.Begin(icon, boosterName, amount, slot, from, onLanded);
        }

        /// <summary>The Hint booster's own icon, for screens that do not show its button.</summary>
        public static Sprite HintIcon => Resources.Load<Sprite>("UI/GameplayPurple/icon_bulb");

        private void Awake()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            // No GraphicRaycaster: never blocks taps.

            layer = UiKit.NewRect("Layer", transform);
            UiKit.Stretch(layer);
            sparkleSprite = UiKit.LoadSprite("UI/Loading/Startup/sparkle") ?? UiKit.SoftCircle();
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            if (instance == this)
                instance = null;
            Clear();
        }

        // Leaving the screen ends the animation; the booster itself is already saved.
        private void OnSceneUnloaded(Scene _) => Clear();

        private void Clear()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
                Finish(flights[i]);
        }

        private void Finish(Flight flight)
        {
            flights.Remove(flight);
            flight.sequence?.Kill();
            if (flight.root != null)
                Destroy(flight.root.gameObject);
            flight.Land();
        }

        // ------------------------------------------------------------------ animation

        private void Begin(Sprite icon, string boosterName, int amount, RectTransform slot, RectTransform from, Action onLanded)
        {
            Canvas.ForceUpdateCanvases(); // the first play needs this canvas' final scale
            Vector2 start = from != null ? CentreOf(from) : ToLayer(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            float size = IconSize;
            if (from != null)
                size = Mathf.Clamp(SizeOf(from).x * 0.38f, 120f, IconSize);

            Flight flight = new Flight { onLanded = onLanded, root = NewCentred("Booster", layer, Vector2.zero, Vector2.zero) };
            flights.Add(flight);
            RectTransform root = flight.root;

            Image glow = NewImage("Glow", root, UiKit.SoftCircle(), new Color(1f, 0.83f, 0.28f, 0f), start, size * 2.1f);
            Image image = NewImage("Icon", root, icon, Color.white, start, size);
            image.preserveAspect = true;
            RectTransform ir = image.rectTransform, gr = glow.rectTransform;
            TextMeshProUGUI plus = NewText(root, "+" + amount + " " + boosterName, 92f, Gold, start + new Vector2(0f, size * 0.5f + 78f));
            if (from != null) // keep long names inside the board
                plus.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(SizeOf(from).x * 0.84f, 360f, 760f), 147f);
            // Purple pill behind the caption, so it reads over any picture.
            RectTransform pill = NewCentred("Caption", root, start - new Vector2(0f, size * 0.5f + 62f), new Vector2(500f, 92f));
            CanvasGroup added = pill.gameObject.AddComponent<CanvasGroup>();
            Image face = UiKit.MakeImage("Face", pill, UiKit.Rounded("booster_pill", 96, 46, new Color32(150, 76, 236, 255),
                new Color32(92, 32, 176, 255), new Color32(255, 206, 84, 255), 5, true), Color.white);
            face.raycastTarget = false;
            UiKit.Stretch(face.rectTransform);
            TextMeshProUGUI caption = NewText(pill, "BOOSTER ADDED!", 50f, Cream, Vector2.zero);
            caption.rectTransform.sizeDelta = new Vector2(450f, 80f);

            ir.localScale = Vector3.zero;
            gr.localScale = Vector3.one * 0.5f;
            plus.rectTransform.localScale = pill.localScale = Vector3.zero;

            Sequence s = DOTween.Sequence().SetUpdate(true);
            flight.sequence = s;

            // Pop: scale up with a bounce, glow and sparkles.
            s.AppendCallback(() =>
            {
                CelebrationSounds.Play(CelebrationSounds.Sparkle);
                Burst(root, start, size, 12);
            });
            s.Insert(0f, ir.DOScale(1f, PopSeconds).SetEase(Ease.OutBack, 2.4f));
            s.Insert(0f, glow.DOFade(0.85f, 0.25f));
            s.Insert(0f, gr.DOScale(1.1f, PopSeconds).SetEase(Ease.OutQuad));
            s.Insert(0.14f, plus.rectTransform.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
            s.Insert(0.24f, pill.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
            s.Insert(PopSeconds + 0.05f, ir.DOPunchScale(Vector3.one * 0.12f, 0.45f, 4, 0.6f));
            s.Insert(HoldUntil + 0.2f, plus.DOFade(0f, 0.25f));
            s.Insert(HoldUntil + 0.2f, added.DOFade(0f, 0.25f));

            if (slot == null)
            {
                float end = HoldUntil + 0.2f;
                s.Insert(end, ir.DOScale(0f, 0.3f).SetEase(Ease.InBack));
                s.Insert(end, glow.DOFade(0f, 0.3f));
                s.InsertCallback(end + 0.25f, () => { Burst(root, start, size * 0.7f, 8); flight.Land(); });
                s.InsertCallback(end + 1f, () => Finish(flight));
                return;
            }

            // Fly: a curve to the button, looked up every frame so it follows the layout.
            s.Insert(HoldUntil, ir.DOScale(1.12f, 0.1f).SetEase(Ease.OutQuad));
            float t = 0f, nextTrail = 0.12f;
            s.Insert(HoldUntil + 0.1f, DOTween.To(() => t, v =>
            {
                t = v;
                if (slot == null)
                    return;
                Vector2 to = CentreOf(slot);
                Vector2 control = new Vector2(Mathf.Lerp(start.x, to.x, 0.25f) - Mathf.Sign(to.x - start.x) * 130f,
                    Mathf.Lerp(start.y, to.y, 0.3f) + 90f);
                Vector2 at = Bezier(start, control, to, v);
                ir.anchoredPosition = gr.anchoredPosition = at;
                float endScale = Mathf.Clamp(SizeOf(slot).x * 0.6f / size, 0.2f, 1f);
                ir.localScale = Vector3.one * Mathf.Lerp(1.12f, endScale, v);
                ir.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(v * Mathf.PI * 2f) * 12f);
                gr.localScale = Vector3.one * Mathf.Lerp(1.1f, endScale, v);
                if (v >= nextTrail)
                {
                    nextTrail += 0.12f;
                    Twinkle(root, at, UnityEngine.Random.insideUnitCircle * 40f, 46f, 0.4f);
                }
            }, 1f, FlySeconds).SetEase(Ease.InOutSine));

            float landAt = HoldUntil + 0.1f + FlySeconds;
            s.InsertCallback(landAt, () =>
            {
                image.enabled = false;
                glow.enabled = false;
                flight.Land(); // the button shows the new quantity now
                CelebrationSounds.Coin();
                if (slot != null)
                    HighlightSlot(root, slot, amount);
            });
            s.InsertCallback(landAt + 1.1f, () => Finish(flight));
        }

        /// <summary>The button bounces and glows, with a ring of sparkles and a small "+1" rising from it.</summary>
        private void HighlightSlot(RectTransform root, RectTransform slot, int amount)
        {
            Vector2 at = CentreOf(slot), size = SizeOf(slot);

            slot.DOKill();
            slot.localScale = Vector3.one;
            slot.DOPunchScale(Vector3.one * 0.2f, 0.5f, 5, 0.7f).SetUpdate(true).SetLink(slot.gameObject)
                .OnKill(() => { if (slot != null) slot.localScale = Vector3.one; });

            Image glow = NewImage("SlotGlow", root, UiKit.SoftCircle(), new Color(1f, 0.86f, 0.3f, 0.9f), at, size.x * 1.7f);
            glow.rectTransform.localScale = Vector3.one * 0.6f;
            glow.rectTransform.DOScale(1.2f, 0.55f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(glow.gameObject);
            glow.DOFade(0f, 0.55f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(glow.gameObject);

            Burst(root, at, size.x * 0.8f, 10);

            TextMeshProUGUI plus = NewText(root, "+" + amount, 64f, Gold, at + new Vector2(0f, size.y * 0.5f + 10f));
            RectTransform pr = plus.rectTransform;
            pr.localScale = Vector3.one * 0.5f;
            pr.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(plus.gameObject);
            pr.DOAnchorPosY(pr.anchoredPosition.y + 60f, 0.9f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(plus.gameObject);
            plus.DOFade(0f, 0.3f).SetDelay(0.6f).SetUpdate(true).SetLink(plus.gameObject);
        }

        /// <summary>Golden sparkles flying out from a point.</summary>
        private void Burst(RectTransform root, Vector2 at, float size, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + UnityEngine.Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size * UnityEngine.Random.Range(0.65f, 0.95f);
                Twinkle(root, at, offset, UnityEngine.Random.Range(38f, 66f), UnityEngine.Random.Range(0.5f, 0.75f));
            }
        }

        private void Twinkle(RectTransform root, Vector2 at, Vector2 offset, float size, float seconds)
        {
            Image star = NewImage("Sparkle", root, sparkleSprite, new Color(1f, 0.9f, 0.45f, 1f), at, size);
            star.preserveAspect = true;
            RectTransform r = star.rectTransform;
            r.localScale = Vector3.one * 0.3f;
            Sequence s = DOTween.Sequence().SetUpdate(true).SetLink(star.gameObject);
            s.Append(r.DOScale(1f, seconds * 0.4f).SetEase(Ease.OutBack));
            s.Join(r.DOAnchorPos(at + offset, seconds).SetEase(Ease.OutCubic));
            s.Join(r.DOLocalRotate(new Vector3(0f, 0f, 110f), seconds));
            s.Insert(seconds * 0.55f, star.DOFade(0f, seconds * 0.45f));
            s.OnComplete(() => { if (star != null) Destroy(star.gameObject); });
        }

        // ------------------------------------------------------------------ helpers

        private static RectTransform NewCentred(string name, Transform parent, Vector2 at, Vector2 size)
        {
            RectTransform r = UiKit.NewRect(name, parent);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            r.anchoredPosition = at;
            return r;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Vector2 at, float size)
        {
            Image image = UiKit.MakeImage(name, parent, sprite, color);
            image.raycastTarget = false;
            RectTransform r = image.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            r.anchoredPosition = at;
            return image;
        }

        /// <summary>A label in the game's shared title style.</summary>
        private static TextMeshProUGUI NewText(Transform parent, string value, float size, Color color, Vector2 at)
        {
            TextMeshProUGUI t = UiKit.MakeText("Text", parent, value, size, color, TextAlignmentOptions.Center, false);
            TitleStyle.Apply(t, false);
            t.color = color;
            t.fontSizeMax = size;
            t.raycastTarget = false;
            RectTransform r = t.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(760f, size * 1.6f);
            r.anchoredPosition = at;
            return t;
        }

        private Vector2 CentreOf(RectTransform rect)
        {
            ScreenCorners(rect, out Vector2 min, out Vector2 max);
            return ToLayer((min + max) * 0.5f);
        }

        private Vector2 SizeOf(RectTransform rect)
        {
            ScreenCorners(rect, out Vector2 min, out Vector2 max);
            return ToLayer(max) - ToLayer(min);
        }

        private static void ScreenCorners(RectTransform rect, out Vector2 min, out Vector2 max)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Canvas c = rect.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            min = Vector2.Min(a, b);
            max = Vector2.Max(a, b);
        }

        private Vector2 ToLayer(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local);
            return local;
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }
    }
}
