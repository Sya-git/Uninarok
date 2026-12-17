using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0209 (ZC_ADD_FRIENDS_LIST), 36 bytes.
    /// Resultado de um pedido de amizade (SPEC-0031 FR-10). Aloca o texto.
    /// </summary>
    [InPacket(PacketIds.FRIEND_REQUEST_RESULT, Size)]
    public readonly struct FRIEND_REQUEST_RESULT
    {
        public const int Size = 36;
        private const int NameBytes = 24;

        /// <summary>0 viraram amigos, 1 recusado, 2 sua lista está cheia, 3 a lista do outro está cheia.</summary>
        public readonly ushort Result;
        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>GID (id do personagem).</summary>
        public readonly uint CharId;
        /// <summary>Nome do personagem.</summary>
        public readonly string Name;

        public FRIEND_REQUEST_RESULT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadUInt16();
            AccountId = r.ReadUInt32();
            CharId = r.ReadUInt32();
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            r.EnsureConsumed();
        }
    }
}
