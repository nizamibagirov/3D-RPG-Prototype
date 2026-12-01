using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary> any action that the character can perform </summary>
    public interface IJob
    {
        string Name { get; }
        JobKind Kind { get; }       // what kind of work this is (specialties give bonuses per kind)
        float Progress { get; }     // 0..1
        bool IsDone { get; }

        void Begin(CharacterAgent agent);
        void Tick(float deltaTime);
        void Cancel();
    }
}
