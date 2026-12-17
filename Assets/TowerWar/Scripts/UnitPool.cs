using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace TowerWar
{
    /// <summary>
    /// Askerlerin object pool'u, hareketi, yol carpismasi ve hedefe varisi.
    /// Birimler koridora (kule cifti) gore tutulur; hizlari esit oldugu icin her liste en ondekinden
    /// en arkadakine siralidir. Bu sayede fizik motoru olmadan, kare atlamasina karsi da guvenli
    /// mesafe kontrolu yapilir.
    /// </summary>
    public class UnitPool : MonoBehaviour
    {
        private class Lane
        {
            public readonly List<Unit> Forward = new List<Unit>();  // kucuk Id -> buyuk Id
            public readonly List<Unit> Backward = new List<Unit>(); // buyuk Id -> kucuk Id
        }

        [SerializeField] private Unit bluePrefab;
        [SerializeField] private Unit redPrefab;
        [SerializeField] private float unitSpeed = 1.6f;
        [SerializeField, Tooltip("Karsilikli iki birimin carpistigi mesafe")] private float contactDistance = 0.3f;
        [SerializeField, Tooltip("Ikili/uclu dalgada yan yana aralik")] private float formationSpacing = 0.24f;
        [SerializeField] private int defaultCapacity = 64;
        [SerializeField] private int maxPoolSize = 400;

        private readonly Dictionary<long, Lane> lanes = new Dictionary<long, Lane>();
        private ObjectPool<Unit> bluePool;
        private ObjectPool<Unit> redPool;

        public int ActiveCount { get; private set; }

        private void Awake()
        {
            bluePool = CreatePool(bluePrefab);
            redPool = CreatePool(redPrefab);
        }

        private ObjectPool<Unit> CreatePool(Unit prefab)
        {
            return new ObjectPool<Unit>(
                () => Instantiate(prefab, transform),
                unit => unit.gameObject.SetActive(true),
                unit => unit.gameObject.SetActive(false),
                unit => Destroy(unit.gameObject),
                false, defaultCapacity, maxPoolSize);
        }

        public void SpawnWave(Team team, Tower source, Tower target, int count)
        {
            List<Unit> list = GetList(source, target);
            ObjectPool<Unit> pool = PoolOf(team);
            for (int i = 0; i < count; i++)
            {
                Unit unit = pool.Get();
                unit.Launch(team, source, target, (i - (count - 1) * 0.5f) * formationSpacing);
                list.Add(unit);
                ActiveCount++;
            }
        }

        private void Update()
        {
            float step = unitSpeed * Time.deltaTime;
            if (step <= 0f) return;

            foreach (Lane lane in lanes.Values)
            {
                AdvanceAll(lane.Forward, step);
                AdvanceAll(lane.Backward, step);
                ResolveCollisions(lane);
                ResolveArrivals(lane.Forward);
                ResolveArrivals(lane.Backward);
            }
        }

        private static void AdvanceAll(List<Unit> units, float step)
        {
            for (int i = 0; i < units.Count; i++) units[i].Advance(step);
        }

        /// <summary>Karsilasan mavi ve kirmizi birimler 1'e 1 yok olur.</summary>
        private void ResolveCollisions(Lane lane)
        {
            List<Unit> forward = lane.Forward;
            List<Unit> backward = lane.Backward;
            int f = 0;
            while (f < forward.Count)
            {
                Unit a = forward[f];
                bool destroyed = false;
                for (int b = 0; b < backward.Count; b++)
                {
                    Unit other = backward[b];
                    // Liste onden arkaya sirali: bu temas etmiyorsa arkadakiler de etmez.
                    if (a.Distance + other.Distance < a.PathLength - contactDistance) break;
                    if (a.Team == other.Team) continue;

                    backward.RemoveAt(b);
                    forward.RemoveAt(f);
                    Release(other);
                    Release(a);
                    destroyed = true;
                    break;
                }
                if (!destroyed) f++;
            }
        }

        private void ResolveArrivals(List<Unit> units)
        {
            while (units.Count > 0 && units[0].HasArrived)
            {
                Unit unit = units[0];
                units.RemoveAt(0);
                Tower target = unit.Target;
                Team team = unit.Team;
                Release(unit);
                target.ReceiveUnit(team);
            }
        }

        public void ReleaseAll()
        {
            foreach (Lane lane in lanes.Values)
            {
                for (int i = 0; i < lane.Forward.Count; i++) Release(lane.Forward[i]);
                for (int i = 0; i < lane.Backward.Count; i++) Release(lane.Backward[i]);
            }
            lanes.Clear();
        }

        private void Release(Unit unit)
        {
            PoolOf(unit.Team).Release(unit);
            ActiveCount--;
        }

        private ObjectPool<Unit> PoolOf(Team team) { return team == Team.Blue ? bluePool : redPool; }

        private List<Unit> GetList(Tower source, Tower target)
        {
            bool forward = source.Id < target.Id;
            long key = forward ? ((long)source.Id << 32) | (uint)target.Id
                               : ((long)target.Id << 32) | (uint)source.Id;
            Lane lane;
            if (!lanes.TryGetValue(key, out lane))
            {
                lane = new Lane();
                lanes.Add(key, lane);
            }
            return forward ? lane.Forward : lane.Backward;
        }
    }
}
