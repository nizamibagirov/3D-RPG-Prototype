using System;
using UnityEngine;

namespace _3DRPGPrototype
{
    public static class GameEvents
    {
        public static event Action<Phase> OnPhaseChanged;
        public static event Action<int> OnDayChanged;
        public static event Action OnBuildingsChanged;      // a building broke or was repaired

        public static void RaisePhaseChanged(Phase phase)
        {
            OnPhaseChanged?.Invoke(phase);
        }

        public static void RaiseDayChanged(int day)
        {
            OnDayChanged?.Invoke(day);
        }

        public static void RaiseBuildingsChanged()
        {
            OnBuildingsChanged?.Invoke();
        }
    }
}
