using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>One skill of the server's skill_db.conf: its id, its name, the three SkillInfo flags the importer needs (FR-2, FR-9)
    /// and whether it is active (spec §5).</summary>
    public sealed class RoServerSkill
    {
        public RoServerSkill(int id, string name, bool guild, bool freeCastNormal, bool freeCastReduced, bool active = false)
        {
            Id = id;
            Name = name;
            Guild = guild;
            FreeCastNormal = freeCastNormal;
            FreeCastReduced = freeCastReduced;
            Active = active;
        }

        public int Id { get; }
        public string Name { get; }
        public bool Guild { get; }
        public bool FreeCastNormal { get; }
        public bool FreeCastReduced { get; }
        /// <summary>Ativa (PLAN-0014 D25): o SkillType tem Enemy, Place, Self ou Friend verdadeiro.</summary>
        public bool Active { get; }

        // SPEC-0019 4.1 e 4.10: valores por nível do skill_db.conf; vazio sem o campo. Stub da T1.1: lidos na T1.5.
        public int[] SpCost { get; internal set; } = Array.Empty<int>();
        public int[] CastTime { get; internal set; } = Array.Empty<int>();
        public int[] FixedCastTime { get; internal set; } = Array.Empty<int>();
        public int[] AfterCastActDelay { get; internal set; } = Array.Empty<int>();
        public int[] CoolDown { get; internal set; } = Array.Empty<int>();
    }

    /// <summary>
    /// The skills of the server's skill database (Hercules <c>db/re/skill_db.conf</c>, PLAN-0014 D9), a libconfig file read like
    /// <c>RoItemDb</c>: comments and scripts are removed, then one regex per line. Only <c>Id</c>, <c>Name</c> and the booleans
    /// <c>Guild</c>, <c>FreeCastNormal</c>, <c>FreeCastReduced</c> inside the <c>SkillInfo: { ... }</c> block are read, plus the
    /// targets <c>Enemy</c>, <c>Place</c>, <c>Self</c>, <c>Friend</c> inside the <c>SkillType: { ... }</c> block (D25).
    /// </summary>
    public sealed class RoSkillDb
    {
        static readonly Regex IdLine = new Regex(@"^\s*Id:\s*(\d+)\s*$", RegexOptions.Compiled);
        static readonly Regex NameLine = new Regex(@"^\s*Name:\s*""([^""]*)""", RegexOptions.Compiled);
        static readonly Regex InfoOpen = new Regex(@"^\s*SkillInfo:\s*\{", RegexOptions.Compiled);
        static readonly Regex FlagLine = new Regex(@"^\s*(Guild|FreeCastNormal|FreeCastReduced):\s*(true|false)\b", RegexOptions.Compiled);
        static readonly Regex TypeOpen = new Regex(@"^\s*SkillType:\s*\{", RegexOptions.Compiled);
        static readonly Regex ActiveTypeLine = new Regex(@"^\s*(Enemy|Place|Self|Friend):\s*true\b", RegexOptions.Compiled);

        RoSkillDb(List<RoServerSkill> skills)
        {
            Skills = skills;
        }

        public IReadOnlyList<RoServerSkill> Skills { get; }

        /// <summary>Reads the file; a missing file is false with a reason (the SourceMissing warning belongs to the importer).</summary>
        public static bool TryReadFile(string path, out RoSkillDb db, out string reason)
        {
            db = null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                reason = "file not found: " + path;
                return false;
            }
            return TryRead(File.ReadAllText(path, Encoding.UTF8), out db, out reason);
        }

        /// <summary>Reads the text of a skill_db.conf. False with a reason when no skill is found; never throws for bad data.</summary>
        public static bool TryRead(string text, out RoSkillDb db, out string reason)
        {
            db = null;
            if (string.IsNullOrEmpty(text))
            {
                reason = "the skill database is empty";
                return false;
            }
            var skills = new List<RoServerSkill>();
            int id = -1;
            string name = null;
            bool guild = false, freeNormal = false, freeReduced = false;
            int infoDepth = 0;
            bool active = false, inType = false;

            void Flush()
            {
                if (id >= 0) skills.Add(new RoServerSkill(id, name ?? string.Empty, guild, freeNormal, freeReduced, active));
            }

            foreach (string line in Lines(text))
            {
                var m = IdLine.Match(line);
                if (m.Success)
                {
                    Flush();
                    id = int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int v) ? v : -1;
                    name = null;
                    guild = freeNormal = freeReduced = false;
                    infoDepth = 0;
                    active = inType = false;
                    continue;
                }
                if (id < 0) continue;

                if (infoDepth > 0)
                {
                    if ((m = FlagLine.Match(line)).Success)
                    {
                        bool on = m.Groups[2].Value == "true";
                        switch (m.Groups[1].Value)
                        {
                            case "Guild": guild = on; break;
                            case "FreeCastNormal": freeNormal = on; break;
                            default: freeReduced = on; break;
                        }
                    }
                    if (line.IndexOf('{') >= 0) infoDepth++;
                    if (line.IndexOf('}') >= 0) infoDepth--;
                    continue;
                }
                if (inType)
                {
                    if (ActiveTypeLine.IsMatch(line)) active = true;
                    if (line.IndexOf('}') >= 0) inType = false;
                    continue;
                }
                if (TypeOpen.IsMatch(line))
                {
                    inType = line.IndexOf('}') < 0;
                    continue;
                }
                if (InfoOpen.IsMatch(line))
                {
                    // A one-line block (SkillInfo: { }) opens and closes on the same line.
                    infoDepth = line.IndexOf('}') >= 0 ? 0 : 1;
                    continue;
                }
                if (name == null && (m = NameLine.Match(line)).Success) name = m.Groups[1].Value;
            }
            Flush();

            if (skills.Count == 0)
            {
                reason = "no skill entry (Id: …) was found";
                return false;
            }
            db = new RoSkillDb(skills);
            reason = null;
            return true;
        }

        // The lines of the file outside comments and scripts (<" … ">), which may hold anything.
        static IEnumerable<string> Lines(string text)
        {
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
                {
                    int end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    i = end < 0 ? text.Length : end + 2;
                    continue;
                }
                if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
                {
                    int end = text.IndexOf('\n', i);
                    i = end < 0 ? text.Length : end;
                    continue;
                }
                if (c == '<' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    int end = text.IndexOf("\">", i + 2, StringComparison.Ordinal);
                    i = end < 0 ? text.Length : end + 2;
                    continue;
                }
                if (c == '"')
                {
                    int end = text.IndexOf('"', i + 1);
                    if (end < 0) end = text.Length - 1;
                    sb.Append(text, i, end - i + 1);
                    i = end + 1;
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString().Split('\n');
        }
    }
}
