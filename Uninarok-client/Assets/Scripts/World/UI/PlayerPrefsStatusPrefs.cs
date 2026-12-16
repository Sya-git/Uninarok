using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-11, FR-20; PLAN-0027 4.9. O minimizado e a seção Talentos da janela Atributos, lembrados neste computador;
    // a posição é a da base (id "status").
    public sealed class PlayerPrefsStatusPrefs : IStatusPrefs
    {
        public const string CollapsedKey = "Uninarok.Status.Collapsed";
        public const string TalentsExpandedKey = "Uninarok.Status.TalentsExpanded";

        public bool Collapsed
        {
            get => Load(CollapsedKey);
            set => Save(CollapsedKey, value);
        }

        public bool TalentsExpanded
        {
            get => Load(TalentsExpandedKey);
            set => Save(TalentsExpandedKey, value);
        }

        // O padrão das duas chaves é falso: janela aberta e Talentos recolhido.
        static bool Load(string key)
        {
            if (!PlayerPrefs.HasKey(key)) return false;

            // Mesma leitura do PlayerPrefsInventoryPrefs: o GetString só devolve algo quando a chave guarda texto.
            int value = PlayerPrefs.GetInt(key, int.MinValue);
            if (value != int.MinValue && PlayerPrefs.GetString(key).Length == 0) return value != 0;

            Debug.LogWarning($"[Status] valor ilegível em {key}; usando o padrão");
            return false;
        }

        // Grava já, como as posições de janela (SPEC-0018): só muda por ação do usuário.
        static void Save(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
