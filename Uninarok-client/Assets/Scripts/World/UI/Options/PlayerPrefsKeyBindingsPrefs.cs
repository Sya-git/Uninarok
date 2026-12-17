using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-16; plano §4.8. As teclas trocadas, lembradas neste computador (JSON só do que difere do padrão).
    public sealed class PlayerPrefsKeyBindingsPrefs : IKeyBindingsPrefs
    {
        public const string Key = "Uninarok.Keys.Overrides";

        public string Overrides
        {
            get => PlayerPrefs.GetString(Key, "");
            set
            {
                PlayerPrefs.SetString(Key, value ?? "");
                PlayerPrefs.Save();
            }
        }
    }
}
