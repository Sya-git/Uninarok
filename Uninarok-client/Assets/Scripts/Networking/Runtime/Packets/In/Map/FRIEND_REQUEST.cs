using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0207 (ZC_REQ_ADD_FRIENDS), 34 bytes.
    /// Outro personagem pede para ser amigo (SPEC-0031 FR-10). Aloca o texto.
    /// </summary>
    [InPacket(PacketIds.FRIEND_REQUEST, Size)]
    public readonly struct FRIEND_REQUEST
    {
        public const int Size = 34;
        private const int NameBytes = 24;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>GID (id do personagem).</summary>
        public readonly uint CharId;
        /// <summary>Nome do personagem.</summary>
        public readonly string Name;

        public FRIEND_REQUEST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            CharId = r.ReadUInt32();
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            r.EnsureConsumed();
        }
    }
}
