using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x08D6, 6 bytes. Esvazia o texto da caixa (SPEC-0028 plan 4.1).</summary>
    [InPacket(PacketIds.NPC_DIALOG_CLEAR, Size)]
    public readonly struct NPC_DIALOG_CLEAR
    {
        public const int Size = 6;

        public readonly uint NpcId;

        public NPC_DIALOG_CLEAR(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            NpcId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
