using System;
using UnityEngine;

namespace TowerWar
{
    /// <summary>Takimlarin kule sprite'lari ve renkleri.</summary>
    [CreateAssetMenu(fileName = "TowerVisuals", menuName = "Tower War/Tower Visual Set")]
    public class TowerVisualSet : ScriptableObject
    {
        [Serializable]
        public class TeamVisual
        {
            public Color color = Color.white;
            [Tooltip("Sirayla: 1-19, 20-39, 40-60 gorselleri")]
            public Sprite[] tierSprites = new Sprite[GameRules.MaxTier];
        }

        public TeamVisual neutral = new TeamVisual();
        public TeamVisual blue = new TeamVisual();
        public TeamVisual red = new TeamVisual();

        [Tooltip("Her kademede seviye yazisinin kule tabanindan yuksekligi")]
        public float[] labelHeights = { 1.48f, 1.80f, 2.16f };

        public TeamVisual Get(Team team)
        {
            switch (team)
            {
                case Team.Blue: return blue;
                case Team.Red: return red;
                default: return neutral;
            }
        }

        public Color GetColor(Team team) { return Get(team).color; }
        public Sprite GetSprite(Team team, int level) { return Get(team).tierSprites[GameRules.GetTier(level) - 1]; }
        public float GetLabelHeight(int level) { return labelHeights[GameRules.GetTier(level) - 1]; }
    }
}
