namespace Uninarok.World
{
    /// <summary>Linha do carrinho da loja de NPC (SPEC-0029 FR-4, FR-6; PLAN-0029 4.3). Tipos 4 e 5 (equipamento) não empilham.</summary>
    public readonly struct ShopLine
    {
        public readonly uint Key;                      // compra: itemId; venda: índice do inventário
        public readonly uint ItemId;
        public readonly uint ListPrice, FinalPrice;    // por unidade
        public readonly byte Type;
        public readonly int Amount;

        public ShopLine(uint key, uint itemId, uint listPrice, uint finalPrice, byte type, int amount)
        {
            Key = key; ItemId = itemId; ListPrice = listPrice; FinalPrice = finalPrice; Type = type; Amount = amount;
        }

        public bool Stackable => Type != 4 && Type != 5;
    }
}
