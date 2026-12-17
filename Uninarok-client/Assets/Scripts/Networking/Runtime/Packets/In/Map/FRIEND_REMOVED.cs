using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x020A (ZC_DELETE_FRIENDS), 10 bytes.
    /// Um amigo saiu da lista (SPEC-0031 FR-8). Não aloca.
    /// </summary>
    [InPacket(PacketIds.FRIEND_REMOVED, Size)]
    public readonly struct FRIEND_REMOVED
    {
        public const int Size = 10;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>GID (id do personagem).</summary>
        public readonly uint CharId;

        public FRIEND_REMOVED(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            CharId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
