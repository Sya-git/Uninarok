using System;
using Unity.Collections;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Map server to client, 0x0A30 (ZC_ACK_REQNAMEALL), 106 bytes. Name, party, guild and title of a unit
    /// (SPEC-0021 FR-7, FR-8). Stub de SPEC-0021 T4.1; a implementação é de T4.3.
    /// </summary>
    public readonly struct UNIT_NAME_ACK
    {
        public const int Size = 106;

        public readonly uint UnitId;
        public readonly FixedString32Bytes Name;
        public readonly FixedString32Bytes Party;
        public readonly FixedString32Bytes Guild;
        public readonly FixedString32Bytes Position;
        public readonly int TitleId;

        public UNIT_NAME_ACK(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}
