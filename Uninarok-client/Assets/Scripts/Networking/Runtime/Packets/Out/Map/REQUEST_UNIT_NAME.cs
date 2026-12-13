using System;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Client to map server, 0x0368 (CZ_REQNAME2), 6 bytes. Asks the name of a visible unit (SPEC-0021 FR-8).
    /// Stub de SPEC-0021 T4.1; a implementação é de T4.2.
    /// </summary>
    public readonly struct REQUEST_UNIT_NAME : IOutgoingPacket
    {
        public const int Size = 6;

        /// <summary>Object ID of the unit.</summary>
        public readonly uint UnitId;

        public REQUEST_UNIT_NAME(uint unitId) => UnitId = unitId;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination) => throw new NotImplementedException();
    }
}
