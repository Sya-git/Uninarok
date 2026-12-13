using System;
using Unity.Collections;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Map server to client, 0x0A30 (ZC_ACK_REQNAMEALL), 106 bytes. Name, party, guild and title of a unit
    /// (SPEC-0021 FR-7, FR-8).
    /// </summary>
    [InPacket(PacketIds.UNIT_NAME_ACK, Size)]
    public readonly struct UNIT_NAME_ACK
    {
        public const int Size = 106;
        private const int NameBytes = 24;

        /// <summary>Sempre positivo: o servidor manda o ID negado no próprio personagem disfarçado.</summary>
        public readonly uint UnitId;
        // 24 bytes Windows-1252 cabem em 23 * 3 bytes UTF-8: FixedString128Bytes nunca corta.
        public readonly FixedString128Bytes Name;
        public readonly FixedString128Bytes Party;
        public readonly FixedString128Bytes Guild;
        public readonly FixedString128Bytes Position;
        public readonly int TitleId;

        public UNIT_NAME_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            int id = r.ReadInt32();
            UnitId = (uint)(id < 0 ? -id : id);
            Name = default;
            WireText.Read(ref r, NameBytes, ref Name);
            Party = default;
            WireText.Read(ref r, NameBytes, ref Party);
            Guild = default;
            WireText.Read(ref r, NameBytes, ref Guild);
            Position = default;
            WireText.Read(ref r, NameBytes, ref Position);
            TitleId = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
