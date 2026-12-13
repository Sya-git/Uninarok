using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x02F0, 10 bytes. Barra de progresso pedida pelo script (SPEC-0028 plan 4.1).</summary>
    [InPacket(PacketIds.PROGRESS_BAR, Size)]
    public readonly struct PROGRESS_BAR
    {
        public const int Size = 10;

        public readonly uint Color;
        public readonly uint Seconds;

        public PROGRESS_BAR(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Color = r.ReadUInt32();
            Seconds = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
