using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x008D, variável. Fala pública de uma unidade ao alcance (SPEC-0022 FR-8, FR-9).
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.UNIT_MESSAGE, Size)]
    public readonly struct UNIT_MESSAGE
    {
        public const int Size = -1;

        public readonly uint UnitId;
        public readonly string Text;

        public UNIT_MESSAGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
