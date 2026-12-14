using System;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Data
{
    /// <summary>
    /// Os quatro slots de carta de um item, <c>uint[4]</c>, 16 bytes no wire (Hercules <c>struct EQUIPSLOTINFO</c>). Sem alocação.
    /// Usada pelas listas do inventário e por <c>ITEM_PICKUP_ACK</c> (SPEC-0026 FR-9; docs/data/ItemCards.md).
    /// </summary>
    public readonly struct ItemCards
    {
        public const int Count = 4;

        public readonly uint Card0, Card1, Card2, Card3;

        public ItemCards(uint card0, uint card1, uint card2, uint card3)
        {
            Card0 = card0;
            Card1 = card1;
            Card2 = card2;
            Card3 = card3;
        }

        internal ItemCards(ref PacketReader r)
        {
            Card0 = r.ReadUInt32();
            Card1 = r.ReadUInt32();
            Card2 = r.ReadUInt32();
            Card3 = r.ReadUInt32();
        }

        public uint this[int index] => index switch
        {
            0 => Card0,
            1 => Card1,
            2 => Card2,
            3 => Card3,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>
        /// Item forjado, criado ou de pet: os slots guardam outros dados, não cartas. Valem os 16 bits baixos de
        /// <see cref="Card0"/> (o servidor guarda o marcador de pet como <c>short</c> negativo).
        /// </summary>
        public bool Special
        {
            get
            {
                ushort mark = unchecked((ushort)Card0);
                return mark == 0x00FF || mark == 0x00FE || mark == 0xFF00;
            }
        }
    }
}
