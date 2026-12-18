using System;

namespace Uninarok.World
{
    /// <summary>Carrinho da loja de NPC (SPEC-0029 FR-4, FR-6, FR-7; PLAN-0029 4.3). Stub de T2.1; T2.2 implementa.</summary>
    public sealed class ShopCart
    {
        public const int MaxAmount = 30000;

        public ShopCart(bool selling) { }
        public int Count => throw new NotImplementedException();
        public ShopLine this[int line] => throw new NotImplementedException();
        public long Total => throw new NotImplementedException();
        public int Version => throw new NotImplementedException();
        public int AmountOf(uint key) => throw new NotImplementedException();
        public int Room(in ShopLine unit, int limit, long zeny) => throw new NotImplementedException();
        public bool TryAdd(in ShopLine unit, int amount, int limit, long zeny) => throw new NotImplementedException();
        public bool Remove(int line, int amount) => throw new NotImplementedException();
        public void Clear() => throw new NotImplementedException();
    }
}
