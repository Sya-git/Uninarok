using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00C0 (ZC_EMOTION), 7 bytes. Emote mostrado sobre uma unidade (SPEC-0022 FR-20).</summary>
    [InPacket(PacketIds.EMOTION, Size)]
    public readonly struct EMOTION
    {
        public const int Size = 7;

        public readonly uint UnitId;
        public readonly byte Type;

        public EMOTION(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            Type = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
