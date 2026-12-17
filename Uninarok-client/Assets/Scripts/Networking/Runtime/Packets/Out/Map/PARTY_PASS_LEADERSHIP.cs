using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x07DA (CZ_CHANGE_GROUP_MASTER), 6 bytes.
    /// Passa a liderança a outro membro (SPEC-0031 FR-6).
    /// </summary>
    [OutPacket(PacketIds.PARTY_PASS_LEADERSHIP, Size)]
    public readonly struct PARTY_PASS_LEADERSHIP : IOutgoingPacket
    {
        public const int Size = 6;

        /// <summary>AID do membro.</summary>
        public readonly uint AccountId;

        public PARTY_PASS_LEADERSHIP(uint accountId)
        {
            AccountId = accountId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_PASS_LEADERSHIP);
            w.WriteUInt32(AccountId);
        }
    }
}
