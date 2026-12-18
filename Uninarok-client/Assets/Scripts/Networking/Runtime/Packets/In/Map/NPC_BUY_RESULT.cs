using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00CA (<c>ZC_PC_PURCHASE_RESULT</c>), 3 bytes. Resultado da compra na loja de NPC (SPEC-0029 plano 4.1).</summary>
    [InPacket(PacketIds.NPC_BUY_RESULT, Size)]
    public readonly struct NPC_BUY_RESULT
    {
        public const int Size = 3;

        public readonly byte Result;

        public NPC_BUY_RESULT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
