using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x00D5 (CZ_CREATE_CHATROOM), variável.
    /// Cria uma sala de chat (SPEC-0022 FR-23).
    /// Pacote frio: guarda os textos.
    /// </summary>
    [OutPacket(PacketIds.ROOM_CREATE, Size)]
    public readonly struct ROOM_CREATE : IOutgoingPacket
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

        public ROOM_CREATE(ushort limit, byte type, string password, string title)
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
            w.WriteUInt16(PacketIds.ROOM_CREATE);
            w.WriteUInt16((ushort)WireSize);
            w.WriteUInt16(Limit);
            w.WriteByte(Type);
            WireText.WriteFixed(ref w, PasswordBytes, Password);
            WireText.WriteFixed(ref w, WireText.FixedLength(Title, MaxTitle), Title);
        }
    }
}
