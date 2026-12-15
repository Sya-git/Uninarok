using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x02D8 (p_cz_config), 10 bytes. Muda uma opção guardada no servidor (SPEC-0027 FR-10).</summary>
    [OutPacket(PacketIds.CONFIG_SET, Size)]
    public readonly struct CONFIG_SET : IOutgoingPacket
    {
        public const int Size = 10;

        /// <summary>Tipo da opção (0 = Exibir Equip).</summary>
        public readonly uint Type;
        /// <summary>Valor da opção.</summary>
        public readonly uint Value;

        public CONFIG_SET(uint type, uint value)
        {
            Type = type;
            Value = value;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.CONFIG_SET);
            w.WriteUInt32(Type);
            w.WriteUInt32(Value);
        }
    }
}
