using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x00FA (ZC_ACK_MAKE_GROUP), 3 bytes.
    /// Resposta ao pedido de criação de grupo (SPEC-0031 FR-2). Não aloca.
    /// </summary>
    [InPacket(PacketIds.PARTY_CREATE_ACK, Size)]
    public readonly struct PARTY_CREATE_ACK
    {
        public const int Size = 3;

        /// <summary>0 criado, 1 nome em uso, 2 já está em um grupo.</summary>
        public readonly byte Result;

        public PARTY_CREATE_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
