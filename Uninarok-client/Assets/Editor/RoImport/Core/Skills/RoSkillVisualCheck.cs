using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Uninarok.SkillData;
using UnityEngine;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>Uma linha da lista de conferência visual.</summary>
    public sealed class RoVisualCheckRow
    {
        public int Id;
        public string IdName, NameEnUs, NamePtBr, Job, Effects, Result, Note;
    }

    /// <summary>O resultado da mescla: com <see cref="Ok"/> falso, <see cref="Text"/> é null e nada deve ser escrito.</summary>
    public sealed class RoVisualCheckFile
    {
        public bool Ok;
        public string Text;

        /// <summary>Cada skill da lista que não está <c>aprovada</c>, com resultado e observação, na ordem da tabela.</summary>
        public IReadOnlyList<string> NotApproved;

        /// <summary>
        /// Com <see cref="Ok"/> falso, as linhas recusadas; com <see cref="Ok"/> verdadeiro, as reprovadas ou fora do escopo
        /// sem observação.
        /// </summary>
        public IReadOnlyList<string> Problems;
    }

    /// <summary>SPEC-0014 §5, conferência visual pelo owner (PLAN-0014 4.11, D25, D26).</summary>
    public static class RoSkillVisualCheck
    {
        const string NotChecked = "não conferida", Approved = "aprovada", Rejected = "reprovada", NoGif = "sem GIF",
                     OutOfScope = "fora do escopo";
        const string NoEffects = "sem efeito", PerBlow = "PorGolpe";
        const string ListTitle = "## Lista", OutTitle = "## Fora da lista atual";
        const int Columns = 8;

        static readonly string[] Results = { NotChecked, Approved, Rejected, NoGif, OutOfScope };

        /// <summary>
        /// As skills ativas dos jobs cobertos, uma vez cada e sem as <c>NPC_*</c>, pelo primeiro job coberto que a lista
        /// (ordem de <c>covered-jobs/</c>) e depois pelo id. Uma skill que o db do servidor não tem entra e é citada num aviso.
        /// </summary>
        public static IReadOnlyList<RoVisualCheckRow> Rows(RoSkillDataResult data, RoSkillDb server)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (server == null) throw new ArgumentNullException(nameof(server));

            var active = new Dictionary<int, bool>();
            foreach (RoServerSkill skill in server.Skills)
                if (!active.ContainsKey(skill.Id)) active[skill.Id] = skill.Active;
            var records = data.Skills.ToDictionary(s => s.Id);
            var effects = data.SkillEffectRows.ToDictionary(r => r.SkillId);

            // Sem a linha de origem (dados montados à mão), o job fica no fim, por id.
            var jobs = data.Jobs.Where(j => j.Covered)
                .Select(j => (Job: j, At: data.Provenance.ForCoveredJob(j.Job)))
                .OrderBy(j => j.At == null)
                .ThenBy(j => j.At?.File, StringComparer.Ordinal)
                .ThenBy(j => j.At?.Line ?? 0)
                .ThenBy(j => j.Job.Job);

            var rows = new List<RoVisualCheckRow>();
            var seen = new HashSet<int>();
            var unknown = new List<string>();
            foreach (var (job, _) in jobs)
            {
                foreach (int id in data.SkillIdsByJob.Skip(job.FirstSkill).Take(job.SkillCount).OrderBy(i => i))
                {
                    if (!seen.Add(id)) continue;
                    bool listed = records.TryGetValue(id, out SkillRecord record);
                    string idName = listed ? record.IdName : "SKILL_" + Num(id);
                    if (idName.StartsWith("NPC_", StringComparison.Ordinal)) continue;
                    if (!active.TryGetValue(id, out bool isActive)) unknown.Add(Num(id) + " " + idName);
                    else if (!isActive) continue;

                    rows.Add(new RoVisualCheckRow
                    {
                        Id = id,
                        IdName = idName,
                        NameEnUs = listed ? record.Names[(int)SkillLanguage.EnUs] : "",
                        NamePtBr = listed ? record.Names[(int)SkillLanguage.PtBr] : "",
                        Job = job.Name,
                        Effects = effects.TryGetValue(id, out SkillEffectRow row) ? EffectsOf(data, row) : NoEffects,
                        Result = NotChecked,
                        Note = "",
                    });
                }
            }

            if (unknown.Count > 0)
                Debug.LogWarning("Conferência visual: skills cobertas que o db do servidor não tem (incluídas na lista): " +
                                 string.Join(", ", unknown));
            return rows;
        }

        // Os ids por papel, na ordem dos papéis; um nome sem id aparece como foi escrito. Depois, o efeito por golpe que a
        // regra dá à skill, como a timeline o escolhe (a exceção da skill vence o padrão; -1 = nada).
        static string EffectsOf(RoSkillDataResult data, SkillEffectRow row)
        {
            var roles = data.SkillEffectRefs.Skip(row.FirstRef).Take(row.RefCount)
                .GroupBy(r => r.Role)
                .OrderBy(g => g.Key)
                .Select(g => RoleName(g.Key) + " " + string.Join(", ", g.Select(r => r.EffectId >= 0 ? Num(r.EffectId) : r.Given).Distinct()))
                .ToArray();
            string effects = row.NoEffect || roles.Length == 0 ? NoEffects : string.Join("; ", roles);
            int perBlow = PerBlowEffect(data.PerBlow, row.SkillId);
            return perBlow >= 0 ? effects + "; " + PerBlow + " " + Num(perBlow) : effects;
        }

        // Os papéis novos (SPEC-0014 D44, D45, D50) saem em português na lista; os outros, pelo nome do enum, como sempre.
        static string RoleName(SkillEffectRole role)
        {
            switch (role)
            {
                case SkillEffectRole.FirstHit: return "PrimeiroGolpe";
                case SkillEffectRole.Interrupted: return "Interrompido";
                case SkillEffectRole.Struck: return "GolpeRecebido";
                default: return role.ToString();
            }
        }

        static int PerBlowEffect(PerBlowRule rule, int skillId)
        {
            if (rule.ExceptSkills != null)
                for (int i = 0; i < rule.ExceptSkills.Length; i++)
                    if (rule.ExceptSkills[i] == skillId)
                        return rule.ExceptEffects != null && i < rule.ExceptEffects.Length ? rule.ExceptEffects[i] : -1;
            return rule.DefaultEffect;
        }

        /// <summary>
        /// Escreve o arquivo a partir das linhas atuais, preservando por id o <c>Resultado</c> e a <c>Observação</c> de
        /// <paramref name="existingText"/> (null na primeira vez). A mesma entrada dá o mesmo texto.
        /// </summary>
        public static RoVisualCheckFile Merge(IReadOnlyList<RoVisualCheckRow> rows, string existingText)
        {
            if (rows == null) throw new ArgumentNullException(nameof(rows));

            var problems = new List<string>();
            Dictionary<int, RoVisualCheckRow> old = Parse(existingText, problems);
            if (problems.Count > 0)
                return new RoVisualCheckFile { Ok = false, NotApproved = Array.Empty<string>(), Problems = problems };

            var current = new List<RoVisualCheckRow>(rows.Count);
            foreach (RoVisualCheckRow row in rows)
            {
                bool kept = old.TryGetValue(row.Id, out RoVisualCheckRow previous);
                current.Add(new RoVisualCheckRow
                {
                    Id = row.Id,
                    IdName = row.IdName,
                    NameEnUs = row.NameEnUs,
                    NamePtBr = row.NamePtBr,
                    Job = row.Job,
                    Effects = row.Effects,
                    Result = kept ? previous.Result : row.Result,
                    Note = kept ? previous.Note : row.Note,
                });
                old.Remove(row.Id);
            }

            // O que sobrou saiu da lista; só as linhas anotadas são guardadas.
            var gone = old.Values.Where(r => r.Result != NotChecked || r.Note.Length > 0).OrderBy(r => r.Id).ToList();

            var notApproved = new List<string>();
            foreach (RoVisualCheckRow row in current)
            {
                if (row.Result != Approved) notApproved.Add(Describe(row));
                if ((row.Result == Rejected || row.Result == OutOfScope) && string.IsNullOrEmpty(row.Note))
                    problems.Add(Describe(row) + " sem observação");
            }

            return new RoVisualCheckFile { Ok = true, Text = Write(current, gone), NotApproved = notApproved, Problems = problems };
        }

        static string Describe(RoVisualCheckRow row)
        {
            string name = string.IsNullOrEmpty(row.NameEnUs) ? "" : " (" + row.NameEnUs + ")";
            string note = string.IsNullOrEmpty(row.Note) ? "" : ": " + row.Note;
            return Num(row.Id) + " " + row.IdName + name + " [" + row.Result + "]" + note;
        }

        // ---- leitura ------------------------------------------------------------------------------------------------

        // Tudo antes da primeira linha de tabela é o cabeçalho, refeito a cada vez. Dali em diante só cabem linhas de tabela,
        // linhas em branco e títulos: qualquer outra coisa pode ser uma anotação que a escrita perderia.
        static Dictionary<int, RoVisualCheckRow> Parse(string text, List<string> problems)
        {
            var rows = new Dictionary<int, RoVisualCheckRow>();
            if (string.IsNullOrWhiteSpace(text)) return rows;

            string[] lines = text.TrimStart('﻿').Split('\n');
            bool inTables = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                bool isTable = line.StartsWith("|", StringComparison.Ordinal);
                inTables |= isTable;
                if (!inTables || line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;

                List<string> cells = isTable ? Cells(line) : null;
                if (cells == null || cells.Count != Columns)
                {
                    Refuse(problems, i, "linha de tabela malformada", line);
                    continue;
                }
                if (cells[0] == "Id" || cells.All(c => c.Length > 0 && c.Trim('-', ':').Length == 0)) continue;

                if (!int.TryParse(cells[0], NumberStyles.None, CultureInfo.InvariantCulture, out int id))
                    Refuse(problems, i, "id inválido", line);
                else if (!Results.Contains(cells[6]))
                    Refuse(problems, i, "resultado desconhecido", line);
                else if (rows.ContainsKey(id))
                    Refuse(problems, i, "id repetido", line);
                else
                    rows.Add(id, new RoVisualCheckRow
                    {
                        Id = id,
                        IdName = cells[1],
                        NameEnUs = cells[2],
                        NamePtBr = cells[3],
                        Job = cells[4],
                        Effects = cells[5],
                        Result = cells[6],
                        Note = cells[7],
                    });
            }

            if (!inTables) problems.Add("o arquivo existente não tem a tabela da lista");
            return rows;
        }

        static void Refuse(List<string> problems, int index, string reason, string line)
        {
            problems.Add("linha " + Num(index + 1) + ": " + reason + ": " + line);
        }

        // As células entre as barras, com `\|` de volta a `|`; null quando a linha não termina numa barra.
        static List<string> Cells(string line)
        {
            var cells = new List<string>();
            var cell = new StringBuilder();
            for (int i = 1; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\\' && i + 1 < line.Length && line[i + 1] == '|')
                {
                    cell.Append('|');
                    i++;
                }
                else if (c == '|')
                {
                    cells.Add(cell.ToString().Trim());
                    cell.Length = 0;
                }
                else cell.Append(c);
            }
            return cell.Length == 0 ? cells : null;
        }

        // ---- escrita ------------------------------------------------------------------------------------------------

        static string Write(List<RoVisualCheckRow> current, List<RoVisualCheckRow> gone)
        {
            var text = new StringBuilder();
            text.Append("# Conferência visual das skills (SPEC-0014)\n\n");
            text.Append("Compare cada skill em jogo com o GIF dela na cópia local, `gifs/<IdName>.gif` (vindo do browiki; a origem de cada um está em `gifs/index.csv`), e preencha `Resultado` e `Observação`. ");
            text.Append("Só essas duas colunas são editadas à mão; as outras são refeitas pelo comando ");
            text.Append("`Tools/Ragnarok/Skills/Update Visual Check List`. Uma barra vertical na observação se escreve `\\|`.\n\n");
            text.Append("Em `Efeitos`, `").Append(PerBlow).Append(" <id>` é o efeito por golpe que a regra dá à skill; o `")
                .Append(PerBlow).Append("` só toca se a skill causar dano.\n\n");
            text.Append("Valores aceitos em `Resultado`:\n\n");
            text.Append("- `").Append(NotChecked).Append("`: ainda não comparada\n");
            text.Append("- `").Append(Approved).Append("`: o visual confere\n");
            text.Append("- `").Append(Rejected).Append("`: a observação diz o que difere\n");
            text.Append("- `").Append(NoGif).Append("`: a skill não tem página ou GIF\n");
            text.Append("- `").Append(OutOfScope).Append("`: pertence a outra spec ou ao BACKLOG; a observação diz o motivo. ");
            text.Append("Com só parte do visual fora, o resto é conferido e dá o resultado, e a observação diz qual parte ficou fora\n\n");

            text.Append("Contagens (skills na lista: ").Append(Num(current.Count)).Append("):\n\n");
            foreach (string result in Results)
                text.Append("- ").Append(result).Append(": ").Append(Num(current.Count(r => r.Result == result))).Append('\n');

            WriteTable(text, ListTitle, current);
            if (gone.Count > 0) WriteTable(text, OutTitle, gone);
            return text.ToString();
        }

        static void WriteTable(StringBuilder text, string title, List<RoVisualCheckRow> rows)
        {
            text.Append('\n').Append(title).Append("\n\n");
            text.Append("| Id | IdName | Nome (en-US) | Nome (pt-BR) | Job | Efeitos | Resultado | Observação |\n");
            text.Append("|---|---|---|---|---|---|---|---|\n");
            foreach (RoVisualCheckRow row in rows)
            {
                text.Append('|');
                foreach (string cell in new[] { Num(row.Id), row.IdName, row.NameEnUs, row.NamePtBr, row.Job, row.Effects, row.Result, row.Note })
                    text.Append(' ').Append((cell ?? "").Replace("|", "\\|")).Append(" |");
                text.Append('\n');
            }
        }

        static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
