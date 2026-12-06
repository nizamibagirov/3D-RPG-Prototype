using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Averages of many simulated battles (for the preview in the windows).</summary>
    public struct Forecast
    {
        public float winChance;             // 0..1: the attackers beat all defenders and at least one attacker survives
        public float avgAttackerLosses;
        public float avgDefenderLosses;
    }

    public static class BattleForecast
    {
        /// <summary>True when the attackers are so much stronger that the defenders give up without a fight.</summary>
        public static bool IsOverwhelming(int attackers, float attackerPower, int defenders, float defenderPower, float fearRatio)
        {
            if (defenders <= 0) return true;
            return attackers * attackerPower >= fearRatio * defenders * defenderPower;
        }

        public static Forecast Estimate(int attackers, int defenders, float attackerPower, float defenderPower,
                                        float killRate, float randomness, int samples = 200)
        {
            float wins = 0f, attackerLosses = 0f, defenderLosses = 0f;

            for (int i = 0; i < samples; i++)
            {
                BattleResult r = CombatResolver.Fight(attackers, defenders, attackerPower, defenderPower, killRate, randomness);

                if (r.defendersLeft <= 0 && r.attackersLeft > 0) wins++;
                attackerLosses += r.AttackerLosses;
                defenderLosses += r.DefenderLosses;
            }

            return new Forecast
            {
                winChance = wins / samples,
                avgAttackerLosses = attackerLosses / samples,
                avgDefenderLosses = defenderLosses / samples
            };
        }       
    }

    /// <summary>Remembers the last forecast, so the 200 simulations run only when a number changes.</summary>
    public class ForecastCache
    {
        int attackers = -1;
        int defenders = -1;
        Forecast value;

        public Forecast Get(int attackerCount, int defenderCount, float attackerPower, float defenderPower,
                            float killRate, float randomness)
        {
            if (attackerCount != attackers || defenderCount != defenders)
            {
                value = BattleForecast.Estimate(attackerCount, defenderCount, attackerPower, defenderPower, killRate, randomness);
                attackers = attackerCount;
                defenders = defenderCount;
            }
            return value;
        }
    }
}
