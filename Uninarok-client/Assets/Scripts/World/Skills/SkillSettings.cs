using UnityEngine;

namespace Uninarok.World
{
    /// <summary>stub de T2.1, substituído em T2.2 (asset e demais campos de PLAN-0015 4.9). Só o que os testes de uso próprio leem.</summary>
    public sealed class SkillSettings : ScriptableObject
    {
        [Min(50)] public int ApproachRepeatMs = 200;
        [Min(50)] public int ReplyWatchMs = 600;
        [Min(0)] public int ReplyRetries = 2;
    }
}
