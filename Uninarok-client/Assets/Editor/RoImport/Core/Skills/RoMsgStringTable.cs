using System;
using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Reader for msgstringtable_ml.csv text (FR-6). Every cell, key included, is base64 of UTF-8.
    /// Columns: 0 key, 1 Ko, 2 EnUs, 7 PtBr, 9 EsEs. Keeps only keys starting with MSI_USESKILL_FAIL or MSI_SKILL_FAIL. Stub: implemented by T2.2.
    /// </summary>
    public static class RoMsgStringTable
    {
        public static bool TryRead(string text, RoSkillDecodeLog log, out IReadOnlyList<RoMessageRow> rows, out string reason)
            => throw new NotImplementedException();
    }
}
