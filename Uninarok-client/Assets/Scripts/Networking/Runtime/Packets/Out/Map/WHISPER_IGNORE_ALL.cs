using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x00D0 (CZ_SETTING_WHISPER_STATE), 3 bytes. Bloqueia ou libera os sussurros de todos (SPEC-0022 FR-12).</summary>
    [OutPacket(PacketIds.WHISPER_IGNORE_ALL, Size)]
    public readonly struct WHISPER_IGNORE_ALL : IOutgoingPacket
    {
        public const int Size = 3;

        /// <summary>0 bloquear todos (/exall), 1 liberar todos (/inall).</summary>
        public readonly byte Type;

        public WHISPER_IGNORE_ALL(byte type) => Type = type;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.WHISPER_IGNORE_ALL);
            w.WriteByte(Type);
        }
    }
}
