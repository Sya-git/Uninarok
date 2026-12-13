using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0ADE (ZC_OVERWEIGHT_PERCENT), 6 bytes. Porcentagem do peso máximo a partir da
    /// qual o servidor considera o personagem "pesado" (SPEC-0026 FR-17).
    /// </summary>
    [InPacket(PacketIds.OVERWEIGHT_PERCENT_INFO, Size)]
    public readonly struct OVERWEIGHT_PERCENT_INFO
    {
        public const int Size = 6;

        public readonly uint Percent;

        public OVERWEIGHT_PERCENT_INFO(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Percent = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
