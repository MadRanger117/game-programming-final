using UnityEngine;

namespace ZombieEscape
{
    /// <summary>Player-facing settings persisted in PlayerPrefs.</summary>
    public static class GameSettings
    {
        public static float Sensitivity
        {
            get => PlayerPrefs.GetFloat("ze_sens", 1f);
            set => PlayerPrefs.SetFloat("ze_sens", value);
        }

        public static float Volume
        {
            get => PlayerPrefs.GetFloat("ze_vol", 0.8f);
            set { PlayerPrefs.SetFloat("ze_vol", value); AudioListener.volume = value; }
        }

        public static float Fov
        {
            get => PlayerPrefs.GetFloat("ze_fov", 75f);
            set => PlayerPrefs.SetFloat("ze_fov", value);
        }

        /// <summary>Best completion time in seconds, or -1 if the game was never completed.</summary>
        public static float BestTime
        {
            get => PlayerPrefs.GetFloat("ze_best", -1f);
            set { PlayerPrefs.SetFloat("ze_best", value); PlayerPrefs.Save(); }
        }

        public static void Apply()
        {
            AudioListener.volume = Volume;
        }

        public static string FormatTime(float t)
        {
            if (t < 0) return "--:--.--";
            int m = (int)(t / 60f);
            float s = t - m * 60f;
            return $"{m:00}:{s:00.00}";
        }
    }
}
