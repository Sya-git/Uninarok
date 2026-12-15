using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00DB (ZC_ENTER_ROOM), variável. Entrada aceita, com os membros da sala
    /// (SPEC-0022 FR-25, FR-26). Pacote frio: aloca o array e os nomes.
    /// </summary>
    [InPacket(PacketIds.ROOM_JOINED, Size)]
    public readonly struct ROOM_JOINED
    {
        public const int Size = -1;
        const int NameBytes = 24;
        const int MemberBytes = 4 + NameBytes;

        public readonly struct Member
        {
            public readonly string Name;
            public readonly bool Owner;

            public Member(string name, bool owner)
            {
                Name = name;
                Owner = owner;
            }
        }

        public readonly uint ChatId;
        public readonly Member[] Members;

        public ROOM_JOINED(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            ChatId = r.ReadUInt32();
            // A contagem sai do comprimento (limitado pelo ushort do cabeçalho) e é conferida antes de alocar.
            if (r.Remaining % MemberBytes != 0)
                throw new PacketFormatException($"ROOM_JOINED member list of {r.Remaining} byte(s) is not a multiple of {MemberBytes}");
            Members = new Member[r.Remaining / MemberBytes];
            for (int i = 0; i < Members.Length; i++)
            {
                bool owner = r.ReadUInt32() == 0;   // papel 0 é o dono
                Members[i] = new Member(WireText.ReadString(r.ReadSpan(NameBytes)), owner);
            }
            r.EnsureConsumed();
        }
    }
}
