using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Stub de T1.1 (SPEC-0029 plano 4.1): servidor de mapa para cliente, 0x00CB, 3 bytes. T1.2 implementa.</summary>
    public readonly struct NPC_SELL_RESULT
    {
        public readonly byte Result;

        public NPC_SELL_RESULT(ReadOnlySpan<byte> payload) => throw new NotImplementedException("pending T1.2");
    }
}
