using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0828, 14 bytes. Resposta ao agendamento de exclusão (SPEC-0023 plan 4.2).</summary>
    [InPacket(PacketIds.CHARACTER_DELETE_RESERVED, Size)]
    public readonly struct CHARACTER_DELETE_RESERVED
    {
        public const int Size = 14;

        public readonly int CharId;
        public readonly int Result;
        public readonly int Seconds;

        public CHARACTER_DELETE_RESERVED(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            CharId = r.ReadInt32();
            Result = r.ReadInt32();
            Seconds = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
