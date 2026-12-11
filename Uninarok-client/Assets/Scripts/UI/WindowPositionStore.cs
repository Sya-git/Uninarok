using System.Globalization;
using UnityEngine;

namespace Uninarok.UI
{
    // SPEC-0018 FR-2; PLAN-0018 4.2. Posições no PlayerPrefs deste computador: uma chave por id, com o texto "x;y" em
    // unidades de painel e cultura invariante.
    public sealed class WindowPositionStore : IWindowPositionStore
    {
        const string KeyPrefix = "Uninarok.UI.Window.";
        const char Separator = ';';

        // false: nada guardado, ou um texto que não é uma posição.
        public bool TryLoad(string id, out Vector2 position)
        {
            position = default;

            string value = PlayerPrefs.GetString(KeyPrefix + id, string.Empty);
            int split = value.IndexOf(Separator);
            if (split < 0
                || !TryParse(value.Substring(0, split), out float x)
                || !TryParse(value.Substring(split + 1), out float y))
            {
                return false;
            }

            position = new Vector2(x, y);
            return true;
        }

        public void Save(string id, Vector2 position)
        {
            PlayerPrefs.SetString(KeyPrefix + id, Format(position.x) + Separator + Format(position.y));
            // Grava já: sem isto o PlayerPrefs só vai para o disco ao sair normalmente. Só é chamado ao soltar um arrasto.
            PlayerPrefs.Save();
        }

        static string Format(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        static bool TryParse(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
