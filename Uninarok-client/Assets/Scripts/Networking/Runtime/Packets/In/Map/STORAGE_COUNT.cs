using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00F2, 6 bytes. Quantidade de itens do armazém aberto (SPEC-0028 plan 4.1).</summary>
    [InPacket(PacketIds.STORAGE_COUNT, Size)]
    public readonly struct STORAGE_COUNT
    {
        public const int Size = 6;

        public readonly ushort Amount;
        public readonly ushort Max;

        public STORAGE_COUNT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Amount = r.ReadUInt16();
            Max = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
