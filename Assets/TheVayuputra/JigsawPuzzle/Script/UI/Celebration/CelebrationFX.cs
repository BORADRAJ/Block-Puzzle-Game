using System.Collections;
using JigsawPuzzleGame.AppUI;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Unity Particle System effects shown above overlay UI. Overlay canvases always draw after cameras, so the
    /// particles are rendered by a small dedicated camera (far from the game world) into a half-resolution texture,
    /// and that texture is shown by a full-screen RawImage on its own overlay canvas: above the Level Completed popup,
    /// below Settings / coin flights / loading, and never blocking taps. The camera only runs while effects play.
    /// </summary>
    public sealed class CelebrationFX : MonoBehaviour
    {
        private const int SortingOrder = 300;          // above game popups (0), below Settings (4000)
        private const float OrthoSize = 9.6f;          // 1920 reference px tall = 19.2 units -> 1 unit = 100 px
        private static readonly Vector3 Origin = new Vector3(5000f, 5000f, 0f); // far from the game world

        private static CelebrationFX instance;

        private Camera fxCamera;
        private RenderTexture target;
        private RawImage screenImage;
        private Canvas overlay;
        private Transform world;
        private Material baseMaterial;
        private float runUntil;

        private ParticleSystem confettiLeft, confettiRight, stars, sparkles, fireworkA, fireworkB;

        public static CelebrationFX Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("CelebrationFX");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<CelebrationFX>();
                }
                return instance;
            }
        }

        private void Awake()
        {
            BuildOverlay();
            BuildCamera();
            BuildSystems();
            SetRunning(false);
        }

        private void OnDestroy()
        {
            if (target != null)
                target.Release();
            if (world != null)
                Destroy(world.gameObject);
            if (instance == this)
                instance = null;
        }

        private void Update()
        {
            if (fxCamera.enabled && Time.unscaledTime > runUntil && !AnyAlive())
                SetRunning(false);
        }

        // ------------------------------------------------------------------ public effects

        /// <summary>Confetti from both sides plus two small firework bursts near the top.</summary>
        public void Confetti()
        {
            Run(4f);
            Place(confettiLeft, new Vector2(-0.02f, 0.3f));
            Place(confettiRight, new Vector2(1.02f, 0.3f));
            Place(fireworkA, new Vector2(0.22f, 0.8f));
            Place(fireworkB, new Vector2(0.8f, 0.74f));
            confettiLeft.Play();
            confettiRight.Play();
            fireworkA.Play();
            fireworkB.Play();
        }

        /// <summary>Golden stars bursting out of a UI element (e.g. the Level Completed title).</summary>
        public void StarBurst(RectTransform at)
        {
            Run(2.5f);
            Place(stars, ViewportOf(at));
            stars.Play();
        }

        /// <summary>Twinkling glitter around a UI element.</summary>
        public void Sparkle(RectTransform at, int count = 14)
        {
            Run(2f);
            Place(sparkles, ViewportOf(at));
            var shape = sparkles.shape;
            shape.radius = Mathf.Clamp(WorldSizeOf(at) * 0.45f, 0.5f, 3.5f);
            sparkles.Emit(count);
        }

        // ------------------------------------------------------------------ build

        private void BuildOverlay()
        {
            overlay = gameObject.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.overrideSorting = true;
            overlay.sortingOrder = SortingOrder;
            // No GraphicRaycaster: effects never block buttons.
            GameObject holder = new GameObject("Effects", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            holder.transform.SetParent(transform, false);
            screenImage = holder.GetComponent<RawImage>();
            screenImage.raycastTarget = false;
            UiKit.Stretch(screenImage.rectTransform);
        }

        private void BuildCamera()
        {
            // Its own root: under the overlay canvas it would inherit the canvas' screen-space scale.
            world = new GameObject("CelebrationFX World").transform;
            DontDestroyOnLoad(world.gameObject);
            world.position = Origin;

            GameObject camGo = new GameObject("FXCamera");
            camGo.transform.SetParent(world, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
            fxCamera = camGo.AddComponent<Camera>();
            fxCamera.orthographic = true;
            fxCamera.orthographicSize = OrthoSize;
            fxCamera.clearFlags = CameraClearFlags.SolidColor;
            fxCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            fxCamera.nearClipPlane = 0.1f;
            fxCamera.farClipPlane = 40f;
            fxCamera.allowHDR = false;
            fxCamera.allowMSAA = false;
            fxCamera.useOcclusionCulling = false;
            fxCamera.depth = -100f;
            EnsureTarget();

            // Particles draw with the same shader the game's existing confetti uses (always in the build).
            Shader shader = Shader.Find("Sprites/Default");
            if (LevelManager.Instance != null && LevelManager.Instance.levelCompleteParticle != null)
            {
                var r = LevelManager.Instance.levelCompleteParticle.GetComponentInChildren<ParticleSystemRenderer>(true);
                if (r != null && r.sharedMaterial != null)
                    shader = r.sharedMaterial.shader;
            }
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            baseMaterial = new Material(shader);
        }

        private void EnsureTarget()
        {
            int w = Mathf.Max(64, Screen.width / 2), h = Mathf.Max(64, Screen.height / 2);
            if (target != null && target.width == w && target.height == h)
                return;
            if (target != null)
                target.Release();
            target = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "CelebrationFX", useMipMap = false };
            fxCamera.targetTexture = target;
            screenImage.texture = target;
        }

        private void BuildSystems()
        {
            Texture confetti = UiKit.Rounded("celebration_confetti", 24, 3, Color.white, new Color(0.86f, 0.86f, 0.86f), Color.white, 0, false).texture;
            Texture star = (UiKit.LoadSprite("UI/Loading/Transitions/star_gold") ?? UiKit.SoftCircle()).texture;
            Texture sparkle = (UiKit.LoadSprite("UI/Loading/Startup/sparkle") ?? UiKit.SoftCircle()).texture;
            Texture dot = UiKit.SoftCircle().texture;

            Gradient party = Palette(new Color32(255, 92, 170, 255), new Color32(255, 214, 50, 255), new Color32(80, 170, 255, 255),
                new Color32(120, 220, 90, 255), new Color32(170, 100, 255, 255), new Color32(255, 140, 40, 255));

            confettiLeft = Confetti("ConfettiLeft", confetti, party, 30f);
            confettiRight = Confetti("ConfettiRight", confetti, party, -30f);

            // Golden stars.
            stars = Make("Stars", star, 16);
            var m = stars.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            m.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            m.gravityModifier = 0.45f;
            Burst(stars, 12);
            Circle(stars, 0.4f);
            Spin(stars, 180f);
            FadeShrink(stars, 0.6f);

            // Twinkling glitter (emitted on demand).
            sparkles = Make("Sparkles", sparkle, 60);
            m = sparkles.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.65f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 0.85f), new Color(1f, 0.85f, 0.4f));
            Circle(sparkles, 1.2f);
            var size = sparkles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));
            Spin(sparkles, 120f);

            fireworkA = Firework("FireworkA", dot, party, 0.45f);
            fireworkB = Firework("FireworkB", dot, party, 0.85f);
        }

        private ParticleSystem Confetti(string name, Texture tex, Gradient colors, float angle)
        {
            ParticleSystem ps = Make(name, tex, 60);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 3.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(12f, 17f);
            m.startSize3D = true;
            m.startSizeX = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
            m.startSizeY = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
            m.startSizeZ = 1f;
            m.startRotation3D = true;
            m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            m.gravityModifier = 1.15f;
            Burst(ps, 55);

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ps.transform.localEulerAngles = new Vector3(0f, 0f, -angle); // aim up and toward the centre

            // Flutter: 3D tumbling plus air drag.
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 3.2f;
            limit.dampen = 0.1f;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.5f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            Fade(ps, 0.8f);
            return ps;
        }

        private ParticleSystem Firework(string name, Texture tex, Gradient colors, float delay)
        {
            ParticleSystem ps = Make(name, tex, 40);
            var m = ps.main;
            m.startDelay = delay;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            m.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            m.gravityModifier = 0.35f;
            Burst(ps, 34);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.05f;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1.5f;
            limit.dampen = 0.08f;
            FadeShrink(ps, 0.5f);
            return ps;
        }

        private ParticleSystem Make(string name, Texture tex, int max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(world, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false;
            m.loop = false;
            m.duration = 1f;
            m.maxParticles = max;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.useUnscaledTime = true;
            m.scalingMode = ParticleSystemScalingMode.Local;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = new Material(baseMaterial) { mainTexture = tex };
            r.sortingOrder = 0;
            return ps;
        }

        // ------------------------------------------------------------------ helpers

        private static void Burst(ParticleSystem ps, int count)
        {
            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        private static void Circle(ParticleSystem ps, float radius)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
        }

        private static void Spin(ParticleSystem ps, float degrees)
        {
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-degrees * Mathf.Deg2Rad, degrees * Mathf.Deg2Rad);
        }

        private static void Fade(ParticleSystem ps, float fadeStart)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, fadeStart), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        private static void FadeShrink(ParticleSystem ps, float fadeStart)
        {
            Fade(ps, fadeStart);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f)));
        }

        private static Gradient Palette(params Color32[] colors)
        {
            Gradient g = new Gradient { mode = GradientMode.Fixed };
            GradientColorKey[] keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                keys[i] = new GradientColorKey(colors[i], (i + 1f) / colors.Length);
            g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        private void Run(float seconds)
        {
            EnsureTarget();
            SetRunning(true);
            runUntil = Mathf.Max(runUntil, Time.unscaledTime + seconds);
        }

        private void SetRunning(bool on)
        {
            fxCamera.enabled = on;
            screenImage.enabled = on;
            if (!on && target != null)
            {
                // Leave a clear texture so the next start never flashes an old frame.
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
                RenderTexture.active = previous;
            }
        }

        private bool AnyAlive()
        {
            foreach (ParticleSystem ps in new[] { confettiLeft, confettiRight, stars, sparkles, fireworkA, fireworkB })
                if (ps != null && ps.IsAlive(true))
                    return true;
            return false;
        }

        private void Place(ParticleSystem ps, Vector2 viewport)
        {
            Vector3 p = fxCamera.ViewportToWorldPoint(new Vector3(viewport.x, viewport.y, 10f));
            p.z = Origin.z;
            ps.transform.position = p;
        }

        private static Vector2 ViewportOf(RectTransform rect)
        {
            if (rect == null)
                return new Vector2(0.5f, 0.6f);
            Vector3[] c = new Vector3[4];
            rect.GetWorldCorners(c);
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            Vector2 s = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) * 0.5f);
            return new Vector2(s.x / Mathf.Max(1, Screen.width), s.y / Mathf.Max(1, Screen.height));
        }

        private float WorldSizeOf(RectTransform rect)
        {
            if (rect == null)
                return 2f;
            Vector3[] c = new Vector3[4];
            rect.GetWorldCorners(c);
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            float px = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(cam, c[0]), RectTransformUtility.WorldToScreenPoint(cam, c[2]));
            return px / Mathf.Max(1, Screen.height) * OrthoSize * 2f;
        }
    }
}
