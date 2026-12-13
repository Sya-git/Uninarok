using System;
using Unity.Collections;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Login
{
    /// <summary>Servidor de login para cliente, 0x083E, 26 bytes. Recusa de login no rAthena (SPEC-0023 plan 4.2). Mesmo layout do 0x0B02.</summary>
    [InPacket(PacketIds.REFUSE_LOGIN_R2, Size)]
    public readonly struct REFUSE_LOGIN_R2
    {
        public const int Size = 26;
        private const int BlockDateWireBytes = 20;

        public readonly int ErrorCode;

        /// <summary>Data de bloqueio ou mensagem relacionada, em texto; pode vir vazia.</summary>
        public readonly FixedString64Bytes BlockDate;

        public REFUSE_LOGIN_R2(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            ErrorCode = r.ReadInt32();
            var date = new FixedString64Bytes();
            WireText.Read(ref r, BlockDateWireBytes, ref date);
            BlockDate = date;
            r.EnsureConsumed();
        }
    }
}
