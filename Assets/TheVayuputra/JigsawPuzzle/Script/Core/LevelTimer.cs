using System;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Countdown for the level being played. Raises <see cref="TimeUp"/> once
    /// when it reaches zero. The gameplay header only displays this value.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelTimer : MonoBehaviour
    {
        [Header("Time limit per difficulty (seconds)")]
        [SerializeField] private float easySeconds = 300f;
        [SerializeField] private float mediumSeconds = 300f;
        [SerializeField] private float hardSeconds = 300f;

        private int pauseRequests;

        public float RemainingSeconds { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsPaused => pauseRequests > 0;

        public event Action TimeUp;

        public float GetDuration(LevelDifficulty difficulty)
        {
            switch (difficulty)
            {
                case LevelDifficulty.Hard: return hardSeconds;
                case LevelDifficulty.Medium: return mediumSeconds;
                default: return easySeconds;
            }
        }

        public void Begin(float seconds)
        {
            RemainingSeconds = Mathf.Max(0f, seconds);
            pauseRequests = 0;
            IsRunning = RemainingSeconds > 0f;
        }

        public void Stop()
        {
            IsRunning = false;
        }

        // Pause and Resume are counted, so two systems can pause independently.
        public void Pause()
        {
            pauseRequests++;
        }

        public void Resume()
        {
            pauseRequests = Mathf.Max(0, pauseRequests - 1);
        }

        private void Update()
        {
            if (!IsRunning || IsPaused)
                return;

            RemainingSeconds -= Time.deltaTime;
            if (RemainingSeconds > 0f)
                return;

            RemainingSeconds = 0f;
            IsRunning = false;
            TimeUp?.Invoke();
        }
    }
}
