using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0203 (CZ_DELETE_FRIENDS), 10 bytes.
    /// Remove um amigo da lista (SPEC-0031 FR-8).
    /// </summary>
    [OutPacket(PacketIds.FRIEND_REMOVE, Size)]
    public readonly struct FRIEND_REMOVE : IOutgoingPacket
    {
        public const int Size = 10;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>GID (id do personagem).</summary>
        public readonly uint CharId;

        public FRIEND_REMOVE(uint accountId, uint charId)
        {
            AccountId = accountId;
            CharId = charId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.FRIEND_REMOVE);
            w.WriteUInt32(AccountId);
            w.WriteUInt32(CharId);
        }
    }
}
