using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x00BE, 5 bytes. Custo do próximo ponto de um atributo (SPEC-0027 FR-8).</summary>
    [InPacket(PacketIds.STATUS_COST, Size)]
    public readonly struct STATUS_COST
    {
        public const int Size = 5;

        public readonly ushort StatusId;
        public readonly byte Cost;

        public STATUS_COST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            StatusId = r.ReadUInt16();
            Cost = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
