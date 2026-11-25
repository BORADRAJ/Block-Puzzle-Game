using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Celebration and coin sounds. All playback goes through <see cref="SoundManager.PlaySFX"/>, so the game's
    /// sound ON/OFF setting is respected. The popper and sparkle reuse the game's own clips (Resources/Audio); the
    /// coin chime is a tiny synthesized "ting" so no extra audio file is shipped.
    /// </summary>
    public static class CelebrationSounds
    {
        public const string Popper = "Audio/celebrate_popper";
        public const string Sparkle = "Audio/celebrate_sparkle";

        private static AudioClip coinChime;
        private static float lastCoinAt = -1f;

        public static void Play(string resource)
        {
            if (SoundManager.Instance == null)
                return;
            AudioClip clip = Resources.Load<AudioClip>(resource);
            if (clip != null)
                SoundManager.Instance.PlaySFX(clip);
        }

        /// <summary>A short coin "ting" for each coin landing on the balance (throttled so a burst stays pleasant).</summary>
        public static void Coin()
        {
            if (SoundManager.Instance == null || Time.unscaledTime - lastCoinAt < 0.06f)
                return;
            lastCoinAt = Time.unscaledTime;
            if (coinChime == null)
                coinChime = BuildChime();
            SoundManager.Instance.PlaySFX(coinChime);
        }

        private static AudioClip BuildChime()
        {
            const int rate = 22050;
            int length = (int)(rate * 0.16f);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * 30f) * Mathf.Min(1f, t * 400f);
                // Two bright partials, like a small coin.
                data[i] = env * (0.55f * Mathf.Sin(2f * Mathf.PI * 1760f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 2640f * t)) * 0.5f;
            }
            AudioClip clip = AudioClip.Create("CoinChime", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
