using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>Preferências da loja: altura por janela (id da janela) e a opção de venda, lembradas neste computador.</summary>
    public interface IShopPrefs
    {
        int GetRows(string windowId);
        void SetRows(string windowId, int rows);
        bool SellWholeStack { get; set; }
    }

    /// <summary>Altura de cada janela de lista e opção de venda da loja (SPEC-0029 FR-5, FR-12; PLAN-0029 4.4). A altura é individual por id de janela.</summary>
    public sealed class ShopWindowModel
    {
        public const int MinRows = 2, MaxRows = 9, DefaultRows = 5;

        readonly IShopPrefs _prefs;
        readonly Dictionary<string, int> _rows = new Dictionary<string, int>();

        public ShopWindowModel(IShopPrefs prefs)
        {
            _prefs = prefs;
            SellWholeStack = prefs.SellWholeStack;
        }

        public bool SellWholeStack { get; private set; }

        /// <summary>Linhas da janela; valor lembrado fora de 2..9 volta ao padrão, com aviso.</summary>
        public int RowsOf(string windowId)
        {
            if (_rows.TryGetValue(windowId, out int rows)) return rows;

            int remembered = _prefs.GetRows(windowId);
            if (remembered < MinRows || remembered > MaxRows)
            {
                Debug.LogWarning($"[Shop] Altura lembrada {remembered} de {windowId} fora de {MinRows}..{MaxRows}; usando o padrão {DefaultRows}.");
                remembered = DefaultRows;
            }
            _rows[windowId] = remembered;
            return remembered;
        }

        /// <summary>Prende a altura da janela em 2..9 e grava.</summary>
        public void Resize(string windowId, int rows)
        {
            rows = Mathf.Clamp(rows, MinRows, MaxRows);
            _rows[windowId] = rows;
            _prefs.SetRows(windowId, rows);
        }

        public void ToggleSellWholeStack()
        {
            SellWholeStack = !SellWholeStack;
            _prefs.SellWholeStack = SellWholeStack;
        }
    }
}
