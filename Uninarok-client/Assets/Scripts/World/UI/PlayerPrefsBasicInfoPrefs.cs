using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0025 FR-2, FR-7; PLAN-0025 4.1. A forma (compacta ou completa) da janela de informações básicas e o menu
    // aberto, lembrados neste computador.
    public sealed class PlayerPrefsBasicInfoPrefs : IBasicInfoPrefs
    {
        public const string CompactKey = "Uninarok.BasicInfo.Compact";
        public const string MenuOpenKey = "Uninarok.BasicInfo.MenuOpen";

        public bool Compact
        {
            get => Load(CompactKey, false);
            set => Save(CompactKey, value);
        }

        public bool MenuOpen
        {
            get => Load(MenuOpenKey, true);
            set => Save(MenuOpenKey, value);
        }

        static bool Load(string key, bool fallback)
        {
            if (!PlayerPrefs.HasKey(key)) return fallback;

            // Mesma leitura do PlayerPrefsInventoryPrefs: o GetString só devolve algo quando a chave guarda texto.
            int value = PlayerPrefs.GetInt(key, int.MinValue);
            if (value != int.MinValue && PlayerPrefs.GetString(key).Length == 0) return value != 0;

            Debug.LogWarning($"[BasicInfo] valor ilegível em {key}; usando o padrão");
            return fallback;
        }

        // Grava já, como as posições de janela (SPEC-0018): só muda por ação do usuário.
        static void Save(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
