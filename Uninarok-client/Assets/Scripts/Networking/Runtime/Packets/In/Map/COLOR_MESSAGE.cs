using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x02C1, variável. Texto colorido, com ou sem unidade (SPEC-0022 FR-9, FR-13).
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.COLOR_MESSAGE, Size)]
    public readonly struct COLOR_MESSAGE
    {
        public const int Size = -1;

        /// <summary>Unidade que fala; 0 para mensagem sem unidade.</summary>
        public readonly uint UnitId;
        /// <summary>Cor 0xRRGGBB, já convertida de BGR.</summary>
        public readonly uint Color;
        public readonly string Text;

        public COLOR_MESSAGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            Color = WireColor.FromBgr(r.ReadUInt32());
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
