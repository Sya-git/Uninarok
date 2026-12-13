using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0179 (ZC_ACK_ITEMIDENTIFY), 5 bytes. Resultado de uma identificação (SPEC-0026
    /// FR-15, FR-16, plan H6 e H8).
    /// </summary>
    [InPacket(PacketIds.IDENTIFY_ACK, Size)]
    public readonly struct IDENTIFY_ACK
    {
        public const int Size = 5;

        /// <summary>O slot mais 2; 0xFFFF na resposta do cancelamento.</summary>
        public readonly ushort Index;
        /// <summary>0: identificado.</summary>
        public readonly byte Result;

        public IDENTIFY_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
