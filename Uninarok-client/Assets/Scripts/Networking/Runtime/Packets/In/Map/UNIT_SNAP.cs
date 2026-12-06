using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x08D2 (ZC_FASTMOVE), 10 bytes. Uma unidade desliza de uma vez até uma célula
    /// (Body Relocation; SPEC-0015 FR-4, plan S13). Mesmo layout de <see cref="UNIT_SLIDE"/>.
    /// </summary>
    [InPacket(PacketIds.UNIT_SNAP, Size)]
    public readonly struct UNIT_SNAP
    {
        public const int Size = 10;

        public readonly uint UnitId;
        public readonly ushort X;
        public readonly ushort Y;

        public UNIT_SNAP(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            X = r.ReadUInt16();
            Y = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
