using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00B9 (CZ_REQ_NEXT_SCRIPT), 6 bytes. Botão Avançar do diálogo (SPEC-0028 FR-4).</summary>
    [OutPacket(PacketIds.NPC_NEXT_REQUEST, Size)]
    public readonly struct NPC_NEXT_REQUEST : IOutgoingPacket
    {
        public const int Size = 6;

        public readonly uint NpcId;

        public NPC_NEXT_REQUEST(uint npcId) => NpcId = npcId;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_NEXT_REQUEST);
            w.WriteUInt32(NpcId);
        }
    }
}
