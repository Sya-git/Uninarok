using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0020 FR-7, FR-8, FR-9; PLAN-0020 4.3. A versão e a visibilidade das barras de atalhos, lembradas neste computador.
    // A faixa de cada valor é conferida (e avisada) pelo HotbarModel; aqui só se trata o que nem dá para ler como inteiro.
    public sealed class PlayerPrefsHotbarPrefs : IHotbarPrefs
    {
        public const string TabKey = "Uninarok.UI.Hotbar.Tab";
        public const string RowsKey = "Uninarok.UI.Hotbar.Rows";
        public const string HiddenKey = "Uninarok.UI.Hotbar.Hidden";

        public int Tab
        {
            get => Load(TabKey, 0);
            set => Save(TabKey, value);
        }

        public int Rows
        {
            get => Load(RowsKey, 1);
            set => Save(RowsKey, value);
        }

        public HotbarHidden Hidden
        {
            get
            {
                int value = Load(HiddenKey, (int)HotbarHidden.Shown);
                // O enum é um byte: sem isto, um 256 gravado viraria Shown sem o aviso do modelo.
                return (HotbarHidden)((uint)value <= byte.MaxValue ? value : byte.MaxValue);
            }
            set => Save(HiddenKey, (int)value);
        }

        static int Load(string key, int fallback)
        {
            if (!PlayerPrefs.HasKey(key)) return fallback;

            // O GetInt devolve o padrão pedido quando a chave guarda outro tipo, mas não sempre: no Windows um texto de 3
            // letras ocupa 4 bytes e é lido como inteiro. O GetString só devolve algo quando a chave guarda texto.
            int value = PlayerPrefs.GetInt(key, int.MinValue);
            if (value != int.MinValue && PlayerPrefs.GetString(key).Length == 0) return value;

            Debug.LogWarning($"Barra de atalhos: valor ilegível em {key}; usando {fallback}.");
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
