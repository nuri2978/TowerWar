using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TowerWar
{
    /// <summary>Kulenin takimi, seviyesi, uretimi ve gorunumu.</summary>
    public class Tower : MonoBehaviour
    {
        /// <summary>Birimlerin kuleden ciktigi / kuleye carptigi yaricap.</summary>
        public const float BaseRadius = 0.45f;

        private const float PickRadius = 0.85f;
        private const float PickHeight = 0.5f;

        [SerializeField] private TowerVisualSet visuals;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer selectionRing;
        [SerializeField] private Transform label;
        [SerializeField] private SpriteRenderer labelBadge;
        [SerializeField] private TextMeshPro levelText;
        [SerializeField] private SpriteRenderer[] slotIcons;
        [SerializeField] private Sprite slotFull;
        [SerializeField] private Sprite slotEmpty;
        [SerializeField] private float slotSpacing = 0.24f;

        private readonly List<ConnectionLine> outgoing = new List<ConnectionLine>();
        private UnitPool unitPool;
        private float waveTimer;
        private float punch;

        public int Id { get; private set; }
        public Team Team { get; private set; }
        public int Level { get; private set; }
        public Vector2 Position { get; private set; }

        /// <summary>Acilis sirasina gore giden hatlar (son eleman en son acilan).</summary>
        public IReadOnlyList<ConnectionLine> Outgoing { get { return outgoing; } }
        public int MaxConnections { get { return GameRules.GetMaxConnections(Level); } }
        public bool HasFreeSlot { get { return outgoing.Count < MaxConnections; } }

        public event Action<Tower> LevelChanged;
        /// <summary>(kule, eski takim)</summary>
        public event Action<Tower, Team> Captured;

        public void Initialize(int id, TowerSpawn spawn, UnitPool pool)
        {
            Id = id;
            unitPool = pool;
            Team = spawn.team;
            Level = Mathf.Clamp(spawn.level, GameRules.StartLevel, GameRules.MaxLevel);
            Position = spawn.position;
            transform.position = new Vector3(Position.x, Position.y, 0f);
            body.sortingOrder = SortingOrders.FromY(Position.y);
            waveTimer = GameRules.GetWaveInterval(Level);
            SetSelected(false);
            RefreshVisuals();
        }

        private void Update()
        {
            UpdatePunch();

            if (waveTimer > 0f) waveTimer -= Time.deltaTime;
            // Sayac hat yokken 0'da bekler; hatti ac-kapa yaparak fazladan birim uretilemez.
            if (waveTimer > 0f || outgoing.Count == 0) return;

            waveTimer = GameRules.GetWaveInterval(Level);
            int count = GameRules.GetUnitsPerWave(Level);
            for (int i = 0; i < outgoing.Count; i++)
                unitPool.SpawnWave(Team, this, outgoing[i].To, count);
        }

        /// <summary>Hedefe ulasan tek bir birimin etkisi.</summary>
        public void ReceiveUnit(Team unitTeam)
        {
            if (unitTeam == Team)
            {
                if (Level < GameRules.MaxLevel) SetLevel(Level + 1);
                return;
            }

            punch = 1f;
            // 0 hala sahibinindir; kule ancak 0'in ALTINA inince el degistirir.
            if (Level > 0) SetLevel(Level - 1);
            else Capture(unitTeam);
        }

        private void SetLevel(int newLevel)
        {
            Level = newLevel;
            if (LevelChanged != null) LevelChanged(this); // kademe dustuyse fazla hat burada kopar
            RefreshVisuals();
        }

        private void Capture(Team newTeam)
        {
            Team oldTeam = Team;
            Team = newTeam;
            Level = GameRules.StartLevel;
            waveTimer = GameRules.GetWaveInterval(Level);
            SetSelected(false);
            if (Captured != null) Captured(this, oldTeam);
            RefreshVisuals();
        }

        // Yalnizca ConnectionManager cagirir.
        internal void AddOutgoing(ConnectionLine line) { outgoing.Add(line); RefreshSlots(); }
        internal void RemoveOutgoing(ConnectionLine line) { outgoing.Remove(line); RefreshSlots(); }

        public bool ContainsPoint(Vector2 point)
        {
            return DistanceToPoint(point) <= PickRadius;
        }

        public float DistanceToPoint(Vector2 point)
        {
            return Vector2.Distance(point, Position + Vector2.up * PickHeight);
        }

        public void SetSelected(bool selected)
        {
            selectionRing.enabled = selected;
            selectionRing.color = visuals.GetColor(Team);
        }

        private void RefreshVisuals()
        {
            body.sprite = visuals.GetSprite(Team, Level);
            label.localPosition = new Vector3(0f, visuals.GetLabelHeight(Level), 0f);
            labelBadge.color = Color.Lerp(visuals.GetColor(Team), Color.white, 0.15f);
            levelText.SetText("{0}", Level);
            RefreshSlots();
        }

        private void RefreshSlots()
        {
            int capacity = MaxConnections;
            Color teamColor = visuals.GetColor(Team);
            for (int i = 0; i < slotIcons.Length; i++)
            {
                SpriteRenderer icon = slotIcons[i];
                icon.enabled = i < capacity;
                if (i >= capacity) continue;

                bool used = i < outgoing.Count;
                icon.sprite = used ? slotFull : slotEmpty;
                icon.color = used ? teamColor : Color.white;
                Vector3 p = icon.transform.localPosition;
                p.x = (i - (capacity - 1) * 0.5f) * slotSpacing;
                icon.transform.localPosition = p;
            }
        }

        private void UpdatePunch()
        {
            if (punch <= 0f) return;
            punch = Mathf.Max(0f, punch - Time.deltaTime * 6f);
            body.transform.localScale = new Vector3(1f + 0.06f * punch, 1f - 0.06f * punch, 1f);
        }
    }
}
