using UnityEngine;

namespace Uninarok.World
{
    public interface IShopPrefs { int Rows { get; set; } bool SellWholeStack { get; set; } }

    /// <summary>Altura das listas e opção de venda da loja (SPEC-0029 FR-5, FR-12; PLAN-0029 4.4).</summary>
    public sealed class ShopWindowModel
    {
        public const int MinRows = 2, MaxRows = 9, DefaultRows = 5;

        readonly IShopPrefs _prefs;

        public ShopWindowModel(IShopPrefs prefs)
        {
            _prefs = prefs;
            int remembered = prefs.Rows;
            if (remembered < MinRows || remembered > MaxRows)
            {
                Debug.LogWarning($"[Shop] Altura lembrada {remembered} fora de {MinRows}..{MaxRows}; usando o padrão {DefaultRows}.");
                Rows = DefaultRows;
            }
            else
            {
                Rows = remembered;
            }
            SellWholeStack = prefs.SellWholeStack;
        }

        public int Rows { get; private set; }
        public bool SellWholeStack { get; private set; }

        /// <summary>Prende a altura em 2..9 e grava.</summary>
        public void Resize(int rows)
        {
            Rows = Mathf.Clamp(rows, MinRows, MaxRows);
            _prefs.Rows = Rows;
        }

        public void ToggleSellWholeStack()
        {
            SellWholeStack = !SellWholeStack;
            _prefs.SellWholeStack = SellWholeStack;
        }
    }
}
