using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0177 (ZC_ITEMIDENTIFY_LIST), variável. Itens que podem ser identificados
    /// (SPEC-0026 FR-16, plan H7). Pacote frio: aloca o array.
    /// </summary>
    [InPacket(PacketIds.IDENTIFY_LIST, Size)]
    public readonly struct IDENTIFY_LIST
    {
        public const int Size = -1;

        /// <summary>Os slots mais 2, na ordem do fio.</summary>
        public readonly ushort[] Indices;

        public IDENTIFY_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            if (r.Remaining % 2 != 0)
                throw new PacketFormatException($"IDENTIFY_LIST index list of {r.Remaining} byte(s) is not a multiple of 2");
            Indices = new ushort[r.Remaining / 2];
            for (int i = 0; i < Indices.Length; i++) Indices[i] = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
