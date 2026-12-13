using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x082C, 10 bytes. Resposta ao cancelamento da exclusão (SPEC-0023 plan 4.2).</summary>
    [InPacket(PacketIds.CHARACTER_DELETE_CANCELLED, Size)]
    public readonly struct CHARACTER_DELETE_CANCELLED
    {
        public const int Size = 10;

        public readonly int CharId;
        public readonly int Result;

        public CHARACTER_DELETE_CANCELLED(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            CharId = r.ReadInt32();
            Result = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
