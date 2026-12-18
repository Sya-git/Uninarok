using System;

namespace Uninarok.World
{
    public interface IShopPrefs { int Rows { get; set; } bool SellWholeStack { get; set; } }

    /// <summary>Altura das listas e opção de venda da loja (SPEC-0029 FR-5, FR-12; PLAN-0029 4.4). Stub de T2.1; T2.4 implementa.</summary>
    public sealed class ShopWindowModel
    {
        public const int MinRows = 2, MaxRows = 9, DefaultRows = 5;

        public ShopWindowModel(IShopPrefs prefs) { }
        public int Rows => throw new NotImplementedException();
        public void Resize(int rows) => throw new NotImplementedException();
        public bool SellWholeStack => throw new NotImplementedException();
        public void ToggleSellWholeStack() => throw new NotImplementedException();
    }
}
