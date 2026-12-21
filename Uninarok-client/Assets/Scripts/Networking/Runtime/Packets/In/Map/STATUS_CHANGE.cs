using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0983 (struct <c>packet_status_change</c>), 29 bytes. Um ícone de estado começa numa
    /// unidade, com a duração. O pacote decodifica o layout inteiro; o cliente só usa o ícone <see cref="PostDelayIcon"/> do
    /// próprio personagem (SPEC-0015 FR-9, plan S12, D10) e o ícone <see cref="TrickDeadIcon"/> de qualquer unidade (FR-4, D28).
    /// </summary>
    [InPacket(PacketIds.STATUS_CHANGE, Size)]
    public readonly struct STATUS_CHANGE
    {
        public const int Size = 29;
        /// <summary>Ícone do delay pós-cast (<c>SI_POSTDELAY</c>).</summary>
        public const ushort PostDelayIcon = 46;
        /// <summary>Ícone de Fingir de Morto (<c>SI_TRICKDEAD</c>, <c>EFST_TRICKDEAD</c>).</summary>
        public const ushort TrickDeadIcon = 29;
        /// <summary>Ícone da noite (<c>SI_SKE</c>), do próprio personagem (SPEC-0006 FR-18, D34).</summary>
        public const ushort NightIcon = 160;

        /// <summary>ID do ícone (<c>SI_*</c>; <c>int16</c> no Hercules).</summary>
        public readonly ushort Index;
        public readonly uint UnitId;
        /// <summary>1 início, 0 fim.</summary>
        public readonly byte State;
        /// <summary>Duração total em ms.</summary>
        public readonly uint Total;
        /// <summary>Duração restante em ms.</summary>
        public readonly uint Left;
        public readonly int Val1;
        public readonly int Val2;
        public readonly int Val3;

        public STATUS_CHANGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            UnitId = r.ReadUInt32();
            State = r.ReadByte();
            Total = r.ReadUInt32();
            Left = r.ReadUInt32();
            Val1 = r.ReadInt32();
            Val2 = r.ReadInt32();
            Val3 = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
