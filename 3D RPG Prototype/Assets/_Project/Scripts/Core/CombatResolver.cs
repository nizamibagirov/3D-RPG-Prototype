using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The outcome of one battle between an attacking and a defending group.</summary>
    public struct BattleResult
    {
        public int attackersStart;
        public int defendersStart;
        public int attackersLeft;
        public int defendersLeft;
        public int rounds;

        /// <summary>The defenders hold when no attacker is left (a mutual wipe-out also counts for the defenders).</summary>
        public bool DefendersWon => attackersLeft <= 0;

        public int AttackerLosses => attackersStart - attackersLeft;
        public int DefenderLosses => defendersStart - defendersLeft;

        /// <summary>0..1: the part of the attacking group that survived (used to scale the damage of a lost raid).</summary>
        public float AttackerSurvivorShare => attackersStart > 0 ? (float)attackersLeft / attackersStart : 0f;

    }


    /// <summary>
    /// Pure battle math, no scene objects. Used by the night raids now and by forceful
    /// suppression of a revolt later. Each round both sides lose units in proportion to the
    /// size of the opposing side, so the bigger group wins and keeps most of its units.
    /// </summary>
    public static class CombatResolver
    {
        const int MaxRounds = 300;

        public static BattleResult Fight(int attackers, int defenders,
                                         float attackerPower, float defenderPower,
                                         float killRate, float randomness)
        {
            float a = Mathf.Max(0, attackers);
            float d = Mathf.Max(0, defenders);
            int rounds = 0;

            while (a >= 1f && d >= 1f && rounds < MaxRounds)
            {
                // both sides strike at the same time, each with a bit of luck
                float attackerLuck = 1f + Random.Range(-randomness, randomness);
                float defenderLuck = 1f + Random.Range(-randomness, randomness);

                float defenderLoss = a * attackerPower * killRate * attackerLuck;
                float attackerLoss = d * defenderPower * killRate * defenderLuck;

                a = Mathf.Max(0f, a - attackerLoss);
                d = Mathf.Max(0f, d - defenderLoss);
                rounds++;
            }

            return new BattleResult
            {
                attackersStart = Mathf.Max(0, attackers),
                defendersStart = Mathf.Max(0, defenders),
                attackersLeft = a >= 1f ? Mathf.RoundToInt(a) : 0,
                defendersLeft = d >= 1f ? Mathf.RoundToInt(d) : 0,
                rounds = rounds
            };
        }
    }
}
