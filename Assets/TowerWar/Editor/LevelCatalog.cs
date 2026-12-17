using System.Collections.Generic;

namespace TowerWar.EditorTools
{
    /// <summary>Ilk kurulumda olusturulan 8 bolumun tanimi. Sonrasinda .asset dosyalari Inspector'dan duzenlenir.</summary>
    internal static class LevelCatalog
    {
        internal class Entry
        {
            public string Name;
            public string Map;
            public float StartDelay, ThinkInterval, Randomness;
            public int Actions;
            public List<TowerSpawn> Towers;
        }

        private const Team N = Team.Neutral, B = Team.Blue, R = Team.Red;

        private static TowerSpawn T(float x, float y, Team team, int level) { return new TowerSpawn(x, y, team, level); }

        private static Entry L(string name, string map, float delay, float think, int actions, float random, params TowerSpawn[] towers)
        {
            return new Entry
            {
                Name = name, Map = map, StartDelay = delay, ThinkInterval = think, Actions = actions,
                Randomness = random, Towers = new List<TowerSpawn>(towers)
            };
        }

        internal static readonly Entry[] Levels =
        {
            L("İlk Adım", "Forest", 15f, 5.0f, 1, 14f,
                T(-5.5f, 0.6f, B, 10), T(-4.6f, -3.4f, B, 5), T(0f, -1.2f, N, 5), T(5.5f, -1.0f, R, 6)),

            L("Yol Ayrımı", "Forest", 10f, 4.0f, 1, 12f,
                T(-6.2f, -1.2f, B, 12), T(-2.6f, 1.8f, N, 5), T(-2.2f, -4.0f, N, 5),
                T(2.4f, 1.4f, N, 8), T(2.8f, -3.8f, N, 8), T(6.3f, -1.0f, R, 10)),

            L("İki Cephe", "Autumn", 8f, 3.2f, 1, 10f,
                T(-6.6f, 1.4f, B, 12), T(-6.0f, -3.6f, B, 10), T(-1.8f, -1.0f, N, 8), T(1.6f, 1.9f, N, 6),
                T(1.9f, -4.2f, N, 6), T(6.4f, 1.2f, R, 12), T(6.0f, -3.4f, R, 6)),

            L("Kale Kapısı", "Autumn", 7f, 2.6f, 1, 8f,
                T(-6.8f, -1.2f, B, 20), T(-4.0f, 2.0f, N, 5), T(-3.8f, -4.3f, N, 5), T(0.1f, -0.8f, N, 18),
                T(3.9f, 1.7f, N, 8), T(4.2f, -4.0f, N, 8), T(7.0f, -1.4f, R, 20)),

            L("Buz Geçidi", "Winter", 6f, 2.2f, 1, 7f,
                T(-7.0f, 1.6f, B, 18), T(-6.6f, -3.8f, B, 15), T(-3.0f, -1.2f, N, 6), T(0.2f, 2.0f, N, 12),
                T(-0.1f, -4.4f, N, 12), T(3.2f, -1.0f, N, 10), T(6.8f, 1.8f, R, 18), T(6.9f, -3.6f, R, 15)),

            L("Kuşatma", "Winter", 5f, 1.8f, 2, 6f,
                T(0.2f, -1.2f, B, 20), T(-3.6f, -3.6f, N, 8), T(3.4f, 1.5f, N, 8), T(-3.3f, 1.8f, N, 10),
                T(3.7f, -4.0f, N, 10), T(-7.2f, -0.8f, R, 18), T(7.2f, -1.4f, R, 18), T(0.4f, 2.2f, N, 14)),

            L("Demir Çember", "Dusk", 5f, 1.5f, 2, 4f,
                T(-7.2f, -1.2f, B, 22), T(-4.4f, 2.0f, B, 10), T(-4.2f, -4.4f, N, 6), T(-1.0f, -0.9f, N, 15),
                T(1.4f, 2.1f, N, 12), T(1.7f, -4.3f, N, 12), T(4.4f, -1.4f, N, 8), T(7.2f, 1.5f, R, 22), T(7.0f, -4.0f, R, 14)),

            L("Kızıl Taht", "Dusk", 4f, 1.1f, 3, 2f,
                T(-7.3f, 1.4f, B, 22), T(-7.0f, -3.7f, B, 20), T(-4.0f, -1.2f, N, 8), T(-1.6f, 2.1f, N, 15),
                T(-1.3f, -4.4f, N, 15), T(1.2f, -1.0f, N, 25), T(4.1f, 1.9f, N, 12), T(4.3f, -3.9f, N, 12), T(7.4f, -1.1f, R, 40))
        };
    }
}
