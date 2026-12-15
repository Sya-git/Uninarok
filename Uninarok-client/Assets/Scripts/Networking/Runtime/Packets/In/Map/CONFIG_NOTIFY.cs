using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x02DA, 3 bytes. Estado inicial de Exibir Equip (SPEC-0027 FR-10).</summary>
    [InPacket(PacketIds.CONFIG_NOTIFY, Size)]
    public readonly struct CONFIG_NOTIFY
    {
        public const int Size = 3;

        public readonly bool ShowEquip;

        public CONFIG_NOTIFY(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            ShowEquip = r.ReadByte() != 0;
            r.EnsureConsumed();
        }
    }
}
