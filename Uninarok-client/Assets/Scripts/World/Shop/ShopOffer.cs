namespace Uninarok.World
{
    /// <summary>Linha da loja de NPC na compra (SPEC-0029 FR-2, FR-6; PLAN-0029 4.2). Tipos 4 e 5 (equipamento) não empilham (S-3).</summary>
    public readonly struct ShopOffer
    {
        public readonly uint ItemId, Price, FinalPrice;
        /// <summary>Tipo no fio.</summary>
        public readonly byte Type;

        public ShopOffer(uint itemId, uint price, uint finalPrice, byte type)
        {
            ItemId = itemId; Price = price; FinalPrice = finalPrice; Type = type;
        }

        public bool Stackable => Type != 4 && Type != 5;
        public bool Discounted => FinalPrice != Price;
    }
}
