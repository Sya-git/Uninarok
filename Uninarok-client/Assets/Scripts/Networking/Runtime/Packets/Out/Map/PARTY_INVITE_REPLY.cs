using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x02C7 (CZ_PARTY_JOIN_REQ_ACK), 7 bytes.
    /// Responde a um convite de grupo (SPEC-0031 FR-3).
    /// </summary>
    [OutPacket(PacketIds.PARTY_INVITE_REPLY, Size)]
    public readonly struct PARTY_INVITE_REPLY : IOutgoingPacket
    {
        public const int Size = 7;

        /// <summary>Id do grupo recebido no convite.</summary>
        public readonly uint PartyId;
        /// <summary>1 aceita, 0 recusa.</summary>
        public readonly byte Accept;

        public PARTY_INVITE_REPLY(uint partyId, byte accept)
        {
            PartyId = partyId;
            Accept = accept;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_INVITE_REPLY);
            w.WriteUInt32(PartyId);
            w.WriteByte(Accept);
        }
    }
}
