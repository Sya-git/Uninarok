using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x0B08, variável. Começo das listas de um inventário, carrinho ou armazém (SPEC-0026
    /// plan 4.1). O nome que vem depois do tipo é pulado.
    /// </summary>
    [InPacket(PacketIds.INVENTORY_START, Size)]
    public readonly struct INVENTORY_START
    {
        public const int Size = -1;

        /// <summary>Como <see cref="INVENTORY_LIST_NORMAL.ListType"/>.</summary>
        public readonly byte InvType;

        public INVENTORY_START(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            InvType = r.ReadByte();
            r.Skip(r.Remaining); // name
            r.EnsureConsumed();
        }
    }
}
