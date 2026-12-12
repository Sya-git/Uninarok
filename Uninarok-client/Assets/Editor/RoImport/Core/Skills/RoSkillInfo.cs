using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>What the client's skill info lists give for one skill id (PLAN-0014 4.3): its max level and its name per language. Other fields of the lists are not kept.</summary>
    public sealed class RoSkillInfo
    {
        /// <summary>MaxLv of skillinfolist.lub; 0 when the base list has no value for the skill.</summary>
        public int MaxLv;

        /// <summary>bSeperateLv da lista base (SPEC-0019 4.1); false se ausente. Stub da T1.1: lido na T1.3.</summary>
        public bool SeparateLevels;

        /// <summary>_NeedSkillList da lista base, na ordem do arquivo; vazio se ausente.</summary>
        public (int Skill, int Level)[] Needs = System.Array.Empty<(int Skill, int Level)>();

        /// <summary>SpAmount da lista base, por nível; vazio se ausente.</summary>
        public int[] SpAmount = System.Array.Empty<int>();

        /// <summary>Indexed by (int)<see cref="SkillLanguage"/> (EnUs, PtBr, EsEs, Ko); "" when absent. Ko is never filled by the lub lists.</summary>
        public string[] Names = { "", "", "", "" };
    }
}
