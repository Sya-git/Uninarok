using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Client to map server, 0x00B2 (CZ_RESTART), 3 bytes. After death: back to the save point (0), ou voltar à seleção de
    /// personagem (1), que o servidor autoriza com RESTART_ACK (0x00B3) (SPEC-0024 FR-3).
    /// </summary>
    [OutPacket(PacketIds.RESTART, Size)]
    public readonly struct RESTART : IOutgoingPacket
    {
        public const int Size = 3;

        public const byte SavePoint = 0;

        public const byte CharacterSelect = 1;

        public readonly byte Type;

        public RESTART(byte type) => Type = type;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.RESTART);
            w.WriteByte(Type);
        }
    }
}
