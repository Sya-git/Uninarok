using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x02F2, 2 bytes. Cancela a barra de progresso (SPEC-0028 plan 4.1).</summary>
    [InPacket(PacketIds.PROGRESS_CANCEL, Size)]
    public readonly struct PROGRESS_CANCEL
    {
        public const int Size = 2;

        public PROGRESS_CANCEL(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            r.EnsureConsumed();
        }
    }
}
