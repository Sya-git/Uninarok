using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0196 (structs <c>packet_status_change_end</c> e <c>packet_sc_notick</c>), 9 bytes. Um
    /// ícone de estado termina numa unidade (<see cref="State"/> 0) ou, sem <c>display_status_timers</c>, começa sem duração
    /// (<see cref="State"/> 1). O cliente usa o ícone <see cref="STATUS_CHANGE.TrickDeadIcon"/> (SPEC-0015 FR-4, plan D28) e o <see cref="STATUS_CHANGE.NightIcon"/> do próprio personagem (SPEC-0006, @day/@night).
    /// </summary>
    [InPacket(PacketIds.STATUS_CHANGE_END, Size)]
    public readonly struct STATUS_CHANGE_END
    {
        public const int Size = 9;

        /// <summary>ID do ícone (<c>SI_*</c>; <c>int16</c> no Hercules).</summary>
        public readonly ushort Index;
        public readonly uint UnitId;
        /// <summary>1 início, 0 fim.</summary>
        public readonly byte State;

        public STATUS_CHANGE_END(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            UnitId = r.ReadUInt32();
            State = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
