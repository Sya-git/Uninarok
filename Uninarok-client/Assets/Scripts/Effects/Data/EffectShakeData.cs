using System;

namespace Uninarok.Effects
{
    // da linha `func <id> quake <atraso> <duração>`, como no arquivo (FR-14)
    [Serializable] public struct EffectShakeData { public float DelayMs, DurationMs; }
}
