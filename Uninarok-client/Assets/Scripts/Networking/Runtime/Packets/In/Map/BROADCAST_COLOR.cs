using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x01C3, variável. Anúncio com cor (SPEC-0022 FR-14). A cor vem como o comando a
    /// escreveu, sem inversão para BGR (plano H6). Fonte, tamanho, alinhamento e posição Y são ignorados.
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.BROADCAST_COLOR, Size)]
    public readonly struct BROADCAST_COLOR
    {
        public const int Size = -1;

        /// <summary>Tipo de fonte, tamanho, alinhamento e posição Y, quatro campos de 2 bytes.</summary>
        private const int FontBytes = 8;

        /// <summary>Cor 0xRRGGBB.</summary>
        public readonly uint Color;
        public readonly string Text;

        public BROADCAST_COLOR(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Color = r.ReadUInt32() & 0xFFFFFF;
            r.ReadSpan(FontBytes);
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
