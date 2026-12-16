using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x0141, 14 bytes. Base e bônus de um atributo (SPEC-0027 FR-8).</summary>
    [InPacket(PacketIds.STATUS_VALUE, Size)]
    public readonly struct STATUS_VALUE
    {
        public const int Size = 14;

        public readonly uint StatusId;
        public readonly int Base;
        public readonly int Bonus;

        public STATUS_VALUE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            StatusId = r.ReadUInt32();
            Base = r.ReadInt32();
            Bonus = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
