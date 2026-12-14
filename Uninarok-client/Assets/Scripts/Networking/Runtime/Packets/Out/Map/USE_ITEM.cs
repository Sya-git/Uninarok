using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0439 (CZ_USE_ITEM), 8 bytes. Usa um item do inventário (SPEC-0026 FR-10).</summary>
    [OutPacket(PacketIds.USE_ITEM, Size)]
    public readonly struct USE_ITEM : IOutgoingPacket
    {
        public const int Size = 8;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        /// <summary>ID de conta do próprio jogador, o alvo do uso.</summary>
        public readonly uint AccountId;

        public USE_ITEM(ushort index, uint accountId)
        {
            Index = index;
            AccountId = accountId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.USE_ITEM);
            w.WriteUInt16(Index);
            w.WriteUInt32(AccountId);
        }
    }
}
