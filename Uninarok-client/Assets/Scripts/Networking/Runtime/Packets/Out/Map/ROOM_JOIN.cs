using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x00D9 (CZ_REQ_ENTER_ROOM), 14 bytes.
    /// Pede para entrar numa sala (SPEC-0022 FR-25).
    /// </summary>
    [OutPacket(PacketIds.ROOM_JOIN, Size)]
    public readonly struct ROOM_JOIN : IOutgoingPacket
    {
        public const int Size = 14;
        const int PasswordBytes = 8;

        public readonly uint ChatId;
        public readonly string Password;

        /// <param name="password">Vazia em sala pública; com 8 caracteres ocupa o campo sem NUL.</param>
        public ROOM_JOIN(uint chatId, string password)
        {
            ChatId = chatId;
            Password = password;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.ROOM_JOIN);
            w.WriteUInt32(ChatId);
            WireText.WriteFixed(ref w, PasswordBytes, Password);
        }
    }
}
