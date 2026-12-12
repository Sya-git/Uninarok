using System;

namespace Uninarok.SkillData
{
    // SPEC-0019 FR-10, plano 4.10. Consulta das linhas de descrição pelo id da skill; sem dado, tudo vazio.
    public sealed class SkillDescriptions
    {
        readonly SkillDescriptionAsset _asset;

        public SkillDescriptions(SkillDescriptionAsset asset)
        {
            _asset = asset;
        }

        /// <summary>As linhas da skill (sem o título), em ordem; vazio para skill sem entrada, sem linhas ou sem asset. Sem alocação.</summary>
        public ArraySegment<string> LinesOf(int skillId)
        {
            var a = _asset;
            if (a == null || a.SkillIds == null || a.Lines == null || a.FirstLine == null || a.LineCount == null) return default;
            int index = Array.BinarySearch(a.SkillIds, skillId);
            if (index < 0 || index >= a.FirstLine.Length || index >= a.LineCount.Length) return default;
            int first = a.FirstLine[index], count = a.LineCount[index];
            if (count <= 0 || first < 0 || first + count > a.Lines.Length) return default;
            return new ArraySegment<string>(a.Lines, first, count);
        }
    }
}
