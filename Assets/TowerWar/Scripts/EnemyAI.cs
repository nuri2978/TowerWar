using System.Collections.Generic;
using UnityEngine;

namespace TowerWar
{
    /// <summary>
    /// Oyuncuyla ayni GameRules ve ConnectionManager uzerinden oynar; ek avantaji yoktur.
    /// Her dusunmede sirayla: (1) tehdit altindaki kulelerini korur, (2) bos slotlari en iyi
    /// saldiri/takviye hedefiyle doldurur, (3) verimsiz hatlari daha iyi hedefe cevirir.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Red;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private ConnectionManager connections;

        [Header("Karar ayarlari")]
        [SerializeField, Tooltip("Kule bu sureden (sn) once dusecekse tehdit altindadir")] private float threatHorizon = 14f;
        [SerializeField, Tooltip("Bir hat en az bu kadar sn korunur")] private float minLineAge = 7f;
        [SerializeField, Tooltip("Hat degistirmek icin gereken puan farki")] private float switchMargin = 10f;

        private float timer;
        private float thinkInterval = 2f;
        private int actionsPerThink = 1;
        private float randomness;

        public void Begin(LevelData level)
        {
            timer = level.aiStartDelay;
            thinkInterval = level.aiThinkInterval;
            actionsPerThink = level.aiActionsPerThink;
            randomness = level.aiRandomness;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = thinkInterval;
            Think();
        }

        private void Think()
        {
            for (int i = 0; i < actionsPerThink; i++)
                if (!TryDefend() && !TryUseFreeSlot() && !TrySwitchLine()) return;
        }

        // ---------------------------------------------------------------- 1) Savunma

        private bool TryDefend()
        {
            IReadOnlyList<Tower> towers = levelManager.Towers;
            Tower victim = null;
            float shortest = threatHorizon;
            for (int i = 0; i < towers.Count; i++)
            {
                if (towers[i].Team != team) continue;
                float time = TimeUntilFall(towers[i]);
                if (time >= shortest) continue;
                // Yapilabilecek bir sey yoksa siradaki tehdide bak.
                if (FindBlockTarget(towers[i]) == null && FindHelper(towers[i]) == null) continue;
                victim = towers[i];
                shortest = time;
            }
            if (victim == null) return false;

            // Once saldirgana karsi hat acip birimlerini yolda karsila.
            Tower attacker = FindBlockTarget(victim);
            if (attacker != null) return Connect(victim, attacker);

            // Olmazsa en uygun komsudan takviye gonder; gerekirse saldiri hattini birak.
            Tower helper = FindHelper(victim);
            if (!helper.HasFreeSlot) connections.Remove(FindWeakestLine(helper));
            return Connect(helper, victim);
        }

