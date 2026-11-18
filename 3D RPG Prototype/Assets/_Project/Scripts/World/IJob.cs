using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary> any action that the character can perform </summary>
    public interface IJob
    {
        string Name { get; }
        float Progress { get; }     // 0..1
        bool IsDone { get; }

        void Begin(CharacterAgent agent);
        void Tick(float deltaTime);
        void Cancel();
    }
}
