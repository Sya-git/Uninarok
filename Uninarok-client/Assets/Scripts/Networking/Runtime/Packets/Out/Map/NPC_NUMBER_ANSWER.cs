using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0143 (CZ_INPUT_EDITDLG), 10 bytes. Resposta numérica ao NPC (SPEC-0028 FR-6).</summary>
    [OutPacket(PacketIds.NPC_NUMBER_ANSWER, Size)]
    public readonly struct NPC_NUMBER_ANSWER : IOutgoingPacket
    {
        public const int Size = 10;

        public readonly uint NpcId;
        public readonly int Value;

        public NPC_NUMBER_ANSWER(uint npcId, int value)
        {
            NpcId = npcId;
            Value = value;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_NUMBER_ANSWER);
            w.WriteUInt32(NpcId);
            w.WriteInt32(Value);
        }
    }
}
