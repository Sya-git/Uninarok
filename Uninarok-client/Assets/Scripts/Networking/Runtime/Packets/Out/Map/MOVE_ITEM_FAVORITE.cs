using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0907 (CZ_INVENTORY_TAB), 5 bytes. Favorita ou desfavorita um item (SPEC-0026 FR-13, plan H5).</summary>
    [OutPacket(PacketIds.MOVE_ITEM_FAVORITE, Size)]
    public readonly struct MOVE_ITEM_FAVORITE : IOutgoingPacket
    {
        public const int Size = 5;

        /// <summary>Tipo que favorita o item.</summary>
        public const byte Favorite = 0;
        /// <summary>Tipo que devolve o item à aba do seu tipo.</summary>
        public const byte Normal = 1;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        /// <summary><see cref="Favorite"/> ou <see cref="Normal"/>.</summary>
        public readonly byte Type;

        public MOVE_ITEM_FAVORITE(ushort index, byte type)
        {
            Index = index;
            Type = type;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.MOVE_ITEM_FAVORITE);
            w.WriteUInt16(Index);
            w.WriteByte(Type);
        }
    }
}
