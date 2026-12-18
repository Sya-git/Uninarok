using System;

namespace Uninarok.World
{
    /// <summary>O que trava o personagem próprio (SPEC-0028 FR-8; ONDA-1 §1). Travado enquanto houver algum ligado.</summary>
    [Flags]
    public enum ActionLock : byte
    {
        None = 0,
        NpcDialog = 1,
        ChatRoom = 2,
        Shop = 4,
    }
}
