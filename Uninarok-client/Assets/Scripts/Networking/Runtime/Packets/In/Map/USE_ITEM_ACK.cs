using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x01C8 (ZC_USE_ITEM_ACK), 15 bytes. Resposta ao uso de um item (SPEC-0026 FR-6,
    /// FR-10). O sucesso vai para a área: o <see cref="AccountId"/> diz de quem é.
    /// </summary>
    [InPacket(PacketIds.USE_ITEM_ACK, Size)]
    public readonly struct USE_ITEM_ACK
    {
        public const int Size = 15;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        public readonly uint ItemId;
        public readonly uint AccountId;
        /// <summary>Quantidade restante; 0 na recusa.</summary>
        public readonly ushort Amount;
        /// <summary>1: usado; 0: recusado.</summary>
        public readonly byte Result;

        public USE_ITEM_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            ItemId = r.ReadUInt32();
            AccountId = r.ReadUInt32();
            Amount = r.ReadUInt16();
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
