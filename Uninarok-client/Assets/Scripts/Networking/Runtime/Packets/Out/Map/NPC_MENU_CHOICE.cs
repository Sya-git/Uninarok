using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00B8 (CZ_CHOOSE_MENU), 7 bytes. Resposta ao menu do NPC (SPEC-0028 FR-5).</summary>
    [OutPacket(PacketIds.NPC_MENU_CHOICE, Size)]
    public readonly struct NPC_MENU_CHOICE : IOutgoingPacket
    {
        public const int Size = 7;

        /// <summary>Escolha que cancela o menu.</summary>
        public const byte Cancel = 255;

        public readonly uint NpcId;
        /// <summary>Opção escolhida, de 1 a 254, ou <see cref="Cancel"/>.</summary>
        public readonly byte Choice;

        public NPC_MENU_CHOICE(uint npcId, byte choice)
        {
            NpcId = npcId;
            Choice = choice;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_MENU_CHOICE);
            w.WriteUInt32(NpcId);
            w.WriteByte(Choice);
        }
    }
}
