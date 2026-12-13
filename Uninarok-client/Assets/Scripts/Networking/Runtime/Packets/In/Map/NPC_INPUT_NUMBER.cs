using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x0142, 6 bytes. Pede um número (SPEC-0028 plan 4.1).</summary>
    [InPacket(PacketIds.NPC_INPUT_NUMBER, Size)]
    public readonly struct NPC_INPUT_NUMBER
    {
        public const int Size = 6;

        public readonly uint NpcId;

        public NPC_INPUT_NUMBER(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            NpcId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
