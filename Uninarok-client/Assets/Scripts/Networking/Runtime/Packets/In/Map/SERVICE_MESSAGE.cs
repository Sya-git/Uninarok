using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x0ADB, variável. Mensagem de serviço colorida, sem unidade (SPEC-0022 FR-13).
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.SERVICE_MESSAGE, Size)]
    public readonly struct SERVICE_MESSAGE
    {
        public const int Size = -1;

        /// <summary>Cor 0xRRGGBB, já convertida de BGR.</summary>
        public readonly uint Color;
        public readonly string Text;

        public SERVICE_MESSAGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Color = WireColor.FromBgr(r.ReadUInt32());
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
