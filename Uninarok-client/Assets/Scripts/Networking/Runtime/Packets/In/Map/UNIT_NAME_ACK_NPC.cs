using System;
using Unity.Collections;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Map server to client, 0x0ADF (ZC_ACK_REQNAMEALL_NPC), 58 bytes. Name of an NPC, monster, pet or companion
    /// (SPEC-0021 FR-8). GroupId e Title do fio são ignorados.
    /// </summary>
    [InPacket(PacketIds.UNIT_NAME_ACK_NPC, Size)]
    public readonly struct UNIT_NAME_ACK_NPC
    {
        public const int Size = 58;
        private const int NameBytes = 24;

        /// <summary>Sempre positivo: um ID negativo no fio é invertido.</summary>
        public readonly uint UnitId;
        // 24 bytes Windows-1252 cabem em 23 * 3 bytes UTF-8: FixedString128Bytes nunca corta.
        public readonly FixedString128Bytes Name;

        public UNIT_NAME_ACK_NPC(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            int id = r.ReadInt32();
            UnitId = (uint)(id < 0 ? -id : id);
            r.ReadInt32(); // GroupId
            Name = default;
            WireText.Read(ref r, NameBytes, ref Name);
            r.Skip(NameBytes); // Title
            r.EnsureConsumed();
        }
    }
}
