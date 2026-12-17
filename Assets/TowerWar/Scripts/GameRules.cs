using UnityEngine;

namespace TowerWar
{
    public enum Team
    {
        Neutral = 0,
        Blue = 1, // Oyuncu
        Red = 2   // Dusman
    }

    /// <summary>
    /// Seviye, kademe, hat kapasitesi ve uretim hizinin TEK kaynagi.
    /// Oyuncu ve yapay zeka ayni kurallari buradan okur; denge ayari icin burayi degistirin.
    /// </summary>
    public static class GameRules
    {
        public const int StartLevel = 1;
        public const int MaxLevel = 60;
        public const int Tier2Level = 20;
        public const int Tier3Level = 40;
        public const int MaxTier = 3;

        public const float SlowestWaveInterval = 1.20f; // 1. seviye
        public const float FastestWaveInterval = 0.65f; // 60. seviye

        /// <summary>1-19 => 1, 20-39 => 2, 40-60 => 3</summary>
        public static int GetTier(int level)
        {
            if (level >= Tier3Level) return 3;
            return level >= Tier2Level ? 2 : 1;
        }

        public static int GetMaxConnections(int level) { return GetTier(level); }

        /// <summary>Her hat icin bir dalgada cikan birim sayisi (tekli / ikili / uclu).</summary>
        public static int GetUnitsPerWave(int level) { return GetTier(level); }

        public static float GetWaveInterval(int level)
        {
            float t = Mathf.InverseLerp(StartLevel, MaxLevel, level);
            return Mathf.Lerp(SlowestWaveInterval, FastestWaveInterval, t);
        }

        /// <summary>Tek bir hattan saniyede akan birim (yapay zekanin tehdit hesabi icin).</summary>
        public static float GetUnitsPerSecond(int level)
        {
            return GetUnitsPerWave(level) / GetWaveInterval(level);
        }
    }

    /// <summary>Cizim sirasi: zemin, hatlar, (y'ye gore) kule ve birimler, etiketler.</summary>
    public static class SortingOrders
    {
        public const int Background = -100;
        public const int Ring = 50;
        public const int Line = 100;
        public const int Preview = 110;
        public const int Label = 5000;

        public static int FromY(float y) { return 2000 - Mathf.RoundToInt(y * 100f); }
    }
}
