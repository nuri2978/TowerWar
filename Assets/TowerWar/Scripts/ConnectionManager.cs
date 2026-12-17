using System.Collections.Generic;
using UnityEngine;

namespace TowerWar
{
    public enum ConnectResult
    {
        Created,
        Reversed,
        AlreadyExists,
        NoFreeSlot,
        Invalid
    }

    /// <summary>
    /// Hat acma, kesme, ters cevirme ve kapasite kurallari.
    /// Oyuncu da yapay zeka da hatlari YALNIZCA buradan yonetir.
    /// </summary>
    public class ConnectionManager : MonoBehaviour
    {
        [SerializeField] private ConnectionLine linePrefab;
        [SerializeField] private TowerVisualSet visuals;

        private readonly List<ConnectionLine> lines = new List<ConnectionLine>();

        public IReadOnlyList<ConnectionLine> Lines { get { return lines; } }

        /// <summary>Hicbir seyi degistirmeden sonucu soyler (onizleme ve AI icin).</summary>
        public ConnectResult Evaluate(Tower from, Tower to)
        {
            if (from == null || to == null || from == to || from.Team == Team.Neutral) return ConnectResult.Invalid;
            if (Find(from, to) != null) return ConnectResult.AlreadyExists;
            if (!from.HasFreeSlot) return ConnectResult.NoFreeSlot;

            ConnectionLine opposite = Find(to, from);
            return opposite != null && to.Team == from.Team ? ConnectResult.Reversed : ConnectResult.Created;
        }

        public ConnectResult TryConnect(Tower from, Tower to)
        {
            ConnectResult result = Evaluate(from, to);
            if (result == ConnectResult.Reversed) Remove(Find(to, from));
            if (result != ConnectResult.Created && result != ConnectResult.Reversed) return result;

            ConnectionLine line = Instantiate(linePrefab, transform);
            line.Initialize(from, to, visuals.GetColor(from.Team));
            lines.Add(line);
            from.AddOutgoing(line);
            RefreshContested(from, to);
            return result;
        }

        public void Remove(ConnectionLine line)
        {
            if (line == null || !lines.Remove(line)) return;
            line.From.RemoveOutgoing(line);
            RefreshContested(line.From, line.To);
            Destroy(line.gameObject);
        }

        public void RemoveAllFrom(Tower tower)
        {
            while (tower.Outgoing.Count > 0) Remove(tower.Outgoing[tower.Outgoing.Count - 1]);
        }

        /// <summary>Kademe dusunce limiti asan EN SON acilmis hatlari koparir.</summary>
        public void EnforceCapacity(Tower tower)
        {
            while (tower.Outgoing.Count > tower.MaxConnections)
                Remove(tower.Outgoing[tower.Outgoing.Count - 1]);
        }

        public ConnectionLine Find(Tower from, Tower to)
        {
            IReadOnlyList<ConnectionLine> outgoing = from.Outgoing;
            for (int i = 0; i < outgoing.Count; i++)
                if (outgoing[i].To == to) return outgoing[i];
            return null;
        }

        /// <summary>a-b kesme hareketinin uzerinden gectigi, verilen takima ait hatlari siler.</summary>
        public int CutAcross(Vector2 a, Vector2 b, Team team)
        {
            int cut = 0;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                ConnectionLine line = lines[i];
                if (line.Team != team || !Geometry2D.SegmentsIntersect(a, b, line.Start, line.End)) continue;
                Remove(line);
                cut++;
            }
            return cut;
        }

        public ConnectionLine FindNearest(Vector2 point, float maxDistance, Team team)
        {
            ConnectionLine best = null;
            float bestDistance = maxDistance;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Team != team) continue;
                float distance = Geometry2D.DistanceToSegment(point, lines[i].Start, lines[i].End);
                if (distance > bestDistance) continue;
                best = lines[i];
                bestDistance = distance;
            }
            return best;
        }

        public void Clear()
        {
            for (int i = lines.Count - 1; i >= 0; i--) Remove(lines[i]);
        }

        private void RefreshContested(Tower a, Tower b)
        {
            ConnectionLine ab = Find(a, b);
            ConnectionLine ba = Find(b, a);
            if (ab != null) ab.SetContested(ba != null);
            if (ba != null) ba.SetContested(ab != null);
        }
    }
}
