using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Stub de T1.1 (SPEC-0029 plano 4.1): servidor de mapa para cliente, 0x00CA, 3 bytes. T1.2 implementa.</summary>
    public readonly struct NPC_BUY_RESULT
    {
        public readonly byte Result;

        public NPC_BUY_RESULT(ReadOnlySpan<byte> payload) => throw new NotImplementedException("pending T1.2");
    }
}
