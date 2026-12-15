using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x02DA, 3 bytes. Estado inicial de Exibir Equip (SPEC-0027 FR-10).</summary>
    public readonly struct CONFIG_NOTIFY
    {
        public readonly bool ShowEquip;

        public CONFIG_NOTIFY(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}
