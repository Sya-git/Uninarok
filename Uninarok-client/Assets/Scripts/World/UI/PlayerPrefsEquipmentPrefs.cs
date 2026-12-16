using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-11; PLAN-0027 4.4. A aba e o minimizado da janela Equipamentos, lembrados neste computador; a posição é a
    // da base (id "equipment"). A aba fora da faixa é tratada e avisada aqui, e o EquipmentWindowModel já recebe o padrão.
    public sealed class PlayerPrefsEquipmentPrefs : IEquipmentPrefs
    {
        public const string TabKey = "Uninarok.Equipment.Tab";
        public const string CollapsedKey = "Uninarok.Equipment.Collapsed";

        const int EquipTab = 0, SpecialTab = 1;

        public int Tab
        {
            get
            {
                int tab = Load(TabKey, EquipTab);
                if (tab == EquipTab || tab == SpecialTab) return tab;
                Debug.LogWarning($"[Equipment] aba lembrada inválida em {TabKey} ({tab}); usando o padrão");
                return EquipTab;
            }
            set => Save(TabKey, value);
        }

        public bool Collapsed
        {
            get => Load(CollapsedKey, 0) != 0;
            set => Save(CollapsedKey, value ? 1 : 0);
        }

        static int Load(string key, int fallback)
        {
            if (!PlayerPrefs.HasKey(key)) return fallback;

            // Mesma leitura do PlayerPrefsInventoryPrefs: o GetString só devolve algo quando a chave guarda texto.
            int value = PlayerPrefs.GetInt(key, int.MinValue);
            if (value != int.MinValue && PlayerPrefs.GetString(key).Length == 0) return value;

            Debug.LogWarning($"[Equipment] valor ilegível em {key}; usando {fallback}");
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
