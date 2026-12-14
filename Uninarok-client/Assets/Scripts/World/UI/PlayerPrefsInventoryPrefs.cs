using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0026 FR-12, FR-14; PLAN-0026 4.4. A aba, o tamanho, o minimizado e a trava do inventário, lembrados neste
    // computador; a posição da janela é a da base (id "inventory"). A faixa de cada valor é conferida (e avisada) pelo
    // InventoryWindowModel; aqui só se trata o que nem dá para ler como inteiro.
    public sealed class PlayerPrefsInventoryPrefs : IInventoryPrefs
    {
        public const string TabKey = "Uninarok.Inventory.Tab";
        public const string ColumnsKey = "Uninarok.Inventory.Columns";
        public const string RowsKey = "Uninarok.Inventory.Rows";
        public const string CollapsedKey = "Uninarok.Inventory.Collapsed";
        public const string DropLockedKey = "Uninarok.Inventory.DropLocked";

        public int Tab
        {
            get => Load(TabKey, (int)InventoryTab.Item);
            set => Save(TabKey, value);
        }

        public int Columns
        {
            get => Load(ColumnsKey, 7);
            set => Save(ColumnsKey, value);
        }

        public int Rows
        {
            get => Load(RowsKey, 4);
            set => Save(RowsKey, value);
        }

        public bool Collapsed
        {
            get => Load(CollapsedKey, 0) != 0;
            set => Save(CollapsedKey, value ? 1 : 0);
        }

        public bool DropLocked
        {
            get => Load(DropLockedKey, 0) != 0;
            set => Save(DropLockedKey, value ? 1 : 0);
        }

        static int Load(string key, int fallback)
        {
            if (!PlayerPrefs.HasKey(key)) return fallback;

            // Mesma leitura do PlayerPrefsHotbarPrefs: o GetString só devolve algo quando a chave guarda texto.
            int value = PlayerPrefs.GetInt(key, int.MinValue);
            if (value != int.MinValue && PlayerPrefs.GetString(key).Length == 0) return value;

            Debug.LogWarning($"[Inventory] valor ilegível em {key}; usando {fallback}");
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
