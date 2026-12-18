using UnityEngine;
using Uninarok.World;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-5, FR-12; PLAN-0029 4.4. A altura de cada lista da loja e a opção "não perguntar a quantidade, vender tudo",
    // lembradas neste computador. A faixa da altura é conferida aqui (valor fora dela volta ao padrão, com aviso).
    public sealed class PlayerPrefsShopPrefs : IShopPrefs
    {
        public const string RowsKeyPrefix = "Uninarok.Shop.Rows.";
        public const string SellWholeStackKey = "Uninarok.Shop.SellWholeStack";

        // Uma chave por janela (SPEC-0029 FR-12): Uninarok.Shop.Rows.<id>.
        public int GetRows(string windowId) => LoadRows(RowsKeyPrefix + windowId);

        public void SetRows(string windowId, int rows) => Save(RowsKeyPrefix + windowId, rows);

        public bool SellWholeStack
        {
            get => Load(SellWholeStackKey, 0) != 0;
            set => Save(SellWholeStackKey, value ? 1 : 0);
        }

        static int LoadRows(string key)
        {
            int value = Load(key, ShopWindowModel.DefaultRows);
            if (value >= ShopWindowModel.MinRows && value <= ShopWindowModel.MaxRows) return value;

            Debug.LogWarning($"[Shop] altura fora da faixa em {key} ({value}); usando {ShopWindowModel.DefaultRows}");
            return ShopWindowModel.DefaultRows;
        }

        static int Load(string key, int fallback)
        {
            if (!PlayerPrefs.HasKey(key)) return fallback;

            // Mesma leitura do PlayerPrefsHotbarPrefs: o GetString só devolve algo quando a chave guarda texto.
            int value = PlayerPrefs.GetInt(key, int.MinValue);
            if (value != int.MinValue && PlayerPrefs.GetString(key).Length == 0) return value;

            Debug.LogWarning($"[Shop] valor ilegível em {key}; usando {fallback}");
            return fallback;
        }

        // Grava já, como as posições de janela (SPEC-0018): só muda por ação do usuário.
        static void Save(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
}
