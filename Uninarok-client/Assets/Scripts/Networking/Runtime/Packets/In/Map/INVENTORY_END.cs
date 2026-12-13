using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x0B0B, 4 bytes. Fim das listas abertas por 0x0B08 (SPEC-0026 plan 4.1).</summary>
    [InPacket(PacketIds.INVENTORY_END, Size)]
    public readonly struct INVENTORY_END
    {
        public const int Size = 4;

        /// <summary>Como <see cref="INVENTORY_LIST_NORMAL.ListType"/>.</summary>
        public readonly byte InvType;
        public readonly byte Flag;

        public INVENTORY_END(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            InvType = r.ReadByte();
            Flag = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
