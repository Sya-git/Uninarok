using System;
using Unity.Collections;

namespace Uninarok.Networking.Packets.In.Login
{
    /// <summary>Servidor de login para cliente, 0x083E, 26 bytes. Recusa de login no rAthena (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.9.</summary>
    public readonly struct REFUSE_LOGIN_R2
    {
        public readonly int ErrorCode;
        public readonly FixedString64Bytes BlockDate;

        public REFUSE_LOGIN_R2(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
