using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x00DE (CZ_CHANGE_CHATROOM), variável.
    /// O dono muda a sala (SPEC-0022 FR-27).
    /// Pacote frio: guarda os textos.
    /// </summary>
    [OutPacket(PacketIds.ROOM_CHANGE_REQUEST, Size)]
    public readonly struct ROOM_CHANGE_REQUEST : IOutgoingPacket
    {
        public const int Size = -1;
        /// <summary>O título vai sem NUL, cortado em 36 bytes.</summary>
        public const int MaxTitle = 36;
        /// <summary>A senha ocupa o campo inteiro: com 8 caracteres não há NUL.</summary>
        public const int PasswordBytes = 8;

        public readonly ushort Limit;
        /// <summary>0 privada, 1 pública.</summary>
        public readonly byte Type;
        public readonly string Password;
        public readonly string Title;

        public ROOM_CHANGE_REQUEST(ushort limit, byte type, string password, string title)
        {
            Limit = limit;
            Type = type;
            Password = password;
            Title = title;
        }

        public int WireSize => 7 + PasswordBytes + WireText.FixedLength(Title, MaxTitle);

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.ROOM_CHANGE_REQUEST);
            w.WriteUInt16((ushort)WireSize);
            w.WriteUInt16(Limit);
            w.WriteByte(Type);
            WireText.WriteFixed(ref w, PasswordBytes, Password);
            WireText.WriteFixed(ref w, WireText.FixedLength(Title, MaxTitle), Title);
        }
    }
}
