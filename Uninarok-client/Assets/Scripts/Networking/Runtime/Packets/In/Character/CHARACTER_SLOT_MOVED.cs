using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0B70, tamanho variável. Resposta à mudança de slot (SPEC-0023 plan 4.2). A terceira palavra do payload não é usada e não é armazenada.</summary>
    [InPacket(PacketIds.CHARACTER_SLOT_MOVED, Size)]
    public readonly struct CHARACTER_SLOT_MOVED
    {
        public const int Size = -1;
        private const int UnusedWireBytes = 2;

        /// <summary>0 sucesso, 1 falha.</summary>
        public readonly ushort Result;

        public CHARACTER_SLOT_MOVED(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadUInt16();
            r.Skip(UnusedWireBytes);
            r.EnsureConsumed();
        }
    }
}
