using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x00CF (CZ_SETTING_WHISPER_PC), 27 bytes. Bloqueia ou libera os sussurros de um nome (SPEC-0022 FR-12).</summary>
    [OutPacket(PacketIds.WHISPER_IGNORE, Size)]
    public readonly struct WHISPER_IGNORE : IOutgoingPacket
    {
        public const int Size = 27;
        const int NameBytes = 24;

        public readonly string Name;
        /// <summary>0 bloquear (/ex), 1 liberar (/in).</summary>
        public readonly byte Type;

        public WHISPER_IGNORE(string name, byte type)
        {
            Name = name;
            Type = type;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.WHISPER_IGNORE);
            WireText.WriteString(ref w, NameBytes, Name);
            w.WriteByte(Type);
        }
    }
}
