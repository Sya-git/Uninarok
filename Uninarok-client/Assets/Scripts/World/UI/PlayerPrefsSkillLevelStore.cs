using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0019 FR-4; PLAN-0019 4.5, D14. O nível escolhido de cada skill, por personagem, no PlayerPrefs deste computador:
    // uma chave por personagem, com pares skill:nível separados por ';' ("19:3;28:5"), em cultura invariante.
    public sealed class PlayerPrefsSkillLevelStore : ISkillLevelStore
    {
        public const string KeyPrefix = "Uninarok.Skills.ChosenLevel.";
        const char PairSeparator = ';';
        const char ValueSeparator = ':';

        readonly StringBuilder _text = new StringBuilder();

        public static string KeyOf(int characterId) => KeyPrefix + characterId.ToString(CultureInfo.InvariantCulture);

        public void Load(int characterId, Dictionary<int, int> levels)
        {
            levels.Clear();

            string key = KeyOf(characterId);
            string value = PlayerPrefs.GetString(key, string.Empty);
            if (value.Length == 0) return;

            if (!TryParse(value, levels))
            {
                // Valor ilegível: ignora tudo (nada parcial) e segue com os níveis de fábrica.
                levels.Clear();
                Debug.LogWarning($"[SkillLevelStore] valor ilegível em '{key}', ignorado: '{value}'");
            }
        }

        public void Save(int characterId, Dictionary<int, int> levels)
        {
            _text.Clear();
            foreach (var pair in levels)
            {
                if (_text.Length > 0) _text.Append(PairSeparator);
                _text.Append(pair.Key.ToString(CultureInfo.InvariantCulture))
                     .Append(ValueSeparator)
                     .Append(pair.Value.ToString(CultureInfo.InvariantCulture));
            }

            PlayerPrefs.SetString(KeyOf(characterId), _text.ToString());
            // Grava já: sem isto o PlayerPrefs só vai para o disco ao sair normalmente.
            PlayerPrefs.Save();
        }

        static bool TryParse(string value, Dictionary<int, int> levels)
        {
            int start = 0;
            while (start <= value.Length)
            {
                int end = value.IndexOf(PairSeparator, start);
                if (end < 0) end = value.Length;

                string pair = value.Substring(start, end - start);
                int split = pair.IndexOf(ValueSeparator);
                if (split <= 0
                    || !int.TryParse(pair.Substring(0, split), NumberStyles.Integer, CultureInfo.InvariantCulture, out int skill)
                    || !int.TryParse(pair.Substring(split + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int level))
                {
                    return false;
                }

                levels[skill] = level;
                start = end + 1;
            }
            return true;
        }
    }
}
