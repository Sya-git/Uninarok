using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0B18 (ZC_EXTEND_BODYITEM_SIZE), 4 bytes. Espaços comprados além dos 100 fixos
    /// do inventário (SPEC-0026 FR-17).
    /// </summary>
    [InPacket(PacketIds.INVENTORY_EXPANSION_INFO, Size)]
    public readonly struct INVENTORY_EXPANSION_INFO
    {
        public const int Size = 4;

        public readonly short Expansion;

        public INVENTORY_EXPANSION_INFO(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Expansion = r.ReadInt16();
            r.EnsureConsumed();
        }
    }
}
