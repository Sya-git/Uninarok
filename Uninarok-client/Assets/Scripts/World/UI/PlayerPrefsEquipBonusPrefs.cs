using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-13; PLAN-0027 4.7. O tamanho da janela Bônus de Equip, lembrado neste computador; a posição é a da base
    // (id "equipment.bonus"). 0 é "sem valor lembrado": o valor ausente, ilegível ou fora da faixa.
    public sealed class PlayerPrefsEquipBonusPrefs : IEquipBonusPrefs
    {
        public const string WidthKey = "Uninarok.EquipBonus.Width";
        public const string HeightKey = "Uninarok.EquipBonus.Height";

        // Faixa aceita, em pixels: é também o mínimo e o máximo do redimensionamento da janela.
        internal const int MinWidth = 200, MaxWidth = 800;
        internal const int MinHeight = 200, MaxHeight = 600;

        public int Width
        {
            get => Load(WidthKey, MinWidth, MaxWidth);
            set => Save(WidthKey, value);
        }

        public int Height
        {
            get => Load(HeightKey, MinHeight, MaxHeight);
            set => Save(HeightKey, value);
        }

        static int Load(string key, int min, int max)
        {
            if (!PlayerPrefs.HasKey(key)) return 0;

            // Mesma leitura do PlayerPrefsInventoryPrefs: o GetString só devolve algo quando a chave guarda texto.
            int value = PlayerPrefs.GetInt(key, int.MinValue);
            if (value == int.MinValue || PlayerPrefs.GetString(key).Length != 0)
            {
                Debug.LogWarning($"[EquipBonus] valor ilegível em {key}; usando o padrão");
                return 0;
            }

            if (value == 0 || (value >= min && value <= max)) return value;

            Debug.LogWarning($"[EquipBonus] valor fora da faixa em {key} ({value}); usando o padrão");
            return 0;
        }

        // Grava já, como as posições de janela (SPEC-0018): só muda por ação do usuário.
        static void Save(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
}
