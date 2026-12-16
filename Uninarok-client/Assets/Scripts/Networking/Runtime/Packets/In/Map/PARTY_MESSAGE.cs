using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0109 (ZC_NOTIFY_CHAT_PARTY), variável.
    /// Fala no canal de grupo (SPEC-0031 FR-12). Aloca o texto.
    /// </summary>
    [InPacket(PacketIds.PARTY_MESSAGE, Size)]
    public readonly struct PARTY_MESSAGE
    {
        public const int Size = -1;

        /// <summary>AID de quem falou.</summary>
        public readonly uint AccountId;
        /// <summary>"nome : texto", como no fio.</summary>
        public readonly string Text;

        public PARTY_MESSAGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
