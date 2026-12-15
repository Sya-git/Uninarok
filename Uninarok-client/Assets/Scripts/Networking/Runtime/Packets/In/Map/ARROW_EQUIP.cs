using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x013C, 4 bytes. A munição vestida (SPEC-0027 FR-2).</summary>
    public readonly struct ARROW_EQUIP
    {
        public readonly ushort Index;

        public ARROW_EQUIP(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}
