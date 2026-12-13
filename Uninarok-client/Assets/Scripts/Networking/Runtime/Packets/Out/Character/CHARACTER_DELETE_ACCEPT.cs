using System;
using Unity.Collections;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x0829, 12 bytes. Exclusão definitiva com nascimento AAMMDD (SPEC-0023 plan 4.2).</summary>
    [OutPacket(PacketIds.CHARACTER_DELETE_ACCEPT, Size)]
    public readonly struct CHARACTER_DELETE_ACCEPT : IOutgoingPacket
    {
        public const int Size = 12;

        // AAMMDD no fio: exatamente 6 bytes, sem terminador NUL (por isso não usa WireText).
        private const int BirthDateBytes = 6;

        public readonly int CharId;
        public readonly FixedString32Bytes BirthDate;

        public CHARACTER_DELETE_ACCEPT(int charId, in FixedString32Bytes birthDate)
        {
            CharId = charId;
            BirthDate = birthDate;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.CHARACTER_DELETE_ACCEPT);
            w.WriteInt32(CharId);
            for (int i = 0; i < BirthDateBytes; i++)
                w.WriteByte(i < BirthDate.Length ? BirthDate[i] : (byte)0);
        }
    }
}
