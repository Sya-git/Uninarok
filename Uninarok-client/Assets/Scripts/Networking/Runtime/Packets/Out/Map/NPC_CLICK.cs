using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0090 (CZ_CONTACTNPC), 7 bytes. Inicia a conversa com um NPC (SPEC-0028 FR-1).</summary>
    [OutPacket(PacketIds.NPC_CLICK, Size)]
    public readonly struct NPC_CLICK : IOutgoingPacket
    {
        public const int Size = 7;

        /// <summary>Tipo de clique que significa conversar.</summary>
        public const byte Talk = 1;

        public readonly uint NpcId;
        public readonly byte Type;

        public NPC_CLICK(uint npcId)
        {
            NpcId = npcId;
            Type = Talk;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_CLICK);
            w.WriteUInt32(NpcId);
            w.WriteByte(Type);
        }
    }
}
