using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00B7, variável. Menu; as opções vêm separadas por ':' (SPEC-0028 plan 4.1). Pacote frio: aloca o texto.</summary>
    [InPacket(PacketIds.NPC_DIALOG_MENU, Size)]
    public readonly struct NPC_DIALOG_MENU
    {
        public const int Size = -1;

        public readonly uint NpcId;
        public readonly string Options;

        public NPC_DIALOG_MENU(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            NpcId = r.ReadUInt32();
            Options = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}
