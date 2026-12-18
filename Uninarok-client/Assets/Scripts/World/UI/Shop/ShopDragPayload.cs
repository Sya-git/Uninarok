namespace Uninarok.World.UI
{
    // Lado de uma janela da loja: a lista (da loja ou do jogador) ou o carrinho.
    internal enum ShopSide : byte { List, Cart }

    // SPEC-0029 FR-4; PLAN-0029 4.6. O que o arrasto de uma linha da loja leva: o lado de origem e a posição na lista de origem
    // (a mesma de Row.Source). Um por linha do pool, reaproveitado (sem alocar por arrasto). Quem recebe relê a oferta pelo
    // modelo: a posição pode ter mudado durante o arrasto.
    internal sealed class ShopDragPayload
    {
        public ShopSide Origin;
        public int Index;
    }
}
