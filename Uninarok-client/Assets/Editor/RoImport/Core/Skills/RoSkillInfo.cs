using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>What the client's skill info lists give for one skill id (PLAN-0014 4.3): its max level and its name per language. Other fields of the lists are not kept.</summary>
    public sealed class RoSkillInfo
    {
        /// <summary>MaxLv of skillinfolist.lub; 0 when the base list has no value for the skill.</summary>
        public int MaxLv;

        /// <summary>Indexed by (int)<see cref="SkillLanguage"/> (EnUs, PtBr, EsEs, Ko); "" when absent. Ko is never filled by the lub lists.</summary>
        public string[] Names = { "", "", "", "" };
    }
}
