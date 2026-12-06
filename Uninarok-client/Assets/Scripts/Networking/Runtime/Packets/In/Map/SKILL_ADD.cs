using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0111 (ZC_ADD_SKILL), 39 bytes. Uma skill entra na árvore (também as que não
    /// couberam em <see cref="SKILL_LIST"/>); um registro <c>SKILLDATA</c> (SPEC-0015 FR-1, plan S2). Pacote frio: aloca o nome.
    /// </summary>
    [InPacket(PacketIds.SKILL_ADD, Size)]
    public readonly struct SKILL_ADD
    {
        public const int Size = 39;

        public readonly ushort Id;
        public readonly int Inf;
        public readonly ushort Level;
        public readonly ushort Sp;
        public readonly ushort Range;
        public readonly string Name;
        public readonly byte UpFlag;

        public SKILL_ADD(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            var e = new SKILL_LIST.Entry(ref r);
            r.EnsureConsumed();
            Id = e.Id;
            Inf = e.Inf;
            Level = e.Level;
            Sp = e.Sp;
            Range = e.Range;
            Name = e.Name;
            UpFlag = e.UpFlag;
        }
    }
}
