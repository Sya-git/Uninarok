using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x02C2 (ZC_FORMATSTRING_MSG), variável. Mensagem da tabela com um texto para o <c>%s</c>
    /// (SPEC-0022 FR-13). Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.TABLE_MESSAGE_TEXT, Size)]
    public readonly struct TABLE_MESSAGE_TEXT
    {
        public const int Size = -1;

        /// <summary>Índice da linha na tabela de mensagens, base 0.</summary>
        public readonly ushort MessageId;
        public readonly string Text;

        public TABLE_MESSAGE_TEXT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            MessageId = r.ReadUInt16();
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
