using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0206 (ZC_FRIENDS_STATE), 35 bytes.
    /// Um amigo entrou ou saiu do jogo (SPEC-0031 FR-8). Aloca o texto.
    /// </summary>
    [InPacket(PacketIds.FRIEND_STATE, Size)]
    public readonly struct FRIEND_STATE
    {
        public const int Size = 35;
        private const int NameBytes = 24;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>GID (id do personagem).</summary>
        public readonly uint CharId;
        /// <summary>Conectado. No fio é o byte "offline": 0 = conectado.</summary>
        public readonly bool Online;
        /// <summary>Nome do personagem.</summary>
        public readonly string Name;

        public FRIEND_STATE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            CharId = r.ReadUInt32();
            Online = r.ReadByte() == 0;     // no fio: 1 = offline
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            r.EnsureConsumed();
        }
    }
}
