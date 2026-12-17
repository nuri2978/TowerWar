using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerWar
{
    /// <summary>LevelData'yi sahneye kurar, kuleleri tutar ve bolum sonucunu bildirir.</summary>
    public class LevelManager : MonoBehaviour
    {
        [SerializeField] private List<LevelData> levels = new List<LevelData>();
        [SerializeField] private Tower towerPrefab;
        [SerializeField] private Transform towerRoot;
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private ConnectionManager connections;
        [SerializeField] private UnitPool unitPool;

        private readonly List<Tower> towers = new List<Tower>();
        private bool finished;

        public IReadOnlyList<Tower> Towers { get { return towers; } }
        public int LevelCount { get { return levels.Count; } }
        public LevelData Current { get; private set; }

        /// <summary>true = oyuncu kazandi</summary>
        public event Action<bool> LevelFinished;

        public void Load(int index)
        {
            Clear();
            Current = levels[index];
            finished = false;
            if (Current.background != null) background.sprite = Current.background;

            for (int i = 0; i < Current.towers.Count; i++)
            {
                Tower tower = Instantiate(towerPrefab, towerRoot);
                tower.name = "Tower_" + i;
                tower.Initialize(i, Current.towers[i], unitPool);
                tower.LevelChanged += connections.EnforceCapacity;
                tower.Captured += OnTowerCaptured;
                towers.Add(tower);
            }
        }

        public void Clear()
        {
            connections.Clear();
            unitPool.ReleaseAll();
            for (int i = 0; i < towers.Count; i++)
            {
                towers[i].gameObject.SetActive(false); // Destroy kare sonunda olur
                Destroy(towers[i].gameObject);
            }
            towers.Clear();
        }

        public Tower FindTowerAt(Vector2 point)
        {
            Tower best = null;
            for (int i = 0; i < towers.Count; i++)
            {
                if (!towers[i].ContainsPoint(point)) continue;
                if (best == null || towers[i].DistanceToPoint(point) < best.DistanceToPoint(point)) best = towers[i];
            }
            return best;
        }

        public int CountTowers(Team team)
        {
            int count = 0;
            for (int i = 0; i < towers.Count; i++)
                if (towers[i].Team == team) count++;
            return count;
        }

        private void OnTowerCaptured(Tower tower, Team oldTeam)
        {
            connections.RemoveAllFrom(tower);
            if (finished) return;

            if (CountTowers(Team.Red) == 0) Finish(true);
            else if (CountTowers(Team.Blue) == 0) Finish(false);
        }

        private void Finish(bool playerWon)
        {
            finished = true;
            if (LevelFinished != null) LevelFinished(playerWon);
        }
    }
}
