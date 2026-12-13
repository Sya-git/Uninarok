using System;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08D4, 8 bytes. Move ou troca um personagem de slot (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.10.</summary>
    public readonly struct CHARACTER_SLOT_MOVE
    {
        public readonly ushort FromSlot;
        public readonly ushort ToSlot;

        public CHARACTER_SLOT_MOVE(ushort fromSlot, ushort toSlot) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
