using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00BB (pStatusUp), 5 bytes. Pede para subir um atributo (SPEC-0027 FR-8).</summary>
    [OutPacket(PacketIds.STATUS_UP, Size)]
    public readonly struct STATUS_UP : IOutgoingPacket
    {
        public const int Size = 5;

        /// <summary>Id do atributo (SP_STR 13 a SP_LUK 18).</summary>
        public readonly ushort StatusId;
        /// <summary>Quantidade de pontos a gastar.</summary>
        public readonly byte Amount;

        public STATUS_UP(ushort statusId, byte amount)
        {
            StatusId = statusId;
            Amount = amount;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.STATUS_UP);
            w.WriteUInt16(StatusId);
            w.WriteByte(Amount);
        }
    }
}
