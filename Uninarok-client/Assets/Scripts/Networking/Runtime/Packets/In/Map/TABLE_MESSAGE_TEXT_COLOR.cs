using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x0A6F (ZC_FORMATSTRING_MSG com cor), variável. Mensagem da tabela com um texto para o
    /// <c>%s</c>, colorida (SPEC-0022 FR-13). Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.TABLE_MESSAGE_TEXT_COLOR, Size)]
    public readonly struct TABLE_MESSAGE_TEXT_COLOR
    {
        public const int Size = -1;

        /// <summary>Índice da linha na tabela de mensagens, base 0.</summary>
        public readonly ushort MessageId;
        /// <summary>Cor 0xRRGGBB, já convertida de BGR.</summary>
        public readonly uint Color;
        public readonly string Text;

        public TABLE_MESSAGE_TEXT_COLOR(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            MessageId = r.ReadUInt16();
            Color = WireColor.FromBgr(r.ReadUInt32());
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
