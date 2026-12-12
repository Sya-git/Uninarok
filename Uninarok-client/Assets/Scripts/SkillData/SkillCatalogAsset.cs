using UnityEngine;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1. Arrays gerados. Um ScriptableObject por arquivo, com o nome da classe:
    // sem isso o Unity grava o asset sem referência de script.
    public sealed class SkillCatalogAsset : ScriptableObject
    {
        public SkillRecord[] Skills;      // ordered by Id
        public JobRecord[] Jobs;          // ordered by Job
        public int[] SkillIdsByJob;
        // SPEC-0019 plano 4.1 e 4.10: arrays planos novos; nulos em asset antigo (T1.1 só declara).
        public SkillPrerequisite[] Prerequisites;   // por registro, na ordem do arquivo
        public int[] SpAmounts;                     // SP por nível, nível 1 em FirstSp
        public int[] SkillSlotsByJob;               // paralelo a SkillIdsByJob: linha * 7 + coluna
        public SkillCastTime[] CastTimes;           // por nível, nível 1 em FirstCast
    }
}
