using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x07FA (ZC_DELETE_ITEM_FROM_BODY), 8 bytes. Itens saíram do inventário (SPEC-0026
    /// FR-6).
    /// </summary>
    [InPacket(PacketIds.ITEM_DELETE, Size)]
    public readonly struct ITEM_DELETE
    {
        public const int Size = 8;

        /// <summary><c>enum delitem_reason</c>.</summary>
        public readonly ushort Reason;
        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        /// <summary>Quantidade removida.</summary>
        public readonly ushort Amount;

        public ITEM_DELETE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Reason = r.ReadUInt16();
            Index = r.ReadUInt16();
            Amount = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
