using System;
using Unity.Collections;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Map server to client, 0x0ADF (ZC_ACK_REQNAMEALL_NPC), 58 bytes. Name of an NPC, monster, pet or companion
    /// (SPEC-0021 FR-8). GroupId e Title do fio são ignorados. Stub de SPEC-0021 T4.1; a implementação é de T4.4.
    /// </summary>
    public readonly struct UNIT_NAME_ACK_NPC
    {
        public const int Size = 58;

        public readonly uint UnitId;
        public readonly FixedString32Bytes Name;

        public UNIT_NAME_ACK_NPC(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}
