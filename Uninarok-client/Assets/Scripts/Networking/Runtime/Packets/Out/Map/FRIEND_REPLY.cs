using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0208 (CZ_ACK_REQ_ADD_FRIENDS), 14 bytes.
    /// Responde a um pedido de amizade (SPEC-0031 FR-10).
    /// </summary>
    [OutPacket(PacketIds.FRIEND_REPLY, Size)]
    public readonly struct FRIEND_REPLY : IOutgoingPacket
    {
        public const int Size = 14;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>GID (id do personagem).</summary>
        public readonly uint CharId;
        /// <summary>1 aceita, 0 recusa.</summary>
        public readonly uint Result;

        public FRIEND_REPLY(uint accountId, uint charId, uint result)
        {
            AccountId = accountId;
            CharId = charId;
            Result = result;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.FRIEND_REPLY);
            w.WriteUInt32(AccountId);
            w.WriteUInt32(CharId);
            w.WriteUInt32(Result);
        }
    }
}
