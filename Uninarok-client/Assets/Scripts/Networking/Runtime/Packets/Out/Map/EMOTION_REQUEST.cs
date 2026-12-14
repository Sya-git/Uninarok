using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x00BF (CZ_REQ_EMOTION), 3 bytes. Pede um emote sobre o próprio personagem (SPEC-0022 FR-20).</summary>
    [OutPacket(PacketIds.EMOTION_REQUEST, Size)]
    public readonly struct EMOTION_REQUEST : IOutgoingPacket
    {
        public const int Size = 3;

        public readonly byte Type;

        public EMOTION_REQUEST(byte type) => Type = type;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.EMOTION_REQUEST);
            w.WriteByte(Type);
        }
    }
}
