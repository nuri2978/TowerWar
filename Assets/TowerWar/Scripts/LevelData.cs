using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerWar
{
    [Serializable]
    public class TowerSpawn
    {
        [Tooltip("Kule tabaninin dunya koordinati. Onerilen alan: x -8..8, y -4.6..2.2")]
        public Vector2 position;
        public Team team = Team.Neutral;
        [Range(GameRules.StartLevel, GameRules.MaxLevel)]
        public int level = GameRules.StartLevel;

        public TowerSpawn() { }

        public TowerSpawn(float x, float y, Team team, int level)
        {
            position = new Vector2(x, y);
            this.team = team;
            this.level = level;
        }
    }

    [CreateAssetMenu(fileName = "Level_00", menuName = "Tower War/Level Data")]
    public class LevelData : ScriptableObject
    {
        public string displayName;
        public Sprite background;
        public List<TowerSpawn> towers = new List<TowerSpawn>();

        [Header("Yapay zeka zorlugu")]
        [Min(0f)] public float aiStartDelay = 3f;
        [Min(0.1f), Tooltip("Iki karar arasindaki sure (sn). Kucukse daha hizli tepki verir.")]
        public float aiThinkInterval = 2f;
        [Range(1, 4), Tooltip("Her dusunmede en fazla kac hat acabilir.")]
        public int aiActionsPerThink = 1;
        [Min(0f), Tooltip("Karar puanina eklenen rastgelelik. Buyukse daha cok hata yapar.")]
        public float aiRandomness = 6f;
    }
}
