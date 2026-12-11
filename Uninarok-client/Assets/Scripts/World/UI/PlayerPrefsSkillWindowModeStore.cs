using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0019 FR-9; PLAN-0019 4.5, 4.9. O modo grade/lista da janela de skills, lembrado neste computador (como a posição
    // da janela, SPEC-0018). Sem valor, ou com um valor que não é um modo, vale a grade.
    public sealed class PlayerPrefsSkillWindowModeStore
    {
        public const string Key = "Uninarok.UI.SkillWindow.Mode";

        public SkillWindowMode Load()
        {
            int value = PlayerPrefs.GetInt(Key, (int)SkillWindowMode.Grid);
            return value == (int)SkillWindowMode.List ? SkillWindowMode.List : SkillWindowMode.Grid;
        }

        // Gravada a cada troca: só acontece num clique do usuário.
        public void Save(SkillWindowMode mode)
        {
            PlayerPrefs.SetInt(Key, (int)mode);
            PlayerPrefs.Save();
        }
    }
}
