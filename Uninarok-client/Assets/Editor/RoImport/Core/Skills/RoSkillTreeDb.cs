using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>Uma skill de um job em <c>skill_tree.conf</c>: nível máximo e pré-requisitos (por nome, SPEC-0019 4.1).</summary>
    public sealed class RoServerTreeSkill
    {
        public string Job;
        public string Skill;
        public int MaxLevel;
        public (string Skill, int Level)[] Needs = Array.Empty<(string Skill, int Level)>();
    }

    /// <summary>
    /// O <c>skill_tree.conf</c> do servidor (Hercules <c>db/re/skill_tree.conf</c>), só para a listagem de conferência
    /// (SPEC-0019 4.1, D9). Lido como o <see cref="RoSkillDb"/>: comentários removidos, depois uma regex por linha. Cada job lista
    /// as suas skills em <c>skills: { ... }</c>, na forma curta (<c>NOME: MaxLevel</c>) ou em bloco (<c>MaxLevel</c> e os
    /// pré-requisitos <c>NOME: nível</c>). O <c>inherit</c> não é aplicado: cada entrada é a do próprio job.
    /// </summary>
    public sealed class RoSkillTreeDb
    {
        static readonly Regex JobOpen = new Regex(@"^\s*([A-Za-z_][A-Za-z0-9_]*):\s*\{\s*$", RegexOptions.Compiled);
        static readonly Regex SkillsOpen = new Regex(@"^\s*skills:\s*\{\s*$", RegexOptions.Compiled);
        static readonly Regex ShortSkill = new Regex(@"^\s*([A-Za-z_][A-Za-z0-9_]*):\s*(\d+)\s*$", RegexOptions.Compiled);
        static readonly Regex BlockOpen = new Regex(@"^\s*([A-Za-z_][A-Za-z0-9_]*):\s*\{\s*$", RegexOptions.Compiled);
        static readonly Regex Close = new Regex(@"^\s*\}\s*$", RegexOptions.Compiled);

        RoSkillTreeDb(List<RoServerTreeSkill> skills)
        {
            Skills = skills;
        }

        public IReadOnlyList<RoServerTreeSkill> Skills { get; }

        /// <summary>Lê o arquivo; arquivo ausente é false com um motivo (o aviso SourceMissing é do importador).</summary>
        public static bool TryReadFile(string path, out RoSkillTreeDb db, out string reason)
        {
            db = null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                reason = "file not found: " + path;
                return false;
            }
            return TryRead(File.ReadAllText(path, Encoding.UTF8), out db, out reason);
        }

        /// <summary>Lê o texto de um skill_tree.conf. False com um motivo quando nenhuma skill é achada; nunca lança por dado ruim.</summary>
        public static bool TryRead(string text, out RoSkillTreeDb db, out string reason)
        {
            db = null;
            if (string.IsNullOrEmpty(text))
            {
                reason = "the skill tree is empty";
                return false;
            }

            var skills = new List<RoServerTreeSkill>();
            string job = null;
            RoServerTreeSkill current = null;
            var needs = new List<(string Skill, int Level)>();
            // 0 fora de job; 1 dentro do job; 2 dentro de skills; 3 dentro do bloco de uma skill.
            int depth = 0;

            foreach (string line in StripComments(text).Split('\n'))
            {
                Match m;
                switch (depth)
                {
                    case 0:
                        if ((m = JobOpen.Match(line)).Success) { job = m.Groups[1].Value; depth = 1; }
                        break;
                    case 1:
                        if (SkillsOpen.IsMatch(line)) depth = 2;
                        else if (Close.IsMatch(line)) depth = 0;
                        break;
                    case 2:
                        if ((m = ShortSkill.Match(line)).Success)
                        {
                            if (TryNumber(m.Groups[2].Value, out int max))
                                skills.Add(new RoServerTreeSkill { Job = job, Skill = m.Groups[1].Value, MaxLevel = max });
                        }
                        else if ((m = BlockOpen.Match(line)).Success)
                        {
                            current = new RoServerTreeSkill { Job = job, Skill = m.Groups[1].Value };
                            needs.Clear();
                            depth = 3;
                        }
                        else if (Close.IsMatch(line)) depth = 1;
                        break;
                    default:
                        if (Close.IsMatch(line))
                        {
                            current.Needs = needs.ToArray();
                            skills.Add(current);
                            current = null;
                            depth = 2;
                        }
                        else if ((m = ShortSkill.Match(line)).Success && TryNumber(m.Groups[2].Value, out int level))
                        {
                            if (m.Groups[1].Value == "MaxLevel") current.MaxLevel = level;
                            else needs.Add((m.Groups[1].Value, level));
                        }
                        break;
                }
            }

            if (skills.Count == 0)
            {
                reason = "no skill entry was found";
                return false;
            }
            db = new RoSkillTreeDb(skills);
            reason = null;
            return true;
        }

        static bool TryNumber(string s, out int value)
        {
            return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        // O texto sem comentários (/* */ e //), mantendo as quebras de linha.
        static string StripComments(string text)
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
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }
    }
}
