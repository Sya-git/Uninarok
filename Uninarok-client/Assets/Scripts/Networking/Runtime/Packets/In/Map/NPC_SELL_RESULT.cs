using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00CB (<c>ZC_PC_SELL_RESULT</c>), 3 bytes. Resultado da venda na loja de NPC (SPEC-0029 plano 4.1).</summary>
    [InPacket(PacketIds.NPC_SELL_RESULT, Size)]
    public readonly struct NPC_SELL_RESULT
    {
        public const int Size = 3;

        public readonly byte Result;

        public NPC_SELL_RESULT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
