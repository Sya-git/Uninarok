using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00D7 (ZC_ROOM_NEWENTRY), variável. Placa de uma sala à vista, nova ou atualizada (SPEC-0022 FR-24).
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.ROOM_ENTRY, Size)]
    public readonly struct ROOM_ENTRY
    {
        public const int Size = -1;
        const int MaxTitle = 36;

        /// <summary>ID do dono (jogador ou NPC).</summary>
        public readonly uint OwnerId;
        public readonly uint ChatId;
        public readonly ushort Limit;
        public readonly ushort Users;
        /// <summary>0 privada, 1 pública, 2 sala de espera de NPC, 3 zona PK.</summary>
        public readonly byte Type;
        public readonly string Title;

        public ROOM_ENTRY(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            OwnerId = r.ReadUInt32();
            ChatId = r.ReadUInt32();
            Limit = r.ReadUInt16();
            Users = r.ReadUInt16();
            Type = r.ReadByte();
            // O título vai até o fim do pacote, sem NUL; o que passa do limite do servidor é descartado.
            var title = r.ReadSpan(r.Remaining);
            Title = WireText.ReadString(title.Length > MaxTitle ? title.Slice(0, MaxTitle) : title);
            r.EnsureConsumed();
        }
    }
}
