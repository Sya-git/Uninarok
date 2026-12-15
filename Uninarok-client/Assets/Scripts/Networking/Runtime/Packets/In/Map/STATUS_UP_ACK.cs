using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x00BC, 6 bytes. Resposta ao pedido de subir um atributo (SPEC-0027 FR-8).</summary>
    [InPacket(PacketIds.STATUS_UP_ACK, Size)]
    public readonly struct STATUS_UP_ACK
    {
        public const int Size = 6;

        public readonly ushort StatusId;
        public readonly bool Ok;
        public readonly byte Value;

        public STATUS_UP_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            StatusId = r.ReadUInt16();
            Ok = r.ReadByte() != 0;
            Value = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
