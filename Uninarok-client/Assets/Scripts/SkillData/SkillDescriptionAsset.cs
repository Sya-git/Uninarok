using UnityEngine;

namespace Uninarok.SkillData
{
    // SPEC-0019 FR-10, plano 4.10. Gerado pelo Import Skill Data; nunca editado à mão.
    public sealed class SkillDescriptionAsset : ScriptableObject
    {
        public int[] SkillIds;              // crescente
        public int[] FirstLine, LineCount;  // paralelos a SkillIds, em Lines
        public string[] Lines;              // linhas do arquivo sem o título, já em rich text do UI Toolkit
    }
}
