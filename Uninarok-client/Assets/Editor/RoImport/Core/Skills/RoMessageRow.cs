namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>One kept row of msgstringtable_ml.csv: the MSI_* key and its text per language.</summary>
    public sealed class RoMessageRow
    {
        /// <summary>Decoded key, e.g. "MSI_SKILL_FAIL_LEVEL".</summary>
        public string Key;

        /// <summary>Indexed by (int)Uninarok.SkillData.SkillLanguage (EnUs, PtBr, EsEs, Ko); "" when the cell is empty.</summary>
        public string[] Texts;
    }
}
