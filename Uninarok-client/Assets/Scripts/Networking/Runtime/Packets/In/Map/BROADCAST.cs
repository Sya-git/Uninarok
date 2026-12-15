using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x009A, variável. Anúncio sem fonte (SPEC-0022 FR-13, FR-14). O Hercules marca a cor
    /// com um prefixo de 4 bytes no texto (clif_broadcast), que é retirado aqui. Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.BROADCAST, Size)]
    public readonly struct BROADCAST
    {
        public const int Size = -1;

        /// <summary>Cor 0xRRGGBB sem prefixo: amarelo.</summary>
        private const uint DefaultColor = 0xFFFF00;
        private const int PrefixLength = 4;

        /// <summary>Cor 0xRRGGBB escolhida pelo prefixo.</summary>
        public readonly uint Color;
        public readonly string Text;

        public BROADCAST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            string text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();

            Color = DefaultColor;
            if (text.StartsWith("blue", StringComparison.Ordinal)) Color = 0x00FFFF;       // @kamib e avisos do servidor
            else if (text.StartsWith("ssss", StringComparison.Ordinal)) Color = 0xFFC800;  // anúncio de Guerra do Emperium
            else if (text.StartsWith("micc", StringComparison.Ordinal)) Color = 0xFFFFFF;  // megafone (padrão do loudhailer)
            Text = Color == DefaultColor ? text : text.Substring(PrefixLength);
        }
    }
}
