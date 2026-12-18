namespace Uninarok.World
{
    /// <summary>Linha da loja de NPC na venda (SPEC-0029 FR-3; PLAN-0029 4.2). Nome, quantidade e ícone vêm do inventário.</summary>
    public readonly struct ShopSellOffer
    {
        /// <summary>Índice do inventário (o mesmo do servidor).</summary>
        public readonly ushort Index;
        public readonly uint Price, FinalPrice;

        public ShopSellOffer(ushort index, uint price, uint finalPrice)
        {
            Index = index; Price = price; FinalPrice = finalPrice;
        }
    }
}
