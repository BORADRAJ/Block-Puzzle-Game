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
    /// One visual composition of the loading screen (startup, gameplay entry, return home, next level).
    /// <see cref="LoadingScreenController"/> owns the canvas, fading and real progress; a presentation only builds and
    /// animates its own layout. All art lives in Resources/UI/Loading and every sprite has a procedural fallback, so a
    /// missing file never leaves a broken screen.
    /// </summary>
    public abstract class LoadingPresentation
    {
        protected const string SpriteRoot = "UI/Loading/";

        public RectTransform Root { get; private set; }
        protected RectTransform Safe { get; private set; }
        public LoadingKind Kind { get; private set; }

        protected readonly List<Tween> Ambient = new List<Tween>();

        // Shared widgets. Subclasses build the ones they use.
        protected TextMeshProUGUI MessageText;
        protected TextMeshProUGUI HintText;
        protected CanvasGroup HintGroup;
        protected RectTransform BarRect;
        protected CanvasGroup BarGroup;
        protected RectTransform FillRect;
        protected Image FillImage;
        protected RectTransform ShineRect;
        protected TextMeshProUGUI PercentText;

        private readonly List<Image> slicedImages = new List<Image>();
        private readonly List<float> slicedHeights = new List<float>();
        private string baseMessage = string.Empty;
        private bool animateDots;
        private int lastDots = -1;
        private bool cycleTips;
        private float nextTipAt;
        private Tween hintTween;
        private Tween messageTween;

        /// <summary>Seconds between tip changes while visible (0 = never cycle).</summary>
        protected virtual float TipInterval => 3.6f;
        /// <summary>Whether the tip line is shown as soon as the presentation opens.</summary>
        protected virtual bool ShowTipOnEnter => true;

        public virtual RectTransform AdArea => null;
        public virtual bool IsStartButtonVisible => false;

        public void Build(Transform parent)
        {
            Root = UiKit.NewRect(GetType().Name, parent);
            UiKit.Stretch(Root);
            BuildBackground(Root);
            Safe = UiKit.NewRect("SafeArea", Root);
            UiKit.Stretch(Safe);
            BuildContent(Safe);
            Root.gameObject.SetActive(false);
        }

        protected abstract void BuildBackground(RectTransform full);
        protected abstract void BuildContent(RectTransform safe);
        protected abstract void StartAmbient();
        protected virtual void PlayEntrance() { }

        public virtual string DefaultMessage(LoadingKind kind) => LoadingHints.MessageFor(kind);

        // ------------------------------------------------------------------ lifecycle

        public virtual void Enter(LoadingKind kind, bool withAdArea)
        {
            Kind = kind;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            ApplyLayout(withAdArea);
            KillAmbient();
            StartAmbient();
            PlayEntrance();

            if (BarGroup != null)
            {
                BarGroup.gameObject.SetActive(true);
                BarGroup.alpha = 1f;
            }

            if (HintGroup != null)
            {
                if (ShowTipOnEnter)
                    ShowHint(LoadingHints.NextHint(), true);
                else
                {
                    HintGroup.alpha = 0f;
                    cycleTips = false;
                }
            }
        }

        public virtual void Exit()
        {
            KillAmbient();
            hintTween?.Kill();
            messageTween?.Kill();
            if (Root != null)
                Root.gameObject.SetActive(false);
        }

        public virtual void ApplyLayout(bool withAdArea) { }

        public virtual void ShowStartButton(Action onClick) { }
        public virtual void HideStartButton(bool instant) { }

        public void ApplySafeArea(Vector2 min, Vector2 max)
        {
            if (Safe == null)
                return;
            Safe.anchorMin = min;
            Safe.anchorMax = max;
            Safe.offsetMin = Safe.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ text

        public virtual void SetMessage(string message, bool animateTrailingDots)
        {
            if (MessageText == null)
                return;

            baseMessage = message ?? string.Empty;
            animateDots = animateTrailingDots && baseMessage.EndsWith("...");
            if (animateDots)
                baseMessage = baseMessage.Substring(0, baseMessage.Length - 3);
            lastDots = -1;
            // Reserve room for the dots so the centred text does not jitter as they appear.
            MessageText.text = animateDots ? baseMessage + "<alpha=#00>..." : baseMessage;

            messageTween?.Kill();
            MessageText.transform.localScale = Vector3.one * 0.9f;
            messageTween = MessageText.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        /// <summary>Shows a tip with a soft cross-fade and starts cycling through tips.</summary>
        public void ShowHint(string hint, bool instant = false)
        {
            if (HintText == null || HintGroup == null)
                return;

            cycleTips = TipInterval > 0f;
            nextTipAt = Time.unscaledTime + TipInterval;
            hintTween?.Kill();

            if (instant || HintGroup.alpha <= 0.01f)
            {
                HintText.text = hint;
                HintGroup.alpha = instant ? 1f : 0f;
                if (!instant)
                    hintTween = HintGroup.DOFade(1f, 0.4f).SetUpdate(true);
                return;
            }

            Sequence swap = DOTween.Sequence().SetUpdate(true);
            swap.Append(HintGroup.DOFade(0f, 0.25f));
            swap.AppendCallback(() => HintText.text = hint);
            swap.Append(HintGroup.DOFade(1f, 0.35f));
            hintTween = swap;
        }

        // ------------------------------------------------------------------ per frame

        public virtual void SetProgress(float progress)
        {
            if (FillRect != null)
            {
                FillRect.anchorMax = new Vector2(Mathf.Max(0.0001f, progress), 1f);
                if (FillImage != null)
                    FillImage.enabled = progress > 0.005f;
            }

            if (PercentText != null)
                PercentText.text = Mathf.FloorToInt(progress * 100f + 0.0001f) + "%";
        }

        public virtual void Tick()
        {
            if (animateDots && MessageText != null)
            {
                int dots = (int)(Time.unscaledTime * 2.5f) % 4;
                if (dots != lastDots)
                {
                    lastDots = dots;
                    MessageText.text = baseMessage + new string('.', dots) +
                                       (dots < 3 ? "<alpha=#00>" + new string('.', 3 - dots) : string.Empty);
                }
            }

            if (cycleTips && Time.unscaledTime >= nextTipAt)
                ShowHint(LoadingHints.NextHint());

            FitSlicedImages();
        }

        // ------------------------------------------------------------------ helpers

        protected Tween Track(Tween tween)
        {
            if (tween != null)
                Ambient.Add(tween.SetUpdate(true));
            return tween;
        }

        protected void KillAmbient()
        {
            for (int i = 0; i < Ambient.Count; i++)
                Ambient[i]?.Kill();
            Ambient.Clear();
        }

        protected static Sprite Art(string path) => UiKit.LoadSprite(SpriteRoot + path);

        private static readonly Dictionary<string, Sprite> SlicedCache = new Dictionary<string, Sprite>();

        /// <summary>
        /// Loads a horizontally stretchable sprite (bar, button, ribbon) and gives it left/right borders equal to
        /// <paramref name="borderFraction"/> of its height so the rounded caps never distort.
        /// </summary>
        protected static Sprite SlicedArt(string path, float borderFraction = 0.5f)
        {
            string key = path + "|" + borderFraction;
            if (SlicedCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Texture2D texture = Resources.Load<Texture2D>(SpriteRoot + path);
            if (texture == null)
                return null;

            float border = Mathf.Min(texture.height * borderFraction, texture.width * 0.45f);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(border, 0f, border, 0f));
            sprite.name = path + "_sliced";
            SlicedCache[key] = sprite;
            return sprite;
        }

        /// <summary>A sliced image whose caps are scaled to the rect height every time the height changes.</summary>
        protected Image MakeSliced(string name, Transform parent, Sprite sprite, Sprite fallback)
        {
            Sprite used = sprite != null ? sprite : fallback;
            Image image = UiKit.MakeImage(name, parent, used, Color.white);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            slicedImages.Add(image);
            slicedHeights.Add(-1f);
            return image;
        }

        private void FitSlicedImages()
        {
            for (int i = 0; i < slicedImages.Count; i++)
            {
                Image image = slicedImages[i];
                if (image == null || image.sprite == null)
                    continue;
                float height = image.rectTransform.rect.height;
                if (height <= 1f || Mathf.Abs(height - slicedHeights[i]) < 0.5f)
                    continue;
                slicedHeights[i] = height;
                image.pixelsPerUnitMultiplier = image.sprite.rect.height / height;
            }
        }

        /// <summary>A full-screen background that keeps its aspect ratio and covers the whole screen.</summary>
        protected static Image Cover(string name, Transform parent, Sprite sprite, Color top, Color bottom)
        {
            RectTransform holder = UiKit.NewRect(name, parent);
            UiKit.Stretch(holder);
            holder.gameObject.AddComponent<RectMask2D>();

            Image fallback = UiKit.MakeImage("Gradient", holder, UiKit.Rounded("loading_grad_" + name, 64, 0, top, bottom, top, 0, false), Color.white);
            UiKit.Stretch(fallback.rectTransform);

            if (sprite == null)
                return fallback;

            Image image = UiKit.MakeImage("Art", holder, sprite, Color.white);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            AspectRatioFitter fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            return image;
        }

        /// <summary>An aspect-preserving illustration inside a normalized box, with an optional fallback.</summary>
        protected static Image Picture(string name, Transform parent, Sprite sprite, Color fallbackColor)
        {
            Image image = UiKit.MakeImage(name, parent, sprite, sprite != null ? Color.white : fallbackColor);
            image.preserveAspect = true;
            if (sprite == null)
                image.sprite = UiKit.Rounded("loading_fallback_card", 128, 36, Color.white, new Color32(236, 226, 255, 255),
                    new Color32(255, 255, 255, 255), 6, true);
            return image;
        }

        protected static TextMeshProUGUI Label(string name, Transform parent, float size, float minSize, Color color,
            Color outline, float outlineWidth, bool bold = true)
        {
            RectTransform rect = UiKit.NewRect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = bold ? UiKit.BoldFont : UiKit.Font;
            if (font != null)
                text.font = font;
            text.text = string.Empty;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = minSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.richText = true;
            if (outlineWidth > 0f)
            {
                text.outlineWidth = outlineWidth;
                text.outlineColor = outline;
            }
            UiKit.Stretch(text.rectTransform);
            return text;
        }

        /// <summary>
        /// Builds the progress bar: a framed track, a sliced fill driven by real progress, a light sweep and the
        /// percentage label.
        /// </summary>
        protected void BuildBar(Transform parent, string framePath, string fillPath, Color32 frameTop, Color32 frameBottom,
            Color32 fillTop, Color32 fillBottom, float insetX, float insetY, Color percentColor, Color percentOutline)
        {
            BarRect = UiKit.NewRect("ProgressBar", parent);
            BarGroup = BarRect.gameObject.AddComponent<CanvasGroup>();
            BarGroup.blocksRaycasts = false;

            Sprite frameFallback = UiKit.Rounded("loading_frame_" + framePath, 96, 46, frameTop, frameBottom,
                new Color32(255, 255, 255, 255), 5, true);
            Image frame = MakeSliced("Frame", BarRect, SlicedArt(framePath), frameFallback);
            UiKit.Stretch(frame.rectTransform);

            RectTransform fillArea = UiKit.NewRect("FillArea", BarRect);
            fillArea.anchorMin = new Vector2(insetX, insetY);
            fillArea.anchorMax = new Vector2(1f - insetX, 1f - insetY);
            fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            fillArea.gameObject.AddComponent<RectMask2D>();

            Sprite fillFallback = UiKit.Rounded("loading_fill_" + fillPath, 96, 46, fillTop, fillBottom, fillTop, 0, true);
            FillImage = MakeSliced("Fill", fillArea, SlicedArt(fillPath), fillFallback);
            FillRect = FillImage.rectTransform;
            FillRect.anchorMin = Vector2.zero;
            FillRect.anchorMax = new Vector2(0.0001f, 1f);
            FillRect.offsetMin = FillRect.offsetMax = Vector2.zero;

            // The sweep lives inside the fill and is clipped by it, so it only ever lights the filled part.
            FillRect.gameObject.AddComponent<RectMask2D>();
            Image shine = UiKit.MakeImage("Shine", FillRect, UiKit.SoftCircle(), new Color(1f, 1f, 1f, 0.45f));
            ShineRect = shine.rectTransform;
            ShineRect.anchorMin = new Vector2(0f, 0.05f);
            ShineRect.anchorMax = new Vector2(0f, 0.95f);
            ShineRect.sizeDelta = new Vector2(110f, 0f);

            PercentText = Label("Percent", BarRect, 46f, 26f, percentColor, percentOutline, 0.28f);
            PercentText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            PercentText.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            PercentText.text = "0%";
        }

        /// <summary>Light sweeping along the filled part of the bar.</summary>
        protected void AnimateBarShine()
        {
            if (ShineRect == null)
                return;
            ShineRect.anchoredPosition = new Vector2(-120f, 0f);
            Track(ShineRect.DOAnchorPosX(1000f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1));
        }

        /// <summary>Gentle up/down float.</summary>
        protected void Bob(RectTransform rect, float distance, float duration, float delay = 0f)
        {
            rect.anchoredPosition = Vector2.zero;
            Vector2 start = rect.anchoredPosition;
            Track(rect.DOAnchorPosY(start.y + distance, duration).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetDelay(delay));
        }

        protected void Breathe(RectTransform rect, float scale, float duration)
        {
            rect.localScale = Vector3.one;
            Track(rect.DOScale(scale, duration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
        }

        protected void Twinkle(Image image, float duration, float delay)
        {
            image.color = new Color(1f, 1f, 1f, 0f);
            image.rectTransform.localScale = Vector3.one * 0.4f;
            Sequence s = DOTween.Sequence();
            s.AppendInterval(delay);
            s.Append(image.DOFade(1f, duration * 0.4f));
            s.Join(image.rectTransform.DOScale(1f, duration * 0.4f).SetEase(Ease.OutBack));
            s.Join(image.rectTransform.DOLocalRotate(new Vector3(0f, 0f, 45f), duration, RotateMode.LocalAxisAdd));
            s.Append(image.DOFade(0f, duration * 0.6f));
            s.Join(image.rectTransform.DOScale(0.4f, duration * 0.6f));
            s.AppendInterval(duration * 0.8f);
            s.SetLoops(-1);
            Track(s);
        }

        /// <summary>Pop-in used by entrance animations.</summary>
        protected void PopIn(RectTransform rect, float delay, float from = 0.7f)
        {
            rect.localScale = Vector3.one * from;
            Track(rect.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(delay));
        }

        protected void SlideIn(RectTransform rect, Vector2 offset, float delay, float duration = 0.45f)
        {
            Vector2 end = rect.anchoredPosition;
            rect.anchoredPosition = end + offset;
            Track(rect.DOAnchorPos(end, duration).SetEase(Ease.OutCubic).SetDelay(delay));
        }

        /// <summary>Three small pieces hopping in turn: the "busy" indicator.</summary>
        protected RectTransform BuildHoppingPieces(Transform parent, string name, Sprite[] sprites, Color[] fallbacks)
        {
            RectTransform row = UiKit.NewRect(name, parent);
            for (int i = 0; i < 3; i++)
            {
                Sprite sprite = sprites != null && i < sprites.Length ? sprites[i] : null;
                Image piece = UiKit.MakeImage("Piece" + i, row, sprite != null ? sprite : UiKit.SoftCircle(),
                    sprite != null ? Color.white : fallbacks[i]);
                piece.preserveAspect = true;
                piece.rectTransform.anchorMin = piece.rectTransform.anchorMax = new Vector2(0.2f + 0.3f * i, 0.5f);
                piece.rectTransform.sizeDelta = new Vector2(64f, 64f);
            }
            return row;
        }

        protected void AnimateHoppingPieces(RectTransform row)
        {
            if (row == null)
                return;
            for (int i = 0; i < row.childCount; i++)
            {
                RectTransform piece = (RectTransform)row.GetChild(i);
                piece.anchoredPosition = Vector2.zero;
                piece.localRotation = Quaternion.identity;
                Sequence s = DOTween.Sequence();
                s.AppendInterval(i * 0.18f);
                s.Append(piece.DOAnchorPosY(26f, 0.28f).SetEase(Ease.OutQuad));
                s.Join(piece.DOLocalRotate(new Vector3(0f, 0f, 20f), 0.28f));
                s.Append(piece.DOAnchorPosY(0f, 0.28f).SetEase(Ease.InQuad));
                s.Join(piece.DOLocalRotate(Vector3.zero, 0.28f));
                s.AppendInterval(0.6f - i * 0.18f + 0.2f);
                s.SetLoops(-1);
                Track(s);
            }
        }

        /// <summary>Decorative jigsaw pieces drifting slowly around the edges of the screen.</summary>
        protected void AnimateDrifters(RectTransform layer)
        {
            if (layer == null)
                return;
            for (int i = 0; i < layer.childCount; i++)
            {
                RectTransform piece = (RectTransform)layer.GetChild(i);
                float distance = 26f + 10f * (i % 3);
                float duration = 3.2f + 0.7f * (i % 4);
                piece.anchoredPosition = Vector2.zero;
                Track(piece.DOAnchorPosY(distance, duration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
                Track(piece.DOLocalRotate(new Vector3(0f, 0f, (i % 2 == 0 ? 14f : -14f)), duration * 1.3f)
                    .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
            }
        }

        protected static Image Drifter(RectTransform layer, string name, Sprite sprite, Color fallback, Vector2 anchor,
            float size, float rotation, float alpha = 1f)
        {
            Image image = UiKit.MakeImage(name, layer, sprite != null ? sprite : UiKit.SoftCircle(),
                sprite != null ? new Color(1f, 1f, 1f, alpha) : fallback);
            image.preserveAspect = true;
            RectTransform holder = UiKit.NewRect(name + "Holder", layer);
            holder.anchorMin = holder.anchorMax = anchor;
            holder.sizeDelta = new Vector2(size, size);
            holder.localEulerAngles = new Vector3(0f, 0f, rotation);
            image.rectTransform.SetParent(holder, false);
            UiKit.Stretch(image.rectTransform);
            return image;
        }
    }
}
