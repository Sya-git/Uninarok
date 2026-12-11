using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Uninarok.Audio;
using Uninarok.RoImport.Core.Effects;
using UnityEngine;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Merges the decoded client tables, the server db and the authored CSVs into the content of the six skill assets
    /// (PLAN-0014 4.5): the catalog, the job table, the flags, the motions, the effect table with its cues, the skill-to-effect
    /// rows, the globals, the coverage, the refusal messages and the constants (FR-2 to FR-8). Authored values win over decoded
    /// ones by key; a decoded value that differs is listed as a conflict on every run (D3) and never written back. Pure: no
    /// Unity API besides <see cref="Color32"/> and the cue objects the sound lookup hands back.
    /// </summary>
    public sealed class RoSkillDataBuilder
    {
        const string SectionAuthored = RoSkillDataReport.SectionAuthored;
        const string SectionImport = RoSkillDataReport.SectionImport;
        const string SectionCatalog = RoSkillDataReport.SectionCatalog;
        const string SectionJobs = RoSkillDataReport.SectionJobs;
        const string SectionMotions = RoSkillDataReport.SectionMotions;
        const string SectionActorStates = RoSkillDataReport.SectionActorStates;
        const string SectionRefusals = RoSkillDataReport.SectionRefusals;
        const string SectionConstants = RoSkillDataReport.SectionConstants;
        const string SectionEffectNames = RoSkillDataReport.SectionEffectNames;
        const string SectionEffectDuplicates = RoSkillDataReport.SectionEffectDuplicates;
        const string SectionEffectPaths = RoSkillDataReport.SectionEffectPaths;
        const string SectionWavs = RoSkillDataReport.SectionWavs;
        const string SectionEffectIds = RoSkillDataReport.SectionEffectIds;
        const string SectionFamilies = RoSkillDataReport.SectionFamilies;
        const string SectionUnresolved = RoSkillDataReport.SectionUnresolved;
        const string SectionSkillEffects = RoSkillDataReport.SectionSkillEffects;
        const string SectionGlobals = RoSkillDataReport.SectionGlobals;
        const string SectionCoverage = RoSkillDataReport.SectionCoverage;
        const string SectionSp = RoSkillDataReport.SectionSp;
        const string SectionNeeds = RoSkillDataReport.SectionNeeds;

        // `length` é dado em ticks do rustnarok.
        const int MsPerTick = 16;
        // No effects.txt, `cast 12` é a aura pelo elemento e `caster 16` é o padrão por golpe (PLAN-0014 4.8).
        const int ElementCastAura = 12, DefaultCasterEffect = 16;

        static readonly CasterKind[] Casters = { CasterKind.Player, CasterKind.Doram, CasterKind.Monster };

        readonly RoSkillClientTables _client;
        readonly IReadOnlyList<RoMessageRow> _messages;
        readonly RoSkillDb _server;
        readonly RoSkillTreeDb _tree;
        readonly RoSkillAuthored _authored;
        readonly IReadOnlyList<RoUseSkillFailCause> _causes;
        readonly ISoundLookup _sounds;
        readonly Func<string, bool> _effectKeyExists;
        readonly RoEffectsTxt _imported;
        readonly RoHerculesUnitTypes _units;
        readonly Func<string, bool> _familyExists;
        readonly RoSkillDataResult _result = new RoSkillDataResult();
        readonly RoSkillDataReport _report;

        // EF_* name -> id: the client's EFID names with the authored names over them; effect ids that have an entry.
        readonly Dictionary<string, int> _effectIds = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly HashSet<int> _entryIds = new HashSet<int>();
        // Every wav is resolved once (SoundKey rules), null when the catalog has no cue for it.
        readonly Dictionary<string, SoundCue> _cueByWav = new Dictionary<string, SoundCue>(SoundKey.Comparer);
        readonly HashSet<int> _skillsWithRow = new HashSet<int>();
        readonly HashSet<int> _unknownSourceSkills = new HashSet<int>();
        // Para a seção de importação: ids com linha autorada, linhas de relação que geraram algo e refs por origem.
        readonly HashSet<int> _authoredEffectIds = new HashSet<int>();
        readonly HashSet<int> _usedLines = new HashSet<int>();
        readonly int[] _refsBySource = new int[Enum.GetValues(typeof(DataSource)).Length];

        readonly Dictionary<int, SkillRecord> _records = new Dictionary<int, SkillRecord>();
        readonly Dictionary<string, int> _idByName = new Dictionary<string, int>(StringComparer.Ordinal);
        List<int> _sortedIds;

        RoSkillDataBuilder(RoSkillClientTables client, IReadOnlyList<RoMessageRow> messages, RoSkillDb server,
                           RoSkillAuthored authored, IReadOnlyList<RoUseSkillFailCause> causes,
                           ISoundLookup sounds, Func<string, bool> effectKeyExists, RoEffectsTxt imported,
                           RoHerculesUnitTypes units, Func<string, bool> familyExists, RoSkillTreeDb tree)
        {
            _client = client;
            _tree = tree;
            _messages = messages ?? Array.Empty<RoMessageRow>();
            _server = server;
            _authored = authored;
            _causes = causes ?? Array.Empty<RoUseSkillFailCause>();
            _sounds = sounds;
            _effectKeyExists = effectKeyExists;
            _imported = imported;
            _units = units;
            _familyExists = familyExists;
            _result.HasImported = imported != null;
            _report = _result.Report;
        }

        /// <summary>
        /// Builds the content of the assets. <paramref name="sounds"/> resolves the wav names to cues (null: no wav is checked and
        /// no cue is stored); <paramref name="effectKeyExists"/> tells whether a normalised SPEC-0012 key has an asset (null: no
        /// path is checked); <paramref name="causes"/> is the list of <c>enum useskill_fail_cause</c>
        /// (<see cref="RoClifFailCauses"/>), null when clif.h is not available.
        /// <paramref name="imported"/> é o <c>effects.txt</c> (FR-11), null sem a fonte (D16); <paramref name="units"/> e
        /// <paramref name="familyExists"/> são os tipos de unidade do Hercules e o registro de famílias de procedurais
        /// (PLAN-0014 4.5), ambos opcionais.
        /// </summary>
        public static RoSkillDataResult Build(RoSkillClientTables client, IReadOnlyList<RoMessageRow> messages, RoSkillDb server,
                                              RoSkillAuthored authored, ISoundLookup sounds, Func<string, bool> effectKeyExists,
                                              IReadOnlyList<RoUseSkillFailCause> causes = null,
                                              RoEffectsTxt imported = null,
                                              RoHerculesUnitTypes units = null,
                                              Func<string, bool> familyExists = null,
                                              RoSkillTreeDb tree = null)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (authored == null) throw new ArgumentNullException(nameof(authored));
            var builder = new RoSkillDataBuilder(client, messages, server, authored, causes, sounds, effectKeyExists, imported, units, familyExists, tree);
            builder.Run();
            return builder._result;
        }

        void Run()
        {
            foreach (RoSkillCsvIssue issue in _authored.Issues) _report.AddProblem(SectionAuthored, issue.ToString());

            BuildCatalog();
            BuildDescriptions();
            BuildJobs();
            ListNeedDifferences();
            BuildMotions();
            BuildEffects();
            BuildSkillEffects();
            BuildGlobals();
            BuildFamilies();
            BuildImportReport();
            BuildCoverage();
            BuildMessages();
            BuildConstants();
            Count();
        }

        void Count()
        {
            int check = 0;
            foreach (var s in _result.Skills) if (s.HideToCheck) check++;
            foreach (var m in _result.MotionRows) if (m.Motion.ToCheck) check++;
            foreach (var m in _result.MotionDefaults) if (m.ToCheck) check++;
            foreach (var m in _result.Messages) if (m.ToCheck) check++;
            foreach (var c in _result.Constants) if (c.ToCheck) check++;
            foreach (var e in _result.Effects) if (e.ToCheck) check++;
            foreach (var r in _result.SkillEffectRows) if (r.ToCheck) check++;
            foreach (var g in _authored.Globals) if (g.ToCheck) check++;
            _report.ToCheckRows = check;
            _report.SkillCount = _result.Skills.Length;
            _report.JobCount = _result.Jobs.Length;
            _report.MotionRowCount = _result.MotionRows.Length;
            _report.MessageCount = _result.Messages.Length;
            _report.ConstantCount = _result.Constants.Length;
            _report.EffectCount = _result.Effects.Length;
            _report.SkillEffectRowCount = _result.SkillEffectRows.Length;
        }

        // SPEC-0019 4.10: as descrições do cliente, em arrays paralelos por id crescente (o asset SkillDescriptions).
        void BuildDescriptions()
        {
            var ids = new List<int>();
            var first = new List<int>();
            var count = new List<int>();
            var lines = new List<string>();
            foreach (var kv in _client.Descriptions.OrderBy(k => k.Key))
            {
                ids.Add(kv.Key);
                first.Add(lines.Count);
                count.Add(kv.Value.Length);
                lines.AddRange(kv.Value);
            }
            _result.DescriptionSkillIds = ids.ToArray();
            _result.DescriptionFirstLine = first.ToArray();
            _result.DescriptionLineCount = count.ToArray();
            _result.DescriptionLines = lines.ToArray();
        }

        // ---- catalog and flags (FR-2) -------------------------------------------------------------------------------

        void BuildCatalog()
        {
            var serverById = new Dictionary<int, RoServerSkill>();
            if (_server != null)
                foreach (var s in _server.Skills)
                    if (!serverById.ContainsKey(s.Id)) serverById[s.Id] = s;

            foreach (int id in _client.Skid.SkillIds.OrderBy(i => i))
            {
                var constants = _client.Skid.ConstantsOf(id);
                string name = constants.Count > 0 ? constants[0] : "SKILL_" + id.ToString(CultureInfo.InvariantCulture);
                if (serverById.TryGetValue(id, out var sv) && constants.Contains(sv.Name)) name = sv.Name;
                _records[id] = NewRecord(id, name, serverById.TryGetValue(id, out sv) ? sv : null);
            }
            foreach (var kv in _client.Skid.Ids) _idByName[kv.Key] = kv.Value;

            // Skills only the server defines are named by their server Name.
            foreach (var sv in serverById.Values.OrderBy(s => s.Id))
            {
                if (!_records.ContainsKey(sv.Id))
                {
                    string name = sv.Name;
                    if (string.IsNullOrEmpty(name))
                    {
                        name = "SKILL_" + sv.Id.ToString(CultureInfo.InvariantCulture);
                        _report.AddProblem(SectionCatalog, "server skill " + sv.Id.ToString(CultureInfo.InvariantCulture) + " has no Name");
                    }
                    _records[sv.Id] = NewRecord(sv.Id, name, sv);
                }
                if (!string.IsNullOrEmpty(sv.Name) && !_idByName.ContainsKey(sv.Name)) _idByName[sv.Name] = sv.Id;
            }

            _sortedIds = _records.Keys.OrderBy(i => i).ToList();
            ApplyFlagRows();
            CopyClientFields(serverById);
            _result.Skills = _sortedIds.Select(i => _records[i]).ToArray();
        }

        // SPEC-0019 4.1 e 4.10: níveis separados, máximo, pré-requisitos e SP vêm do cliente; os tempos de conjuração, do db do
        // servidor. Skill sem dado do cliente (por exemplo só do servidor) fica sem máximo, sem pré-requisitos e sem SP.
        void CopyClientFields(Dictionary<int, RoServerSkill> serverById)
        {
            var needs = new List<SkillPrerequisite>();
            var sp = new List<int>();
            var casts = new List<SkillCastTime>();
            foreach (int id in _sortedIds)
            {
                SkillRecord r = _records[id];
                if (_client.Info.TryGetValue(id, out var info) && info != null)
                {
                    r.SeparateLevels = info.SeparateLevels;
                    r.MaxLevel = (byte)Math.Max(0, Math.Min(byte.MaxValue, info.MaxLv));
                    r.FirstNeed = needs.Count;
                    if (info.Needs != null)
                        foreach (var need in info.Needs)
                            needs.Add(new SkillPrerequisite { SkillId = need.Skill, Level = (byte)Math.Max(0, Math.Min(byte.MaxValue, need.Level)) });
                    r.NeedCount = needs.Count - r.FirstNeed;
                    r.FirstSp = sp.Count;
                    if (info.SpAmount != null) sp.AddRange(info.SpAmount);
                    r.SpCount = sp.Count - r.FirstSp;
                }
                else
                {
                    r.FirstNeed = needs.Count;
                    r.FirstSp = sp.Count;
                }

                r.FirstCast = casts.Count;
                if (serverById.TryGetValue(id, out var sv))
                {
                    AddCastTimes(sv, casts);
                    ListSpDifferences(id, sv);
                }
                r.CastCount = casts.Count - r.FirstCast;
                _records[id] = r;
            }
            _result.Prerequisites = needs.ToArray();
            _result.SpAmounts = sp.ToArray();
            _result.CastTimes = casts.ToArray();
        }

        // Uma linha por nível; os campos do db já vêm expandidos por nível (vazio sem o campo). Regra Renewal (skill.cpp, RENEWAL_CAST):
        // FixedCastTime 0 ou ausente -> fixa 20% e variável 80% do CastTime; negativo -> fixa 0 e variável = CastTime; senão os dois valem.
        static void AddCastTimes(RoServerSkill sv, List<SkillCastTime> casts)
        {
            int levels = Math.Max(Math.Max(Len(sv.CastTime), Len(sv.FixedCastTime)), Math.Max(Len(sv.AfterCastActDelay), Len(sv.CoolDown)));
            for (int i = 0; i < levels; i++)
            {
                int cast = LevelValue(sv.CastTime, i);
                int fixedRaw = LevelValue(sv.FixedCastTime, i);
                var c = new SkillCastTime { AfterCast = LevelValue(sv.AfterCastActDelay, i), Cooldown = LevelValue(sv.CoolDown, i) };
                if (fixedRaw == 0) { c.Fixed = cast * 20 / 100; c.Variable = cast - c.Fixed; }
                else if (fixedRaw < 0) { c.Fixed = 0; c.Variable = cast; }
                else { c.Fixed = fixedRaw; c.Variable = cast; }
                casts.Add(c);
            }
        }

        // Conferência do SP (plan 4.1): a fonte é o cliente; cada nível em que o servidor diverge é listado, até o menor dos dois
        // tamanhos. Sem SP de um dos lados, nada a comparar.
        void ListSpDifferences(int id, RoServerSkill sv)
        {
            if (!_client.Info.TryGetValue(id, out var info) || info == null || info.SpAmount == null || sv.SpCost == null) return;
            int levels = Math.Min(info.SpAmount.Length, sv.SpCost.Length);
            for (int i = 0; i < levels; i++)
                if (info.SpAmount[i] != sv.SpCost[i])
                    _report.AddProblem(SectionSp, NameOf(id) + " nível " + Num(i + 1) + ": cliente " + Num(info.SpAmount[i]) + ", servidor " + Num(sv.SpCost[i]));
        }

        // Conferência dos pré-requisitos e do máximo (plan 4.1): a fonte é o cliente; para cada skill do skill_tree.conf de um job
        // coberto (o nome do job do servidor casa com o JT_* do cliente, sem maiúsculas nem sublinhados) que o catálogo conhece,
        // lista o MaxLv e os pré-requisitos que divergem. Sem o skill_tree.conf, nada a listar.
        void ListNeedDifferences()
        {
            if (_tree == null) return;
            var clientJobs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kv in _client.JobIds)
                if (_client.TreeByJob.ContainsKey(kv.Value)) clientJobs.Add(JobKey(kv.Key));

            foreach (RoServerTreeSkill s in _tree.Skills)
            {
                if (!clientJobs.Contains(JobKey(s.Job))) continue;
                if (!_idByName.TryGetValue(s.Skill, out int id) || !_client.Info.TryGetValue(id, out var info) || info == null) continue;
                string where = s.Job + " " + s.Skill + ": ";

                if (info.MaxLv != s.MaxLevel)
                    _report.AddProblem(SectionNeeds, where + "MaxLv cliente " + Num(info.MaxLv) + ", servidor " + Num(s.MaxLevel));

                var server = new List<string>();
                foreach (var need in s.Needs)
                    server.Add(_idByName.TryGetValue(need.Skill, out int needId) ? Num(needId) + ":" + Num(need.Level) : need.Skill + ":" + Num(need.Level));
                var client = new List<string>();
                if (info.Needs != null)
                    foreach (var need in info.Needs) client.Add(Num(need.Skill) + ":" + Num(need.Level));
                server.Sort(StringComparer.Ordinal);
                client.Sort(StringComparer.Ordinal);
                if (!server.SequenceEqual(client))
                    _report.AddProblem(SectionNeeds, where + "pré-requisitos cliente [" + DescribeNeeds(info.Needs) + "], servidor [" +
                                                     string.Join(", ", s.Needs.Select(n => n.Skill + " " + Num(n.Level))) + "]");
            }
        }

        string DescribeNeeds((int Skill, int Level)[] needs)
        {
            return needs == null ? "" : string.Join(", ", needs.Select(n => NameOf(n.Skill) + " " + Num(n.Level)));
        }

        // JT_SWORDMAN e Swordsman: só letras e dígitos, maiúsculas, sem o prefixo JT_.
        static string JobKey(string job)
        {
            if (job.StartsWith("JT_", StringComparison.OrdinalIgnoreCase)) job = job.Substring(3);
            var sb = new System.Text.StringBuilder(job.Length);
            foreach (char c in job) if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
            // Grafias que diferem: o servidor diz Swordsman e Novice_High, o cliente JT_SWORDMAN e JT_NOVICE_H.
            string key = sb.ToString().Replace("SWORDSMAN", "SWORDMAN");
            return key.EndsWith("HIGH", StringComparison.Ordinal) ? key.Substring(0, key.Length - 3) : key;
        }

        static int Len(int[] values) { return values == null ? 0 : values.Length; }

        static int LevelValue(int[] values, int level)
        {
            return values == null || level >= values.Length ? 0 : values[level];
        }

        SkillRecord NewRecord(int id, string idName, RoServerSkill server)
        {
            var names = new[] { "", "", "", "" };
            if (_client.Info.TryGetValue(id, out var info) && info.Names != null)
                for (int i = 0; i < names.Length && i < info.Names.Length; i++) names[i] = info.Names[i] ?? "";
            names[(int)SkillLanguage.Ko] = ""; // the lub lists never carry Korean
            var flags = SkillFlags.None;
            if (server != null)
            {
                if (server.Guild) flags |= SkillFlags.Guild;
                if (server.FreeCastNormal) flags |= SkillFlags.FreeCastNormal;
                if (server.FreeCastReduced) flags |= SkillFlags.FreeCastReduced;
            }
            return new SkillRecord { Id = id, IdName = idName, Names = names, Flags = flags, HideSource = DataSource.Data };
        }

        void ApplyFlagRows()
        {
            foreach (var row in _authored.Flags)
            {
                foreach (int id in ResolveSkills(row.Skill, "flags", row))
                {
                    SkillRecord r = _records[id];
                    _result.Provenance.SetSkill(id, RoAuthoredAt.Of("flags", row, "flags"));
                    r.Flags = Set(r.Flags, SkillFlags.HideName, row.HideName);
                    r.Flags = Set(r.Flags, SkillFlags.HideCastBar, row.HideCastBar);
                    r.Flags = Set(r.Flags, SkillFlags.HideCastAura, row.HideCastAura);
                    r.Flags = Set(r.Flags, SkillFlags.Guild, row.Guild);
                    r.Flags = Set(r.Flags, SkillFlags.FreeCastNormal, row.FreeCastNormal);
                    r.Flags = Set(r.Flags, SkillFlags.FreeCastReduced, row.FreeCastReduced);
                    r.Flags = Set(r.Flags, SkillFlags.HealAmount, row.HealAmount);
                    r.Flags = Set(r.Flags, SkillFlags.NameOnUse, row.NameOnUse);
                    if (row.HideName.HasValue || row.HideCastBar.HasValue || row.HideCastAura.HasValue)
                    {
                        r.HideSource = row.Source;
                        r.HideToCheck = row.ToCheck;
                    }
                    _records[id] = r;
                }
            }
        }

        static SkillFlags Set(SkillFlags flags, SkillFlags bit, bool? value)
        {
            if (!value.HasValue) return flags;
            return value.Value ? flags | bit : flags & ~bit;
        }

        // The catalog ids a CSV skill cell stands for; nothing (and a listed problem) when it names none.
        List<int> ResolveSkills(RoSkillRef skill, string table, RoSkillCsvRow row)
        {
            var ids = new List<int>();
            if (skill == null) return ids;
            if (skill.IsRange)
            {
                foreach (int id in _sortedIds)
                    if (id >= skill.First && id <= skill.Last) ids.Add(id);
            }
            else if (skill.IsNumber)
            {
                if (_records.ContainsKey(skill.First)) ids.Add(skill.First);
            }
            else if (_idByName.TryGetValue(skill.Text, out int named) && _records.ContainsKey(named))
            {
                ids.Add(named);
            }
            if (ids.Count == 0) _report.AddProblem(SectionAuthored, Where(table, row) + ": skill '" + skill.Text + "' is not in the catalog");
            return ids;
        }

        static string Where(string table, RoSkillCsvRow row)
        {
            return table + "/" + row.File + ":" + row.Line.ToString(CultureInfo.InvariantCulture);
        }

        // ---- jobs (FR-2) ----------------------------------------------------------------------------------------------

        void BuildJobs()
        {
            var names = new Dictionary<int, string>();
            foreach (var kv in _client.JobIds.OrderBy(k => k.Key, StringComparer.Ordinal))
                if (!names.ContainsKey(kv.Value)) names[kv.Value] = kv.Key;

            foreach (int id in _client.TreeByJob.Keys.Concat(_client.JobParent.Keys).Distinct().OrderBy(i => i))
                if (!names.ContainsKey(id))
                    _report.AddProblem(SectionJobs, "job id " + id.ToString(CultureInfo.InvariantCulture) + " has a list or a parent but no JOBID name");

            var covered = new HashSet<int>();
            var jobs = new List<JobRecord>();
            var skillIds = new List<int>();
            var slots = new List<int>();
            foreach (int id in names.Keys.OrderBy(i => i))
            {
                bool hasList = _client.TreeByJob.TryGetValue(id, out int[] list);
                bool hasParent = _client.JobParent.TryGetValue(id, out int parent);
                if (!hasList && !hasParent) continue;
                var job = new JobRecord { Job = id, Name = names[id], Parent = hasParent ? parent : -1, FirstSkill = skillIds.Count };
                if (hasList)
                {
                    skillIds.AddRange(list);
                    // Paralelo a SkillIdsByJob; job sem slots na entrada (ou de outro tamanho) fica com -1 (SPEC-0019 4.1).
                    bool hasSlots = _client.TreeSlotsByJob != null && _client.TreeSlotsByJob.TryGetValue(id, out int[] jobSlots) && jobSlots.Length == list.Length;
                    int[] slotsOfJob = hasSlots ? _client.TreeSlotsByJob[id] : null;
                    for (int i = 0; i < list.Length; i++) slots.Add(slotsOfJob != null ? slotsOfJob[i] : -1);
                    job.SkillCount = list.Length;
                }
                jobs.Add(job);
            }

            var known = new HashSet<int>(jobs.Select(j => j.Job));
            foreach (var row in _authored.CoveredJobs)
            {
                if (_client.JobIds.TryGetValue(row.Job, out int id) && known.Contains(id))
                {
                    covered.Add(id);
                    _result.Provenance.SetCoveredJob(id, RoAuthoredAt.Of("covered-jobs", row, "covered"));
                }
                else _report.AddProblem(SectionAuthored, Where("covered-jobs", row) + ": '" + row.Job + "' is not a decoded job");
            }
            for (int i = 0; i < jobs.Count; i++)
            {
                JobRecord job = jobs[i];
                job.Covered = covered.Contains(job.Job);
                jobs[i] = job;
            }
            _result.Jobs = jobs.ToArray();
            _result.SkillIdsByJob = skillIds.ToArray();
            _result.SkillSlotsByJob = slots.ToArray();
        }

        // ---- motions (FR-3, D6) ---------------------------------------------------------------------------------------

        void BuildMotions()
        {
            var defaults = BuildMotionDefaults();
            _result.MotionDefaults = defaults;

            var rows = new Dictionary<(int, CasterKind), SkillMotion>();
            var authoredUse = new Dictionary<(int, CasterKind), SkillAction>();

            // `all` rows first so a row for one caster kind wins over it, whatever the file order.
            foreach (bool allPass in new[] { true, false })
            {
                foreach (var row in _authored.Motions)
                {
                    if ((row.Caster == RoMotionCaster.All) != allPass || IsDefaultRow(row)) continue;
                    foreach (int id in ResolveSkills(row.Skill, "motions", row))
                    {
                        foreach (var kind in KindsOf(row.Caster))
                        {
                            SkillMotion m = Apply(row, defaults[(int)kind]);
                            m.Origin = MotionOrigin.Authored;
                            rows[(id, kind)] = m;
                            authoredUse[(id, kind)] = m.Use;
                            _result.Provenance.SetSkill(id, RoAuthoredAt.Of("motions", row, "motion " + kind));
                        }
                    }
                }
            }

            ApplyClientStates(defaults, rows, authoredUse);

            _result.MotionRows = rows.OrderBy(kv => kv.Key.Item1).ThenBy(kv => (int)kv.Key.Item2)
                .Select(kv => new SkillMotionRow { SkillId = kv.Key.Item1, Caster = kv.Key.Item2, Motion = kv.Value }).ToArray();
        }

        static bool IsDefaultRow(RoMotionRow row)
        {
            return row.Skill != null && row.Skill.IsName && string.Equals(row.Skill.Text, "default", StringComparison.OrdinalIgnoreCase);
        }

        static IEnumerable<CasterKind> KindsOf(RoMotionCaster caster)
        {
            switch (caster)
            {
                case RoMotionCaster.Player: return new[] { CasterKind.Player };
                case RoMotionCaster.Doram: return new[] { CasterKind.Doram };
                case RoMotionCaster.Monster: return new[] { CasterKind.Monster };
                default: return Casters;
            }
        }

        static SkillMotion Apply(RoMotionRow row, SkillMotion baseline)
        {
            SkillMotion m = baseline;
            if (row.Cast.HasValue) m.Cast = row.Cast.Value;
            if (row.CastFrozen.HasValue) m.CastFrozen = row.CastFrozen.Value;
            if (row.Use.HasValue) m.Use = row.Use.Value;
            if (row.SliceFirst.HasValue) m.SliceFirst = row.SliceFirst.Value;
            if (row.SliceCount.HasValue) m.SliceCount = row.SliceCount.Value;
            if (row.FastMove.HasValue) m.FastMove = row.FastMove.Value;
            m.Source = row.Source;
            m.ToCheck = row.ToCheck;
            return m;
        }

        // The `default` rows give each caster kind its fallback motion; a kind without one is listed and gets an unknown, to-check blank.
        SkillMotion[] BuildMotionDefaults()
        {
            var defaults = new SkillMotion[3];
            var given = new bool[3];
            for (int i = 0; i < defaults.Length; i++)
                defaults[i] = new SkillMotion { Origin = MotionOrigin.Default, Source = DataSource.Unknown, ToCheck = true };

            foreach (bool allPass in new[] { true, false })
            {
                foreach (var row in _authored.Motions)
                {
                    if (!IsDefaultRow(row) || (row.Caster == RoMotionCaster.All) != allPass) continue;
                    foreach (var kind in KindsOf(row.Caster))
                    {
                        SkillMotion m = Apply(row, defaults[(int)kind]);
                        m.Origin = MotionOrigin.Default;
                        defaults[(int)kind] = m;
                        given[(int)kind] = true;
                        _result.Provenance.SetMotionDefault(kind, RoAuthoredAt.Of("motions", row, "motion default " + kind));
                    }
                }
            }
            foreach (var kind in Casters)
                if (!given[(int)kind]) _report.AddProblem(SectionMotions, "no default motion row for caster " + kind);
            return defaults;
        }

        // The client's begin-motion state of a skill, for players and dorams only (D6), unless an authored row has the pair.
        void ApplyClientStates(SkillMotion[] defaults, Dictionary<(int, CasterKind), SkillMotion> rows,
                               Dictionary<(int, CasterKind), SkillAction> authoredUse)
        {
            var actions = new Dictionary<string, RoActorStateRow>(StringComparer.Ordinal);
            foreach (var row in _authored.ActorStates)
                if (!actions.ContainsKey(row.State)) actions[row.State] = row;

            foreach (var info in _client.EffectList)
            {
                if (string.IsNullOrEmpty(info.BeginMotionType)) continue;
                if (!_records.ContainsKey(info.SkillId))
                {
                    _report.AddProblem(SectionMotions, "client effect row for skill " + info.SkillId.ToString(CultureInfo.InvariantCulture) + " has no catalog entry");
                    continue;
                }
                if (!actions.TryGetValue(info.BeginMotionType, out var state))
                {
                    _report.AddProblem(SectionActorStates, info.BeginMotionType);
                    continue;
                }
                foreach (var kind in new[] { CasterKind.Player, CasterKind.Doram })
                {
                    var key = (info.SkillId, kind);
                    if (authoredUse.TryGetValue(key, out SkillAction use))
                    {
                        if (use != state.Action)
                            _report.AddConflict("motion " + NameOf(info.SkillId) + " " + kind + ": authored use " + use +
                                                ", client state " + info.BeginMotionType + " maps to " + state.Action);
                        continue;
                    }
                    SkillMotion m = defaults[(int)kind];
                    m.Use = state.Action;
                    m.Origin = MotionOrigin.ClientState;
                    m.Source = state.Source;
                    m.ToCheck = state.ToCheck;
                    rows[key] = m;
                    _result.Provenance.SetSkill(info.SkillId, RoAuthoredAt.Of("actor-states", state, "motion " + kind, "client state " + info.BeginMotionType));
                }
            }
        }

        string NameOf(int skillId)
        {
            return _records.TryGetValue(skillId, out var r) ? r.IdName : skillId.ToString(CultureInfo.InvariantCulture);
        }

        // ---- effect table (FR-4) --------------------------------------------------------------------------------------

        void BuildEffects()
        {
            foreach (var kv in _client.EffectIds) _effectIds[kv.Key] = kv.Value;

            // Names the numeric rows give come first so a row written with an EF_* name can find them whatever the file order.
            var authoredNames = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var row in _authored.Effects)
                if (row.Effect != null && row.Effect.IsNumber && !string.IsNullOrEmpty(row.Name))
                    RegisterEffectName(row.Name, row.Effect.Number, row, authoredNames);

            var groups = new Dictionary<int, List<RoEffectPartRow>>();
            foreach (var row in _authored.Effects)
            {
                if (row.Effect == null) continue;
                int id;
                if (row.Effect.IsNumber) id = row.Effect.Number;
                else if (_effectIds.TryGetValue(row.Effect.Text, out id))
                {
                    if (!string.IsNullOrEmpty(row.Name)) RegisterEffectName(row.Name, id, row, authoredNames);
                }
                else
                {
                    _report.AddProblem(SectionEffectNames, Where("effects", row) + ": '" + row.Effect.Text + "' has no id");
                    continue;
                }
                if (!groups.TryGetValue(id, out var list)) groups[id] = list = new List<RoEffectPartRow>();
                list.Add(row);
            }
            _authoredEffectIds.UnionWith(groups.Keys);

            var reverse = new Dictionary<int, string>();
            foreach (var kv in _effectIds.OrderBy(k => k.Key, StringComparer.Ordinal))
                if (!reverse.ContainsKey(kv.Value)) reverse[kv.Value] = kv.Key;

            var entries = new List<EffectEntry>();
            var parts = new List<EffectPart>();
            var missingPaths = new HashSet<string>(StringComparer.Ordinal);
            var ids = new SortedSet<int>(groups.Keys);
            if (_imported != null)
            {
                ids.UnionWith(_imported.Strs.Keys);
                ids.UnionWith(_imported.Rows.Keys);
                ids.UnionWith(_imported.Wavs.Keys);
            }
            foreach (int id in ids)
            {
                // A precedência é por id (D15): com qualquer linha autorada, nenhuma parte importada entra.
                if (!groups.TryGetValue(id, out var group))
                {
                    entries.Add(AddImportedEntry(id, reverse.TryGetValue(id, out string imported) ? imported : "", parts, missingPaths));
                    _entryIds.Add(id);
                    continue;
                }
                List<RoEffectPartRow> rows = group.OrderBy(r => r.Part).ToList();   // OrderBy is stable: file order breaks ties
                var entry = new EffectEntry { Id = id, FirstPart = parts.Count, PartCount = rows.Count, Source = rows[0].Source };
                string name = null, refName = null;
                for (int i = 0; i < rows.Count; i++)
                {
                    RoEffectPartRow row = rows[i];
                    if (i > 0 && row.Part == rows[i - 1].Part)
                        _report.AddProblem(SectionEffectDuplicates, "effect " + Num(id) + " part " + Num(row.Part) + " is given twice (" + Where("effects", row) + ")");
                    if (name == null && !string.IsNullOrEmpty(row.Name)) name = row.Name;
                    if (refName == null && row.Effect.IsName) refName = row.Effect.Text;
                    if (row.ToCheck) entry.ToCheck = true;
                    _result.Provenance.AddEffect(id, RoAuthoredAt.Of("effects", row, "part " + Num(row.Part)));
                    parts.Add(MakePart(id, row, missingPaths, parts.Count));
                }
                entry.Name = name ?? refName ?? (reverse.TryGetValue(id, out string alias) ? alias : "");
                entries.Add(entry);
                _entryIds.Add(id);
                if (_imported != null) ListDivergence(id, rows[0], parts.GetRange(entry.FirstPart, entry.PartCount));
            }

            _result.Effects = entries.ToArray();
            _result.EffectParts = parts.ToArray();
            _result.EffectNames = _effectIds.OrderBy(k => k.Key, StringComparer.Ordinal)
                .Select(k => new EffectNameId { Name = k.Key, Id = k.Value }).ToArray();
        }

        // An authored name wins over the client's id of the same name (conflict listed); a name given to two ids is listed.
        void RegisterEffectName(string name, int id, RoEffectPartRow row, Dictionary<string, int> authoredNames)
        {
            if (authoredNames.TryGetValue(name, out int previous))
            {
                if (previous != id)
                    _report.AddProblem(SectionEffectDuplicates, name + " is given to effect " + Num(previous) + " and to effect " + Num(id) + " (" + Where("effects", row) + ")");
                return;
            }
            authoredNames[name] = id;
            if (_client.EffectIds.TryGetValue(name, out int decoded) && decoded != id)
                _report.AddConflict("effect name " + name + ": authored id " + Num(id) + ", client id " + Num(decoded));
            _effectIds[name] = id;
        }

        EffectPart MakePart(int effectId, RoEffectPartRow row, HashSet<string> missingPaths, int partIndex)
        {
            // Uma parte Sound só toca o wav: sem asset, não há caminho a verificar (PLAN-0014 4.4).
            string asset = row.Kind == EffectPartKind.Sound && string.IsNullOrWhiteSpace(row.Asset)
                ? ""
                : CheckAsset(row.Asset, "effect " + Num(effectId) + " part " + Num(row.Part), missingPaths, partIndex);
            string wav = row.Wav ?? "";
            return new EffectPart
            {
                Kind = row.Kind,
                Asset = asset,
                Wav = wav,
                Cue = ResolveWav(wav),
                DelayMs = row.DelayMs ?? 0,
                DurationMs = row.DurationMs ?? 0,
                Loop = row.Loop ?? false,
                Duplicates = row.Duplicates ?? 0,
                DuplicateIntervalMs = row.IntervalMs ?? 0,
                Attached = row.Attached ?? false,
                HeightOffset = row.Height ?? 0f,
                Scale = row.Scale ?? 1f,
                Direction = row.Direction ?? EffectDirection.None,
                Once = row.Once,
            };
        }

        // A chave normalizada de uma parte; caminho vazio, inválido ou sem asset é listado e marcado no índice da parte.
        string CheckAsset(string raw, string where, HashSet<string> missingPaths, int partIndex)
        {
            string asset = "";
            if (string.IsNullOrWhiteSpace(raw))
            {
                _report.AddProblem(SectionEffectPaths, where + ": no asset path");
                _result.Provenance.MarkPartWithoutAsset(partIndex);
            }
            else if (!Uninarok.Effects.EffectPath.TryNormalize(raw, out string key))
            {
                asset = raw.Trim();
                _report.AddProblem(SectionEffectPaths, where + ": '" + asset + "' is not a valid path");
                _result.Provenance.MarkPartWithoutAsset(partIndex);
            }
            else
            {
                asset = key;
                if (_effectKeyExists != null && !_effectKeyExists(key))
                {
                    _result.Provenance.MarkPartWithoutAsset(partIndex);
                    if (missingPaths.Add(key)) _report.AddProblem(SectionEffectPaths, key + " (" + where + ")");
                }
            }

            return asset;
        }

        // ---- partes importadas do effects.txt (FR-11, PLAN-0014 4.8) ----------------------------------------------------

        // As partes que a fonte dá a um id, na ordem str, linhas, som, cada uma com a linha de origem; sem cue e sem
        // verificação de asset, para servirem também à comparação com as autoradas.
        List<(EffectPart Part, int Line)> ImportedParts(int id)
        {
            var parts = new List<(EffectPart Part, int Line)>();
            if (_imported.Strs.TryGetValue(id, out var strs))
            {
                int duration = _imported.LengthTicks.TryGetValue(id, out int ticks) ? ticks * MsPerTick : 0;
                foreach (RoEffectsTxtStr str in strs)
                {
                    string raw = "texture/effect/" + Variant(str.File, str.RandomFrom, str.RandomTo) + ".str";
                    EffectPart part = ImportedPart(EffectPartKind.Str, Uninarok.Effects.EffectPath.TryNormalize(raw, out string key) ? key : raw);
                    part.DurationMs = duration;
                    part.Attached = str.Attached;
                    parts.Add((part, str.Line));
                }
            }
            if (_imported.Rows.TryGetValue(id, out var rows))
            {
                foreach (RoEffectRow row in rows)
                {
                    EffectPart part = ImportedPart(KindOf(row.Kind), RoEffectRowParser.KeyFor(row));
                    part.Attached = RoEffectRowParser.ToData(row, new List<string>(), new List<string>()).AttachedEntity;
                    parts.Add((part, row.Line));
                }
            }
            if (_imported.Wavs.TryGetValue(id, out var wavs))
            {
                foreach (RoEffectsTxtWav wav in wavs)
                {
                    string name = Variant(wav.File, wav.RandomFrom, wav.RandomTo);
                    int free = wav.DelayMs == 0 ? parts.FindIndex(p => p.Part.Wav.Length == 0) : -1;
                    EffectPart part = free >= 0 ? parts[free].Part : ImportedPart(EffectPartKind.Sound, "");
                    part.Wav = name;
                    if (free >= 0) parts[free] = (part, parts[free].Line);
                    else
                    {
                        part.DelayMs = wav.DelayMs;
                        parts.Add((part, wav.Line));
                    }
                }
            }
            return parts;
        }

        static EffectPart ImportedPart(EffectPartKind kind, string asset)
        {
            return new EffectPart { Kind = kind, Asset = asset, Wav = "", Duplicates = 1, Scale = 1f };
        }

        static EffectPartKind KindOf(RoEffectRowKind kind)
        {
            switch (kind)
            {
                case RoEffectRowKind.Part: return EffectPartKind.Part;
                case RoEffectRowKind.Ring: return EffectPartKind.Ring;
                case RoEffectRowKind.Spr: return EffectPartKind.Spr;
                default: return EffectPartKind.Shake;
            }
        }

        // Um nome com sorteio (%d) usa sempre a primeira variante (D17).
        static string Variant(string file, int from, int to)
        {
            return to > 0 ? file.Replace("%d", Num(from)) : file;
        }

        EffectEntry AddImportedEntry(int id, string name, List<EffectPart> parts, HashSet<string> missingPaths)
        {
            List<(EffectPart Part, int Line)> imported = ImportedParts(id);
            var entry = new EffectEntry { Id = id, Name = name, FirstPart = parts.Count, PartCount = imported.Count, Source = DataSource.Imported, ToCheck = true };
            for (int i = 0; i < imported.Count; i++)
            {
                EffectPart part = imported[i].Part;
                if (part.Kind != EffectPartKind.Sound)
                    part.Asset = CheckAsset(part.Asset, "effect " + Num(id) + " part " + Num(i), missingPaths, parts.Count);
                part.Cue = ResolveWav(part.Wav);
                _result.Provenance.AddEffect(id, RoAuthoredAt.OfImported("part " + Num(i), imported[i].Line, _imported.Revision));
                parts.Add(part);
            }
            ListRowWavDifferences(id);
            return entry;
        }

        // O parâmetro wav= de uma linha part/ring não gera som; um nome que as linhas `wav` do id não têm é listado.
        void ListRowWavDifferences(int id)
        {
            if (!_imported.Rows.TryGetValue(id, out var rows)) return;
            var wavs = new HashSet<string>(SoundKey.Comparer);
            if (_imported.Wavs.TryGetValue(id, out var lines))
                foreach (RoEffectsTxtWav wav in lines) wavs.Add(Variant(wav.File, wav.RandomFrom, wav.RandomTo));
            foreach (RoEffectRow row in rows)
                foreach (var parameter in row.Parameters)
                    if (parameter.Key == "wav" && !wavs.Contains(parameter.Value))
                        _report.AddProblem(SectionImport, "effect " + Num(id) + ": wav=" + parameter.Value + " has no wav line");
        }

        // Um id com linhas autoradas e na fonte, com partes diferentes, é listado a cada execução (D15).
        void ListDivergence(int id, RoEffectPartRow first, List<EffectPart> authored)
        {
            List<(EffectPart Part, int Line)> imported = ImportedParts(id);
            if (imported.Count == 0) return;
            if (authored.Count == imported.Count && !authored.Where((part, i) => !SamePart(part, imported[i].Part)).Any()) return;

            var lines = new SortedSet<int>(imported.Select(p => p.Line));
            _imported.Wavs.TryGetValue(id, out var wavs);
            if (wavs != null) lines.UnionWith(wavs.Select(w => w.Line));

            string text = "effect " + Num(id) + ": authored " + Describe(authored) + " (" + Where("effects", first) + "), imported " +
                          Describe(imported.Select(p => p.Part)) + " (effects.txt lines " + string.Join(", ", lines.Select(Num)) + ")";
            // A linha autorada declara o som; o importado nunca é copiado (PLAN-0014 4.4).
            if (wavs != null && authored.All(p => p.Wav.Length == 0))
                text += "; authored without sound (wav " + string.Join(", ", wavs.Select(w => w.File)) + ")";
            _report.AddConflict(text);
        }

        static bool SamePart(EffectPart a, EffectPart b)
        {
            return a.Kind == b.Kind && a.Asset == b.Asset && SoundKey.Comparer.Equals(a.Wav, b.Wav) && a.DelayMs == b.DelayMs &&
                   a.DurationMs == b.DurationMs && a.Loop == b.Loop && Math.Max((byte)1, a.Duplicates) == Math.Max((byte)1, b.Duplicates) &&
                   a.DuplicateIntervalMs == b.DuplicateIntervalMs && a.Attached == b.Attached && a.HeightOffset == b.HeightOffset &&
                   a.Scale == b.Scale && a.Direction == b.Direction && a.Once == b.Once;
        }

        static string Describe(IEnumerable<EffectPart> parts)
        {
            return "[" + string.Join(", ", parts.Select(p => p.Kind +
                (p.Asset.Length > 0 ? " " + p.Asset : "") +
                (p.Wav.Length > 0 ? " wav " + p.Wav + (p.DelayMs > 0 ? " at " + Num(p.DelayMs) + " ms" : "") : ""))) + "]";
        }

        // The cue of a wav name, looked up once per name (SoundKey rules); a name the catalog lacks has no cue and is listed once.
        SoundCue ResolveWav(string wav)
        {
            if (string.IsNullOrEmpty(wav)) return null;
            if (_cueByWav.TryGetValue(wav, out SoundCue cached)) return cached;
            SoundCue cue = null;
            if (_sounds != null && !_sounds.TryResolve(wav, out cue))
            {
                cue = null;
                _report.AddProblem(SectionWavs, wav);
            }
            _cueByWav[wav] = cue;
            return cue;
        }

        // ---- skill-to-effect rows (FR-5) ------------------------------------------------------------------------------

        // A ref as written: Number >= 0 for an id, else Text is an EF_* name.
        struct RawRef
        {
            public SkillEffectRole Role;
            public byte Level;
            public string Text;
            public int Number;
            public int Line;   // linha do effects.txt de uma ref importada
            public DataSource Source;   // o padrão, Data, é o das refs decodificadas
        }

        sealed class PendingRow
        {
            public readonly List<RawRef> Refs = new List<RawRef>();
            public bool SkillNone;   // `Role` none: a skill inteira
            // `Effect` none: ocupa só a chave (skill, papel), em todos os níveis (D28).
            public readonly SortedSet<SkillEffectRole> NoneRoles = new SortedSet<SkillEffectRole>();
            // Onde o autorado ocupa cada papel (e a skill inteira), para a divergência com o importado.
            public readonly Dictionary<SkillEffectRole, string> RoleAt = new Dictionary<SkillEffectRole, string>();
            public string SkillNoneAt;
            public bool NoEffect { get { return Refs.Count == 0 && (SkillNone || NoneRoles.Count > 0); } }
            public string WaveName = "", TargetWaveName = "";
            public bool Launch;
            public DataSource Source;
            public bool ToCheck;
        }

        void BuildSkillEffects()
        {
            // The client's rows first. A line with no effect name, no wav and no launch flag only carries the begin motion: no row.
            var decoded = new Dictionary<int, PendingRow>();
            foreach (var info in _client.EffectList)
            {
                if (info == null) continue;
                bool hasNames = Len(info.Target) + Len(info.Caster) + Len(info.ToTarget) + Len(info.Ground) + Len(info.Begin) > 0;
                if (!hasNames && string.IsNullOrEmpty(info.WaveFileName) && string.IsNullOrEmpty(info.TargetWaveFileName) && !info.LaunchZcUseSkill) continue;
                if (!_records.ContainsKey(info.SkillId))
                {
                    _report.AddProblem(SectionSkillEffects, "client effect row for skill " + Num(info.SkillId) + " has no catalog entry");
                    continue;
                }
                if (decoded.ContainsKey(info.SkillId))
                {
                    _report.AddProblem(SectionSkillEffects, "client effect row for " + NameOf(info.SkillId) + " is repeated; the first is kept");
                    continue;
                }
                var p = new PendingRow
                {
                    WaveName = info.WaveFileName ?? "",
                    TargetWaveName = info.TargetWaveFileName ?? "",
                    Launch = info.LaunchZcUseSkill,
                    Source = DataSource.Data,
                };
                AddDecoded(p, info.Target, SkillEffectRole.Target);
                AddDecoded(p, info.Caster, SkillEffectRole.Caster);
                AddDecoded(p, info.ToTarget, SkillEffectRole.ToTarget);
                AddDecoded(p, info.Ground, SkillEffectRole.Ground);
                AddDecoded(p, info.Begin, SkillEffectRole.Casting);   // beginEffectID plays while the skill begins: the cast
                decoded[info.SkillId] = p;
            }

            // The authored rows of a skill replace the decoded refs of that skill (D3); a different pair is a conflict.
            var authored = new Dictionary<int, PendingRow>();
            foreach (var row in _authored.SkillEffects)
            {
                foreach (int id in ResolveSkills(row.Skill, "skill-effects", row))
                {
                    if (!authored.TryGetValue(id, out var p)) authored[id] = p = new PendingRow { Source = row.Source };
                    if (row.ToCheck) p.ToCheck = true;
                    _result.Provenance.AddSkill(id, RoAuthoredAt.Of("skill-effects", row, "skill-effects " + (row.NoEffect ? "none" : row.Role.ToString())));
                    if (row.NoEffect) { p.SkillNone = true; p.SkillNoneAt = Where("skill-effects", row); continue; }
                    if (row.Effect == null) continue;
                    if (!p.RoleAt.ContainsKey(row.Role)) p.RoleAt[row.Role] = Where("skill-effects", row);
                    if (row.Effect.IsNone) { p.NoneRoles.Add(row.Role); continue; }
                    p.Refs.Add(new RawRef { Role = row.Role, Level = row.Level, Text = row.Effect.Text, Number = row.Effect.IsNumber ? row.Effect.Number : -1, Source = row.Source });
                }
            }

            var final = new SortedDictionary<int, PendingRow>(decoded);
            foreach (var kv in authored)
            {
                int id = kv.Key;
                PendingRow p = kv.Value;
                if (p.SkillNone && p.Refs.Count > 0)
                    _report.AddProblem(SectionSkillEffects, NameOf(id) + " has a none row and effect rows; the effect rows are used");
                foreach (SkillEffectRole role in p.NoneRoles)
                    if (p.Refs.Any(r => r.Role == role))
                        _report.AddProblem(SectionSkillEffects, NameOf(id) + " " + role + " has a none row and effect rows; the effect rows are used");
                if (decoded.TryGetValue(id, out PendingRow d))
                {
                    string a = Signature(p), b = Signature(d);
                    if (d.Refs.Count > 0 && a != b)
                        _report.AddConflict("skill effects " + NameOf(id) + ": authored " + a + ", client " + b);
                    // The CSV has no wav columns: the client's wav names and launch flag stay with the authored refs.
                    p.WaveName = d.WaveName;
                    p.TargetWaveName = d.TargetWaveName;
                    p.Launch = d.Launch;
                }
                final[id] = p;
            }

            if (_imported != null) ApplyImportedRefs(final, authored);

            var rows = new List<SkillEffectRow>();
            var refs = new List<SkillEffectRef>();
            foreach (var kv in final)
            {
                PendingRow p = kv.Value;
                var row = new SkillEffectRow
                {
                    SkillId = kv.Key,
                    NoEffect = p.NoEffect,
                    FirstRef = refs.Count,
                    WaveName = p.WaveName ?? "",
                    TargetWaveName = p.TargetWaveName ?? "",
                    Wave = ResolveWav(p.WaveName),
                    TargetWave = ResolveWav(p.TargetWaveName),
                    LaunchOnUseSkill = p.Launch,
                    Source = p.Source,
                    ToCheck = p.ToCheck,
                };
                if (!p.NoEffect)
                {
                    foreach (RawRef raw in p.Refs)
                    {
                        int effectId = Resolve(raw);
                        string given = "";
                        string where = NameOf(kv.Key) + " " + raw.Role + ": ";
                        if (effectId < 0)
                        {
                            given = raw.Text;
                            _report.UnresolvedEffectRefs++;
                            _report.AddProblem(SectionUnresolved, where + raw.Text);
                        }
                        else
                        {
                            _report.ResolvedEffectRefs++;
                            if (!_entryIds.Contains(effectId))
                            {
                                given = raw.Text;
                                _report.AddProblem(SectionEffectIds, where + "effect " + Num(effectId) + (raw.Number >= 0 ? "" : " (" + raw.Text + ")"));
                            }
                        }
                        _refsBySource[(int)raw.Source]++;
                        refs.Add(new SkillEffectRef { Role = raw.Role, Level = raw.Level, EffectId = effectId, Given = given });
                    }
                }
                row.RefCount = refs.Count - row.FirstRef;
                rows.Add(row);
                _skillsWithRow.Add(kv.Key);
            }
            _result.SkillEffectRows = rows.ToArray();
            _result.SkillEffectRefs = refs.ToArray();
        }

        static int Len(string[] names) { return names == null ? 0 : names.Length; }

        static void AddDecoded(PendingRow row, string[] names, SkillEffectRole role)
        {
            if (names == null) return;
            foreach (string name in names)
                if (!string.IsNullOrEmpty(name)) row.Refs.Add(new RawRef { Role = role, Text = name, Number = -1 });
        }

        // The effect id a ref stands for, -1 when it is an EF_* name without an id.
        int Resolve(RawRef raw)
        {
            if (raw.Number >= 0) return raw.Number;
            return _effectIds.TryGetValue(raw.Text, out int id) ? id : -1;
        }

        // The refs of a row as role:level:id, ordinal, so `EF_BASH` and `16` compare equal.
        string Signature(PendingRow row)
        {
            if (row.NoEffect) return "none";
            var items = new List<string>();
            foreach (RawRef raw in row.Refs)
            {
                int id = Resolve(raw);
                items.Add(raw.Role + ":" + Num(raw.Level) + ":" + (id >= 0 ? Num(id) : "?" + raw.Text));
            }
            items.Sort(StringComparer.Ordinal);
            return "[" + string.Join(",", items) + "]";
        }

        // ---- relações importadas do effects.txt (FR-5, FR-11, PLAN-0014 4.8) --------------------------------------------

        // As refs que a fonte dá a cada skill do catálogo, na ordem do arquivo: as linhas específicas e depois o fallback
        // das linhas `skill`. ToTarget e Release não vêm da fonte.
        SortedDictionary<int, List<RawRef>> ImportedRefs()
        {
            var result = new SortedDictionary<int, List<RawRef>>();
            foreach (var skill in _imported.Relations.Where(r => r.Role != RoEffectsTxtRole.Caster).GroupBy(r => r.SkillId))
            {
                if (!KnownSourceSkill(skill.Key)) continue;
                bool hasHit = skill.Any(r => r.Role == RoEffectsTxtRole.Hit);
                // Qualquer linha `struck`, `used` ou `ground`, de qualquer lado e mesmo com -1, dispensa o `effectId` (D30).
                bool hasStruckUsedOrGround = skill.Any(r => r.Role == RoEffectsTxtRole.StruckCaster || r.Role == RoEffectsTxtRole.StruckTarget
                    || r.Role == RoEffectsTxtRole.UsedCaster || r.Role == RoEffectsTxtRole.UsedTarget
                    || r.Role == RoEffectsTxtRole.GroundCell || r.Role == RoEffectsTxtRole.GroundCaster);
                var refs = new List<RawRef>();
                var given = new HashSet<SkillEffectRole>();   // papéis que as linhas específicas já dão

                void Add(SkillEffectRole role, RoEffectsTxtRelation r)
                {
                    if (r.EffectId >= 0) refs.Add(new RawRef { Role = role, Text = Num(r.EffectId), Number = r.EffectId, Line = r.Line, Source = DataSource.Imported });
                }

                void Give(SkillEffectRole role, RoEffectsTxtRelation r)
                {
                    given.Add(role);
                    Add(role, r);
                }

                foreach (RoEffectsTxtRelation r in skill)
                {
                    switch (r.Role)
                    {
                        case RoEffectsTxtRole.Hit: Give(SkillEffectRole.Hit, r); break;
                        case RoEffectsTxtRole.StruckCaster:
                        case RoEffectsTxtRole.UsedCaster:
                        case RoEffectsTxtRole.GroundCaster: Give(SkillEffectRole.Caster, r); break;
                        case RoEffectsTxtRole.StruckTarget: Give(SkillEffectRole.Target, r); break;
                        case RoEffectsTxtRole.UsedTarget: Give(SkillEffectRole.Success, r); break;   // D34
                        case RoEffectsTxtRole.GroundCell: Give(SkillEffectRole.Ground, r); break;
                        case RoEffectsTxtRole.Cast:
                            if (r.EffectId < 0) ListHiddenCastAura(r);
                            else if (r.EffectId != ElementCastAura) Add(SkillEffectRole.Casting, r);
                            break;
                        case RoEffectsTxtRole.Skill:
                            if (r.SkillWhen == "successEffectId") Add(SkillEffectRole.Success, r);
                            else if (r.SkillWhen == "beforeHitEffectId" && !hasHit) Add(SkillEffectRole.BeforeHit, r);   // D29
                            break;
                    }
                }

                foreach (RoEffectsTxtRelation r in skill)
                {
                    if (r.Role != RoEffectsTxtRole.Skill) continue;
                    SkillEffectRole role;
                    switch (r.SkillWhen)
                    {
                        case "successEffectId":
                        case "beforeHitEffectId": continue;
                        case "hitEffectId":
                            if (hasHit) continue;   // D29
                            role = SkillEffectRole.Hit;
                            break;
                        case "beginCastEffectId": role = SkillEffectRole.Casting; break;
                        case "effectIdOnCaster": role = SkillEffectRole.Caster; break;
                        case "effectId":
                            if (hasStruckUsedOrGround) continue;   // D30
                            role = SkillEffectRole.Target;
                            break;
                        case "groundEffectId": role = SkillEffectRole.Ground; break;
                        default:
                            _report.AddProblem(SectionImport, "effects.txt line " + Num(r.Line) + ": skill " + NameOf(r.SkillId) + " has unknown when '" + r.SkillWhen + "'");
                            continue;
                    }
                    if (!given.Contains(role)) Add(role, r);
                    // O effectId toca no alvo com dano (Target) e sem dano (Success); nunca os dois no mesmo pacote (D34).
                    if (role == SkillEffectRole.Target && !given.Contains(SkillEffectRole.Success)) Add(SkillEffectRole.Success, r);
                }

                if (refs.Count > 0) result[skill.Key] = refs;
            }
            return result;
        }

        bool KnownSourceSkill(int skillId)
        {
            if (_records.ContainsKey(skillId)) return true;
            if (_unknownSourceSkills.Add(skillId))
                _report.AddProblem(SectionImport, "effects.txt skill " + Num(skillId) + " is not in the catalog");
            return false;
        }

        // `cast -1` diz que a skill não tem aura; a flag é autorada (FR-2), a importação só aponta a diferença.
        void ListHiddenCastAura(RoEffectsTxtRelation r)
        {
            if ((_records[r.SkillId].Flags & SkillFlags.HideCastAura) == 0)
                _report.AddConflict("cast aura " + NameOf(r.SkillId) + ": effects.txt line " + Num(r.Line) + " gives none, HideCastAura is clear");
        }

        // Precedência por (skill, papel): o importado vence o decodificado, o autorado vence os dois (D15, D28).
        void ApplyImportedRefs(SortedDictionary<int, PendingRow> final, Dictionary<int, PendingRow> authored)
        {
            foreach (var kv in ImportedRefs())
            {
                int id = kv.Key;
                authored.TryGetValue(id, out PendingRow a);
                if (!final.TryGetValue(id, out PendingRow p)) final[id] = p = new PendingRow { Source = DataSource.Imported };
                List<RawRef> own = a == null ? new List<RawRef>() : a.Refs.ToList();

                var taken = new HashSet<SkillEffectRole>();   // papéis em que o importado entra
                foreach (var role in kv.Value.GroupBy(r => r.Role))
                {
                    if (a != null && (a.SkillNone || a.NoneRoles.Contains(role.Key) || own.Any(r => r.Role == role.Key)))
                    {
                        List<RawRef> mine = own.Where(r => r.Role == role.Key).ToList();
                        if (RoleSignature(mine) != RoleSignature(role))
                        {
                            if (!a.RoleAt.TryGetValue(role.Key, out string at)) at = a.SkillNoneAt;
                            _report.AddConflict("skill effects " + NameOf(id) + " " + role.Key + ": authored " + RoleSignature(mine) + " (" + at +
                                                "), imported " + RoleSignature(role) + " (effects.txt " + Lines(role) + ")");
                        }
                        continue;
                    }

                    // Só sem linha autorada ainda há refs decodificadas aqui: as autoradas já substituíram a skill (D3).
                    List<RawRef> decoded = p.Refs.Where(r => r.Role == role.Key).ToList();
                    if (a == null && decoded.Count > 0)
                    {
                        if (RoleSignature(decoded) != RoleSignature(role))
                            _report.AddConflict("skill effects " + NameOf(id) + " " + role.Key + ": imported " + RoleSignature(role) +
                                                " (effects.txt " + Lines(role) + "), client " + RoleSignature(decoded));
                        p.Refs.RemoveAll(r => r.Role == role.Key);
                    }
                    taken.Add(role.Key);
                }
                if (taken.Count == 0) continue;

                foreach (RawRef raw in kv.Value)
                {
                    if (!taken.Contains(raw.Role)) continue;
                    int twice = own.FindIndex(r => Resolve(r) == raw.Number);
                    if (twice >= 0)
                        _report.AddConflict("skill effects " + NameOf(id) + ": effect " + Num(raw.Number) + " plays twice, authored " + own[twice].Role +
                                            " and imported " + raw.Role + " (effects.txt line " + Num(raw.Line) + ")");
                    p.Refs.Add(raw);
                    _usedLines.Add(raw.Line);
                    _result.Provenance.AddSkill(id, RoAuthoredAt.OfImported("skill-effects " + raw.Role, raw.Line, _imported.Revision));
                }
                if (a == null) p.Source = DataSource.Imported;
                p.ToCheck = true;
            }
        }

        // Os ids de um papel (com @nível quando há), em ordem ordinal; sem refs é `none`.
        string RoleSignature(IEnumerable<RawRef> refs)
        {
            var items = new List<string>();
            foreach (RawRef raw in refs)
            {
                int id = Resolve(raw);
                items.Add((id >= 0 ? Num(id) : "?" + raw.Text) + (raw.Level > 0 ? "@" + Num(raw.Level) : ""));
            }
            if (items.Count == 0) return "none";
            items.Sort(StringComparer.Ordinal);
            return "[" + string.Join(",", items) + "]";
        }

        static string Lines(IEnumerable<RawRef> refs)
        {
            return "line " + string.Join(", ", refs.Select(r => r.Line).Distinct().Select(Num));
        }

        // `caster` é a exceção do padrão por golpe; a faixa autorada vence por skill.
        void ApplyImportedPerBlow(SortedDictionary<int, int> exceptions, Dictionary<int, string> authoredAt)
        {
            foreach (RoEffectsTxtRelation r in _imported.Relations)
            {
                if (r.Role != RoEffectsTxtRole.Caster || !KnownSourceSkill(r.SkillId)) continue;
                if (exceptions.TryGetValue(r.SkillId, out int authored))
                {
                    if (authored != r.EffectId)
                        ListGlobalDivergence("per-blow " + NameOf(r.SkillId), authored, authoredAt[r.SkillId], r.EffectId, r.Line);
                }
                else if (r.EffectId != DefaultCasterEffect)
                {
                    exceptions[r.SkillId] = r.EffectId;
                    _usedLines.Add(r.Line);
                    CheckImportedEffect(r.EffectId, r.Line);
                }
            }
        }

        // `unit`: tipo de unidade de chão para efeito; a linha autorada (mesmo `none`) vence por tipo.
        void ApplyImportedUnits(SortedDictionary<int, int> units, Dictionary<int, string> authoredAt)
        {
            foreach (RoEffectsTxtUnit unit in _imported.Units)
            {
                if (unit.Once) _report.AddProblem(SectionImport, "effects.txt line " + Num(unit.Line) + ": unit " + Num(unit.UnitType) + " once is not supported");
                if (units.TryGetValue(unit.UnitType, out int authored))
                {
                    if (authored != unit.EffectId)
                        ListGlobalDivergence("ground unit " + Num(unit.UnitType), authored, authoredAt[unit.UnitType], unit.EffectId, unit.Line);
                }
                else if (unit.EffectId >= 0)
                {
                    units[unit.UnitType] = unit.EffectId;
                    _usedLines.Add(unit.Line);
                    CheckImportedEffect(unit.EffectId, unit.Line);
                }
            }
        }

        void ListGlobalDivergence(string key, int authored, string authoredAt, int imported, int line)
        {
            _report.AddConflict(key + ": authored " + (authored >= 0 ? Num(authored) : "none") + " (" + authoredAt + "), imported " +
                                (imported >= 0 ? Num(imported) : "none") + " (effects.txt line " + Num(line) + ")");
        }

        void CheckImportedEffect(int effectId, int line)
        {
            if (effectId >= 0 && !_entryIds.Contains(effectId))
                _report.AddProblem(SectionEffectIds, "effects.txt line " + Num(line) + ": effect " + Num(effectId));
        }

        // ---- globals (FR-5) -------------------------------------------------------------------------------------------

        void BuildGlobals()
        {
            var units = new SortedDictionary<int, int>();
            var exceptions = new SortedDictionary<int, int>();
            var damageTypes = new SortedSet<int>();
            var unitAt = new Dictionary<int, string>();
            var hiddenUnits = new HashSet<int>();
            var exceptionAt = new Dictionary<int, string>();
            int[] aura = _result.CastAuraByElement;

            foreach (var row in _authored.Globals)
            {
                switch (row.Kind)
                {
                    case "unit":
                    {
                        int effect = GlobalEffect(row);
                        if (row.KeyNumber >= 0)
                        {
                            units[row.KeyNumber] = effect;
                            unitAt[row.KeyNumber] = Where("globals", row);
                            if (row.Effect != null && row.Effect.IsNone) hiddenUnits.Add(row.KeyNumber);
                        }
                        break;
                    }
                    case "aura":
                    {
                        int effect = GlobalEffect(row);
                        if (row.KeyNumber < 0 || row.KeyNumber >= aura.Length)
                            _report.AddProblem(SectionGlobals, Where("globals", row) + ": element " + row.Key + " is outside 0.." + Num(aura.Length - 1));
                        else aura[row.KeyNumber] = effect;
                        break;
                    }
                    case "lockon":
                        _result.LockOnEffect = GlobalEffect(row);
                        break;
                    case "cellmarker":
                        _result.CellMarkerEffect = GlobalEffect(row);
                        break;
                    case "perblow":
                        _result.PerBlow.DefaultEffect = GlobalEffect(row);
                        break;
                    case "perblow-except":
                    {
                        int effect = GlobalEffect(row);
                        foreach (int id in ResolveSkills(row.KeySkill, "globals", row))
                        {
                            if (exceptions.ContainsKey(id)) continue;
                            exceptions[id] = effect;
                            exceptionAt[id] = Where("globals", row);
                        }
                        break;
                    }
                    case "perblow-damagetype":
                        if (row.KeyNumber < 0 || row.KeyNumber > byte.MaxValue)
                            _report.AddProblem(SectionGlobals, Where("globals", row) + ": damage type '" + row.Key + "' is not 0..255");
                        else damageTypes.Add(row.KeyNumber);
                        break;
                }
            }

            if (_imported != null)
            {
                ApplyImportedPerBlow(exceptions, exceptionAt);
                ApplyImportedUnits(units, unitAt);
            }

            // Um `unit` autorado `none` é o tipo sem desenho (D38): fica com o efeito -1. Um nome sem id não entra.
            _result.GroundUnits = units.Where(kv => kv.Value >= 0 || hiddenUnits.Contains(kv.Key)).Select(kv => new GroundUnitEffect { UnitType = kv.Key, EffectId = kv.Value }).ToArray();
            _result.PerBlow.ExceptSkills = exceptions.Keys.ToArray();
            _result.PerBlow.ExceptEffects = exceptions.Values.ToArray();
            _result.PerBlow.DamageTypes = damageTypes.Select(t => (byte)t).ToArray();
        }

        // The effect id a global row names: -1 for `none`, for an empty cell and (listed) for a name without an id.
        int GlobalEffect(RoGlobalRow row)
        {
            RoEffectRef effect = row.Effect;
            if (effect == null || effect.IsNone) return -1;
            int id = effect.IsNumber ? effect.Number : (_effectIds.TryGetValue(effect.Text, out int named) ? named : -1);
            string where = Where("globals", row);
            if (id < 0)
                _report.AddProblem(SectionUnresolved, where + ": " + effect.Text);
            else if (!_entryIds.Contains(id))
                _report.AddProblem(SectionEffectIds, where + ": effect " + Num(id));
            return id;
        }

        // ---- famílias de procedurais (FR-8, FR-10, PLAN-0014 4.5) ------------------------------------------------------

        // Classifica os ids usados (skills e globais) sem entrada, e os importados que esperam o porte, uma linha por grupo.
        void BuildFamilies()
        {
            ListFamilyOverlaps();

            var used = new SortedSet<int>(_result.SkillEffectRefs.Select(r => r.EffectId));
            used.UnionWith(_result.GroundUnits.Select(u => u.EffectId));
            used.UnionWith(_result.CastAuraByElement);
            used.UnionWith(_result.PerBlow.ExceptEffects);
            used.Add(_result.LockOnEffect);
            used.Add(_result.CellMarkerEffect);
            used.Add(_result.PerBlow.DefaultEffect);

            var missing = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
            var inUse = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
            var noSource = new List<int>();

            void Add(SortedDictionary<string, List<int>> groups, string family, int id)
            {
                if (!groups.TryGetValue(family, out var ids)) groups[family] = ids = new List<int>();
                ids.Add(id);
            }

            // Um id cujas partes são todas Sound não tem desenho: entra como um id sem entrada (PLAN-0014 4.9).
            var soundOnly = new HashSet<int>(_result.Effects.Where(IsSoundOnly).Select(e => e.Id));
            foreach (int id in used)
            {
                if (id < 0 || (_entryIds.Contains(id) && !soundOnly.Contains(id))) continue;
                string family = FamilyOf(id);
                if (family == null) noSource.Add(id);
                else Add(missing, family, id);
            }
            // A entrada importada de um id de família ainda não registrada é a versão em uso até o porte; o id usado só com
            // som já saiu acima como pendente.
            foreach (EffectEntry entry in _result.Effects)
            {
                if (entry.Source != DataSource.Imported || (soundOnly.Contains(entry.Id) && used.Contains(entry.Id))) continue;
                string family = FamilyOf(entry.Id);
                if (family != null && !IsRegistered(family)) Add(inUse, family, entry.Id);
            }

            foreach (string family in missing.Keys.Union(inUse.Keys).OrderBy(f => f, StringComparer.Ordinal))
            {
                if (missing.TryGetValue(family, out var ids))
                    _report.AddProblem(SectionFamilies, IsRegistered(family)
                        ? "registered without entry, " + family + " " + IdList(ids) + " (missing effects/procedural-" + family + ".csv row)"
                        : "pending " + family + " " + IdList(ids));
                if (inUse.TryGetValue(family, out var imported))
                    _report.AddProblem(SectionFamilies, "imported in use, pending " + family + " " + IdList(imported));
            }
            if (noSource.Count > 0) _report.AddProblem(SectionFamilies, "no source " + IdList(noSource));
        }

        // Uma entrada sem partes não conta: ela já sai em "ids usados sem partes".
        bool IsSoundOnly(EffectEntry entry)
        {
            if (entry.PartCount <= 0) return false;
            for (int i = entry.FirstPart; i < entry.FirstPart + entry.PartCount; i++)
                if (_result.EffectParts[i].Kind != EffectPartKind.Sound) return false;
            return true;
        }

        // A primeira linha de families/ que contém o id vence; null quando nenhuma o contém.
        string FamilyOf(int id)
        {
            foreach (RoFamilyRow row in _authored.Families)
                if (id >= row.First && id <= row.Last) return row.Family;
            return null;
        }

        bool IsRegistered(string family) { return _familyExists != null && _familyExists(family); }

        void ListFamilyOverlaps()
        {
            IReadOnlyList<RoFamilyRow> rows = _authored.Families;
            for (int i = 1; i < rows.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    int first = Math.Max(rows[i].First, rows[j].First), last = Math.Min(rows[i].Last, rows[j].Last);
                    if (first > last || string.Equals(rows[i].Family, rows[j].Family, StringComparison.Ordinal)) continue;
                    _report.AddProblem(SectionAuthored, Where("families", rows[i]) + ": effect " + Num(first) +
                        (last > first ? "-" + Num(last) : "") + " is already of family '" + rows[j].Family + "' (" +
                        Where("families", rows[j]) + "); the first row wins");
                }
            }
        }

        static string IdList(List<int> ids) { return "(" + Num(ids.Count) + "): " + string.Join(", ", ids.Select(Num)); }

        // ---- seção de importação da listagem (FR-8, FR-11, PLAN-0014 4.5) ----------------------------------------------

        // As divergências (conflitos), `unit once`, `wav=` de part/ring e as skills fora do catálogo são listadas onde acontecem.
        void BuildImportReport()
        {
            if (_imported != null)
            {
                _report.ImportRevision = _imported.Revision;
                ListLineCounts();
                ListUnsupportedTypes();
                ListUnhandledParameters();
                ListUnsupportedStrAndWav();
                foreach (string repeated in _imported.Repeated) _report.AddProblem(SectionImport, "repeated key, " + repeated);
                foreach (string problem in _imported.Problems) _report.AddProblem(SectionImport, "malformed line, " + problem);
                ListUnusedLineAssets();
            }
            _report.ImportSummary.Add("effect entries by origin: " + ByOrigin(source => _result.Effects.Count(e => e.Source == source)));
            _report.ImportSummary.Add("skill effect refs by origin: " + ByOrigin(source => _refsBySource[(int)source]));
            ListUnitTypes();
        }

        static string ByOrigin(Func<DataSource, int> count)
        {
            var origins = new[] { DataSource.Data, DataSource.Imported, DataSource.Lead, DataSource.Server, DataSource.Unknown };
            return string.Join(", ", origins.Select(o => o + " " + Num(count(o))));
        }

        // Lidas: toda linha do tipo. Usadas: as que deram uma parte, uma duração, uma ref, uma exceção ou uma unidade.
        void ListLineCounts()
        {
            var used = new Dictionary<string, int>(StringComparer.Ordinal);

            void Use(string type, int count)
            {
                used.TryGetValue(type, out int total);
                used[type] = total + count;
            }

            bool Imported(int id) => !_authoredEffectIds.Contains(id);

            foreach (var kv in _imported.Strs.Where(kv => Imported(kv.Key))) Use("str", kv.Value.Count);
            foreach (var kv in _imported.Wavs.Where(kv => Imported(kv.Key))) Use("wav", kv.Value.Count);
            Use("length", _imported.LengthTicks.Keys.Count(id => Imported(id) && _imported.Strs.ContainsKey(id)));
            foreach (var kv in _imported.Rows.Where(kv => Imported(kv.Key)))
                foreach (RoEffectRow row in kv.Value)
                    Use(row.Kind == RoEffectRowKind.Quake ? "func" : row.Kind.ToString().ToLowerInvariant(), 1);
            foreach (var line in _imported.Relations.Where(r => _usedLines.Contains(r.Line)).GroupBy(r => r.Line))
                Use(LineType(line.First().Role), 1);
            Use("unit", _imported.Units.Count(u => _usedLines.Contains(u.Line)));

            foreach (var kv in _imported.LineCounts.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                used.TryGetValue(kv.Key, out int count);
                _report.ImportSummary.Add("lines " + kv.Key + ": read " + Num(kv.Value) + ", used " + Num(count));
            }
        }

        static string LineType(RoEffectsTxtRole role)
        {
            switch (role)
            {
                case RoEffectsTxtRole.StruckCaster:
                case RoEffectsTxtRole.StruckTarget: return "struck";
                case RoEffectsTxtRole.UsedCaster:
                case RoEffectsTxtRole.UsedTarget: return "used";
                case RoEffectsTxtRole.GroundCell:
                case RoEffectsTxtRole.GroundCaster: return "ground";
                default: return role.ToString().ToLowerInvariant();
            }
        }

        // `wav listener` está em UnsupportedCounts mas é um parâmetro, listado por id; por isso não tem primeira linha.
        void ListUnsupportedTypes()
        {
            foreach (var kv in _imported.UnsupportedFirstLines.OrderBy(k => k.Key, StringComparer.Ordinal))
                _report.AddProblem(SectionImport, "unsupported line type " + kv.Key + ": " + Num(_imported.UnsupportedCounts[kv.Key]) +
                                                  " (first line " + Num(kv.Value) + ")");
        }

        // EffectRowData.Unhandled de toda linha da fonte, por nome: fora da referência ou com um valor que o player não desenha.
        void ListUnhandledParameters()
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (RoEffectRow row in _imported.Rows.Values.SelectMany(rows => rows))
            {
                foreach (string item in RoEffectRowParser.ToData(row, new List<string>(), new List<string>()).Unhandled)
                {
                    string name = item.Substring(0, item.IndexOf('='));
                    counts.TryGetValue(name, out int count);
                    counts[name] = count + 1;
                }
            }
            foreach (var kv in counts)
                _report.AddProblem(SectionImport, (RoEffectRowParser.KnownParameters.Contains(kv.Key) ? "unhandled value of parameter " : "unknown parameter ") +
                                                  kv.Key + ": " + Num(kv.Value) + " lines");
        }

        void ListUnsupportedStrAndWav()
        {
            void List(int id, string text) => _report.AddProblem(SectionImport, "effect " + Num(id) + ": " + text);
            string Draw(int from, int to) => " draw " + Num(from) + "-" + Num(to) + ", variant " + Num(from) + " used";

            foreach (RoEffectsTxtStr str in _imported.Strs.OrderBy(kv => kv.Key).SelectMany(kv => kv.Value))
            {
                if (str.RandomTo > 0) List(str.EffectId, "str" + Draw(str.RandomFrom, str.RandomTo));
                if (str.TextureFolder.Length > 0) List(str.EffectId, "str texture folder '" + str.TextureFolder + "' is not supported");
                if (str.Once) List(str.EffectId, "str once is not supported");
                if (str.Hold) List(str.EffectId, "str hold is not supported");
            }
            foreach (RoEffectsTxtWav wav in _imported.Wavs.OrderBy(kv => kv.Key).SelectMany(kv => kv.Value))
            {
                if (wav.RandomTo > 0) List(wav.EffectId, "wav" + Draw(wav.RandomFrom, wav.RandomTo));
                if (wav.Listener) List(wav.EffectId, "wav listener is not supported");
            }
        }

        // O asset de linha de um id autorado é gerado mas nenhuma parte da tabela o referencia (D22).
        void ListUnusedLineAssets()
        {
            var ids = _imported.Rows.Keys.Where(_authoredEffectIds.Contains).OrderBy(i => i).ToList();
            int assets = ids.Sum(id => _imported.Rows[id].Count);
            _report.ImportSummary.Add("unused line assets (authored id): " + Num(assets) +
                                      (ids.Count > 0 ? ", effects " + string.Join(", ", ids.Select(Num)) : ""));
        }

        // Conferência, não filtro: os tipos `unit` da fonte e de globals/ contra os UNT_ do Hercules.
        void ListUnitTypes()
        {
            var types = new SortedSet<int>(_authored.Globals.Where(g => g.Kind == "unit" && g.KeyNumber >= 0).Select(g => g.KeyNumber));
            if (_imported != null) types.UnionWith(_imported.Units.Select(u => u.UnitType));
            if (types.Count == 0) return;
            if (_units == null)
            {
                _report.AddProblem(SectionImport, "unit types not checked: no Hercules skill.h");
                return;
            }
            foreach (int type in types)
            {
                if (!_units.TryGetNames(type, out IReadOnlyList<string> names))
                    _report.AddProblem(SectionImport, "unit type " + Num(type) + " has no UNT_ in Hercules");
                else if (names.Count > 1)
                    _report.AddProblem(SectionImport, "unit type " + Num(type) + " collision: " + string.Join(", ", names));
                else _report.ImportSummary.Add("unit type " + Num(type) + ": " + names[0]);
            }
        }

        // ---- coverage (FR-5, FR-8, D7) --------------------------------------------------------------------------------

        // Every NPC_* skill of the server db and every skill a covered job lists needs a row or `none`; another skill without one answers Missing.
        void BuildCoverage()
        {
            int missing = 0;
            foreach (JobRecord job in _result.Jobs)
            {
                if (!job.Covered) continue;
                var seen = new HashSet<int>();
                for (int i = 0; i < job.SkillCount; i++)
                {
                    int id = _result.SkillIdsByJob[job.FirstSkill + i];
                    if (_skillsWithRow.Contains(id) || !seen.Add(id)) continue;
                    _report.AddProblem(SectionCoverage, job.Name + ": " + NameOf(id));
                    missing++;
                }
            }
            if (_server != null)
            {
                var seen = new HashSet<int>();
                foreach (var skill in _server.Skills.OrderBy(s => s.Id))
                {
                    if (skill.Name == null || !skill.Name.StartsWith("NPC_", StringComparison.Ordinal)) continue;
                    if (_skillsWithRow.Contains(skill.Id) || !seen.Add(skill.Id)) continue;
                    _report.AddProblem(SectionCoverage, "NPC_*: " + NameOf(skill.Id));
                    missing++;
                }
            }
            _report.MissingInCovered = missing;
        }

        // ---- refusal messages (FR-6) ----------------------------------------------------------------------------------

        void BuildMessages()
        {
            var byKey = new Dictionary<string, RoMessageRow>(StringComparer.Ordinal);
            foreach (var row in _messages)
                if (row != null && row.Key != null && !byKey.ContainsKey(row.Key)) byKey[row.Key] = row;

            var result = new Dictionary<int, SkillMessage>();

            // The causes whose message key has the same name: cause from the server, key and text from the client.
            foreach (var cause in _causes)
            {
                if (!byKey.TryGetValue(cause.MsiKey, out var message)) continue;
                result[cause.Number] = new SkillMessage
                {
                    Cause = cause.Number,
                    CauseName = cause.FullName,
                    Key = message.Key,
                    Texts = CopyTexts(message),
                    Source = DataSource.Server,
                };
            }

            // Authored refusal rows map the other causes or replace a same-name mapping.
            foreach (var row in _authored.Refusals)
            {
                if (string.IsNullOrEmpty(row.MsiKey)) continue;
                if (!TryCause(row, out int number, out string causeName))
                {
                    _report.AddProblem(SectionAuthored, Where("refusals", row) + ": cause '" + row.Cause + "' is not a number or a known cause");
                    continue;
                }
                if (!byKey.TryGetValue(row.MsiKey, out var message))
                {
                    _report.AddProblem(SectionAuthored, Where("refusals", row) + ": message key '" + row.MsiKey + "' is not in the message table");
                    continue;
                }
                if (result.TryGetValue(number, out var existing) && existing.Key != row.MsiKey)
                    _report.AddConflict("refusal " + causeName + ": authored key " + row.MsiKey + ", same-name key " + existing.Key);
                _result.Provenance.SetMessage(number, RoAuthoredAt.Of("refusals", row, "refusal"));
                result[number] = new SkillMessage
                {
                    Cause = number,
                    CauseName = causeName,
                    Key = message.Key,
                    Texts = CopyTexts(message),
                    Source = row.Source,
                    ToCheck = row.ToCheck,
                };
            }

            foreach (var m in result.Values.OrderBy(v => v.Cause))
                if (string.IsNullOrEmpty(m.Texts[(int)SkillLanguage.EnUs]))
                    _report.AddProblem(SectionRefusals, "cause " + Num(m.Cause) + " " + m.CauseName + " (" + m.Key + ") has no en-US text");

            // The listing keeps the causes that have no message after the authored rows were applied.
            foreach (var cause in _causes)
                if (!result.ContainsKey(cause.Number))
                    _report.AddProblem(SectionRefusals, "cause " + Num(cause.Number) + " " + cause.FullName + " has no message key (unmapped)");

            _result.Messages = result.Values.OrderBy(m => m.Cause).ToArray();
        }

        bool TryCause(RoRefusalRow row, out int number, out string name)
        {
            number = -1;
            name = row.HerculesName;
            if (RoSkillRef.IsDigits(row.Cause) && int.TryParse(row.Cause, NumberStyles.None, CultureInfo.InvariantCulture, out number))
            {
                foreach (var c in _causes)
                    if (c.Number == number) { name = c.FullName; return true; }
                if (string.IsNullOrEmpty(name)) name = "USESKILL_FAIL_" + Num(number);
                return true;
            }
            foreach (var c in _causes)
            {
                if (string.Equals(c.Name, row.Cause, StringComparison.Ordinal) || string.Equals(c.FullName, row.Cause, StringComparison.Ordinal)
                    || (!string.IsNullOrEmpty(row.HerculesName) && string.Equals(c.FullName, row.HerculesName, StringComparison.Ordinal)))
                {
                    number = c.Number;
                    name = c.FullName;
                    return true;
                }
            }
            return false;
        }

        static string[] CopyTexts(RoMessageRow row)
        {
            var texts = new[] { "", "", "", "" };
            if (row.Texts != null)
                for (int i = 0; i < texts.Length && i < row.Texts.Length; i++) texts[i] = row.Texts[i] ?? "";
            return texts;
        }

        static string Num(int n) { return n.ToString(CultureInfo.InvariantCulture); }

        // ---- constants (FR-7) -----------------------------------------------------------------------------------------

        void BuildConstants()
        {
            var byKey = new Dictionary<SkillConstantKey, SkillConstant>();
            foreach (var row in _authored.Constants)
            {
                if (byKey.ContainsKey(row.Key)) continue;
                var c = new SkillConstant { Key = row.Key, Source = row.Source, ToCheck = row.ToCheck };
                if (TryColour(row.Value, out Color32 colour)) c.Colour = colour;
                else if (float.TryParse(row.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float number)) c.Number = number;
                else
                {
                    _report.AddProblem(SectionAuthored, Where("constants", row) + ": '" + row.Value + "' is not a number or a colour");
                    continue;
                }
                byKey[row.Key] = c;
                _result.Provenance.SetConstant(row.Key, RoAuthoredAt.Of("constants", row, "constant " + row.Key));
            }
            foreach (SkillConstantKey key in Enum.GetValues(typeof(SkillConstantKey)))
                if (!byKey.ContainsKey(key)) _report.AddProblem(SectionConstants, "no constant row for " + key);
            _result.Constants = byKey.Values.OrderBy(c => (int)c.Key).ToArray();
        }

        static bool TryColour(string text, out Color32 colour)
        {
            colour = default;
            if (text == null || text.Length != 9 || text[0] != '#') return false;
            var v = new byte[4];
            for (int i = 0; i < 4; i++)
                if (!byte.TryParse(text.Substring(1 + i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v[i])) return false;
            colour = new Color32(v[0], v[1], v[2], v[3]);
            return true;
        }
    }
}
