using System;
using Unity.Collections;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x010F (ZC_SKILLINFO_LIST, struct <c>SKILLDATA</c>), variável. A árvore de skills
    /// inteira do próprio personagem em registros de 37 bytes (SPEC-0015 FR-1, plan S2). Pacote frio: aloca o array e os nomes.
    /// </summary>
    [InPacket(PacketIds.SKILL_LIST, Size)]
    public readonly struct SKILL_LIST
    {
        public const int Size = -1;
        public const int RecordSize = 37;
        /// <summary>Bytes do nome no wire (NAME_LENGTH, com o NUL).</summary>
        public const int NameBytes = 24;

        /// <summary>Um registro <c>SKILLDATA</c>; o mesmo layout de <see cref="SKILL_ADD"/>.</summary>
        public readonly struct Entry
        {
            public readonly ushort Id;
            /// <summary>Bits de alvo (<c>inf</c>): 0x01 ataque, 0x02 chão, 0x04 si mesmo, 0x10 suporte, 0x20 trap; 0 passiva (S3).</summary>
            public readonly int Inf;
            public readonly ushort Level;
            public readonly ushort Sp;
            /// <summary>Alcance em células (<c>range2</c>).</summary>
            public readonly ushort Range;
            /// <summary>Nome interno da skill (por exemplo <c>SM_BASH</c>).</summary>
            public readonly string Name;
            /// <summary>1 se o nível ainda pode subir.</summary>
            public readonly byte UpFlag;

            internal Entry(ref PacketReader r)
            {
                Id = r.ReadUInt16();
                Inf = r.ReadInt32();
                Level = r.ReadUInt16();
                Sp = r.ReadUInt16();
                Range = r.ReadUInt16();
                // 24 bytes Windows-1252 cabem em 23 * 3 bytes UTF-8: FixedString128Bytes nunca corta.
                var name = new FixedString128Bytes();
                WireText.Read(ref r, NameBytes, ref name);
                Name = name.ToString();
                UpFlag = r.ReadByte();
            }
        }

        public readonly Entry[] Skills;

        public SKILL_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            if (r.Remaining % RecordSize != 0)
                throw new PacketFormatException($"SKILL_LIST record list of {r.Remaining} byte(s) is not a multiple of {RecordSize}");
            Skills = new Entry[r.Remaining / RecordSize];
            for (int i = 0; i < Skills.Length; i++) Skills[i] = new Entry(ref r);
            r.EnsureConsumed();
        }
    }
}