        private Tower FindBlockTarget(Tower victim)
        {
            if (!victim.HasFreeSlot) return null;
            Tower best = null;
            float bestRate = 0f;
            IReadOnlyList<ConnectionLine> lines = connections.Lines;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].To != victim || lines[i].Team == team) continue;
                if (connections.Find(victim, lines[i].From) != null) continue;
                float rate = EffectiveRate(lines[i]);
                if (rate <= bestRate) continue;
                bestRate = rate;
                best = lines[i].From;
            }
            return best;
        }

        private Tower FindHelper(Tower victim)
        {
            IReadOnlyList<Tower> towers = levelManager.Towers;
            Tower best = null;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower candidate = towers[i];
                if (candidate.Team != team || candidate == victim) continue;
                if (connections.Find(candidate, victim) != null) continue;
                if (TimeUntilFall(candidate) < threatHorizon) continue;
                if (!candidate.HasFreeSlot && FindWeakestLine(candidate) == null) continue;

                float score = candidate.Level * 0.5f - Vector2.Distance(candidate.Position, victim.Position) * 2f
                              + (candidate.HasFreeSlot ? 12f : 0f);
                if (score <= bestScore) continue;
                bestScore = score;
                best = candidate;
            }
            return best;
        }

        // ---------------------------------------------------------------- 2) Bos slotlar

        private bool TryUseFreeSlot()
        {
            IReadOnlyList<Tower> towers = levelManager.Towers;
            Tower bestFrom = null;
            Tower bestTo = null;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < towers.Count; i++)
            {
                if (towers[i].Team != team || !towers[i].HasFreeSlot) continue;
                float score;
                Tower target = FindBestTarget(towers[i], out score);
                if (target == null || score <= bestScore) continue;
                bestScore = score;
                bestFrom = towers[i];
                bestTo = target;
            }
            return bestFrom != null && Connect(bestFrom, bestTo);
        }

        // ---------------------------------------------------------------- 3) Hat degistirme

        private bool TrySwitchLine()
        {
            IReadOnlyList<Tower> towers = levelManager.Towers;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower from = towers[i];
                if (from.Team != team) continue;
                ConnectionLine weakest = FindWeakestLine(from);
                if (weakest == null) continue;

                float score;
                Tower target = FindBestTarget(from, out score);
                if (target == null || score < Score(from, weakest.To) + switchMargin) continue;
                connections.Remove(weakest);
                return Connect(from, target);
            }
            return false;
        }

        /// <summary>Yeterince eski ve bir saldiriyi karsilamayan en dusuk puanli hat.</summary>
        private ConnectionLine FindWeakestLine(Tower from)
        {
            ConnectionLine weakest = null;
            float lowest = float.PositiveInfinity;
            for (int i = 0; i < from.Outgoing.Count; i++)
            {
                ConnectionLine line = from.Outgoing[i];
                if (line.Age < minLineAge || connections.Find(line.To, from) != null) continue;
                float score = Score(from, line.To);
                if (score >= lowest) continue;
                lowest = score;
                weakest = line;
            }
            return weakest;
        }

        // ---------------------------------------------------------------- Puanlama

        private Tower FindBestTarget(Tower from, out float bestScore)
        {
            IReadOnlyList<Tower> towers = levelManager.Towers;
            Tower best = null;
            bestScore = float.NegativeInfinity;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower to = towers[i];
                if (to == from || connections.Find(from, to) != null) continue;
                // Bizi besleyen dost hatti ters cevirip sonsuz donguye girme.
                if (to.Team == team && connections.Find(to, from) != null) continue;

                float score = Score(from, to) + Random.Range(0f, randomness);
                if (score <= bestScore) continue;
                bestScore = score;
                best = to;
            }
            return best;
        }

        private float Score(Tower from, Tower to)
        {
            float distance = Vector2.Distance(from.Position, to.Position);
            return to.Team == team ? ScoreReinforce(from, to, distance) : ScoreAttack(to, distance);
        }

        private float ScoreAttack(Tower to, float distance)
        {
            float score = 34f - to.Level - distance * 2f;
            score += IncomingRate(to, true) * 4f;   // baslanmis saldiriyi bitir
            score -= IncomingRate(to, false) * 3f;  // beslenen kule pahali hedeftir
            if (to.Team == Team.Neutral) score += 4f;
            return score;
        }

        private float ScoreReinforce(Tower from, Tower to, float distance)
        {
            if (to.Level >= GameRules.MaxLevel) return -100f;
            int nextTier = to.Level < GameRules.Tier2Level ? GameRules.Tier2Level
                         : to.Level < GameRules.Tier3Level ? GameRules.Tier3Level : GameRules.MaxLevel;
            float score = 20f - distance * 2f - (nextTier - to.Level) * 0.4f;
            if (to.Level < from.Level) score -= 4f; // tek bir kuleyi buyutmek daha verimli
            return score;
        }

        private float IncomingRate(Tower tower, bool ours)
        {
            float rate = 0f;
            IReadOnlyList<ConnectionLine> lines = connections.Lines;
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].To == tower && (lines[i].Team == team) == ours) rate += EffectiveRate(lines[i]);
            return rate;
        }

        /// <summary>Karsi hatla yolda yok olanlar dusuldukten sonra hedefe varan birim/sn.</summary>
        private float EffectiveRate(ConnectionLine line)
        {
            float rate = GameRules.GetUnitsPerSecond(line.From.Level);
            if (connections.Find(line.To, line.From) != null && line.To.Team != line.Team)
                rate -= GameRules.GetUnitsPerSecond(line.To.Level);
            return Mathf.Max(0f, rate);
        }

        private float TimeUntilFall(Tower tower)
        {
            float net = IncomingRate(tower, false) - IncomingRate(tower, true);
            return net <= 0.01f ? float.PositiveInfinity : (tower.Level + 1) / net;
        }

        private bool Connect(Tower from, Tower to)
        {
            ConnectResult result = connections.TryConnect(from, to);
            return result == ConnectResult.Created || result == ConnectResult.Reversed;
        }
    }
}
