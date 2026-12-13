using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para servidor de mapa, 0x01D5 (CZ_INPUT_EDITDLGSTR), variável. Resposta em texto ao NPC, em Windows-1252, com
    /// até 70 bytes mais o NUL (SPEC-0028 FR-6). Pacote frio: guarda o texto.
    /// </summary>
    [OutPacket(PacketIds.NPC_TEXT_ANSWER, Size)]
    public readonly struct NPC_TEXT_ANSWER : IOutgoingPacket
    {
        public const int Size = -1;

        // ID, tamanho e NpcID.
        const int HeaderSize = 8;
        // CHATBOX_SIZE do Hercules: 70 bytes de texto e o NUL.
        const int TextFieldSize = 71;

        public readonly uint NpcId;
        public readonly string Text;

        public NPC_TEXT_ANSWER(uint npcId, string text)
        {
            NpcId = npcId;
            Text = text;
        }

        public int WireSize => HeaderSize + TextBytes();

        public void Serialize(Span<byte> destination)
        {
            int textBytes = TextBytes();
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_TEXT_ANSWER);
            w.WriteUInt16((ushort)(HeaderSize + textBytes));
            w.WriteUInt32(NpcId);
            WireText.WriteString(ref w, textBytes, Text);
        }

        // Bytes do campo de texto no fio, com o NUL: mede o que o WireText escreve, sem repetir a regra de codificação.
        int TextBytes()
        {
            Span<byte> field = stackalloc byte[TextFieldSize];
            var w = new PacketWriter(field);
            WireText.WriteString(ref w, TextFieldSize, Text);
            return field.IndexOf((byte)0) + 1;
        }
    }
}
