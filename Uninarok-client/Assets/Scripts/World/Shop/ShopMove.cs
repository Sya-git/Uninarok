namespace Uninarok.World
{
    /// <summary>O que o gesto de mover um item entre as listas da loja pede à vista (SPEC-0029 FR-4, FR-5; PLAN-0029 4.2).</summary>
    public enum ShopMoveKind : byte { None, Direct, Ask }

    /// <summary><see cref="ShopMoveKind.Direct"/>: mover <see cref="Initial"/>; <see cref="ShopMoveKind.Ask"/>: perguntar de 1 a <see cref="Max"/>.</summary>
    public readonly struct ShopMove
    {
        public readonly ShopMoveKind Kind;
        public readonly int Max, Initial;

        public ShopMove(ShopMoveKind kind, int max, int initial)
        {
            Kind = kind; Max = max; Initial = initial;
        }
    }
}
