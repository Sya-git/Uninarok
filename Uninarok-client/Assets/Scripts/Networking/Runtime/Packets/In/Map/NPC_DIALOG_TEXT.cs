using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00B4, variável. Fala do NPC (SPEC-0028 plan 4.1). Pacote frio: aloca o texto.</summary>
    [InPacket(PacketIds.NPC_DIALOG_TEXT, Size)]
    public readonly struct NPC_DIALOG_TEXT
    {
        public const int Size = -1;

        public readonly uint NpcId;
        public readonly string Text;

        public NPC_DIALOG_TEXT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            NpcId = r.ReadUInt32();
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
