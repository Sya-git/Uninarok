using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>One cause of Hercules' <c>enum useskill_fail_cause</c> (clif.h): its number and its name without the <c>USESKILL_FAIL_</c> prefix.</summary>
    public sealed class RoUseSkillFailCause
    {
        public RoUseSkillFailCause(int number, string name)
        {
            Number = number;
            Name = name ?? string.Empty;
        }

        public int Number { get; }

        /// <summary>The name after <c>USESKILL_FAIL_</c> (<c>SP_INSUFFICIENT</c>); empty for the bare <c>USESKILL_FAIL</c>.</summary>
        public string Name { get; }

        /// <summary>The enum constant as written in clif.h (<c>USESKILL_FAIL_SP_INSUFFICIENT</c>).</summary>
        public string FullName { get { return Name.Length == 0 ? "USESKILL_FAIL" : "USESKILL_FAIL_" + Name; } }

        /// <summary>The client message key of the same name (<c>MSI_USESKILL_FAIL_SP_INSUFFICIENT</c>).</summary>
        public string MsiKey { get { return "MSI_" + FullName; } }
    }

    /// <summary>Reads the cause list of <c>enum useskill_fail_cause</c> from the text of Hercules <c>src/map/clif.h</c> (PLAN-0014 4.3, FR-6).</summary>
    public static class RoClifFailCauses
    {
        static readonly Regex BlockComment = new Regex(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled);
        static readonly Regex LineComment = new Regex(@"//[^\r\n]*", RegexOptions.Compiled);
        static readonly Regex EnumHead = new Regex(@"\benum\s+useskill_fail_cause\s*\{", RegexOptions.Compiled);
        static readonly Regex Entry = new Regex(@"^(USESKILL_FAIL(?:_([A-Za-z0-9_]+))?)\s*(?:=\s*(-?\d+))?$", RegexOptions.Compiled);

        /// <summary>False with a reason when the enum is not found or has no cause; commented-out constants are skipped.</summary>
        public static bool TryRead(string clifHText, out IReadOnlyList<RoUseSkillFailCause> causes, out string reason)
        {
            causes = null;
            if (string.IsNullOrEmpty(clifHText))
            {
                reason = "clif.h is empty";
                return false;
            }
            string text = LineComment.Replace(BlockComment.Replace(clifHText, " "), string.Empty);
            Match head = EnumHead.Match(text);
            if (!head.Success)
            {
                reason = "no 'enum useskill_fail_cause' in clif.h";
                return false;
            }
            int start = head.Index + head.Length;
            int end = text.IndexOf('}', start);
            if (end < 0)
            {
                reason = "the enum useskill_fail_cause is not closed";
                return false;
            }

            var list = new List<RoUseSkillFailCause>();
            int next = 0;
            foreach (string raw in text.Substring(start, end - start).Split(','))
            {
                string item = raw.Trim();
                if (item.Length == 0) continue;
                Match m = Entry.Match(item);
                if (!m.Success) continue;
                int number = next;
                if (m.Groups[3].Success && !int.TryParse(m.Groups[3].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number))
                    continue;
                list.Add(new RoUseSkillFailCause(number, m.Groups[2].Success ? m.Groups[2].Value : string.Empty));
                next = number + 1;
            }
            if (list.Count == 0)
            {
                reason = "the enum useskill_fail_cause has no USESKILL_FAIL constant";
                return false;
            }
            causes = list;
            reason = null;
            return true;
        }
    }
}
