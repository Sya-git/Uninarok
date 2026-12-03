using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Uninarok.Audio;
using UnityEngine;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Merges the decoded client tables, the server db and the authored CSVs into the content of the six skill assets
    /// (PLAN-0014 4.5). This part builds the catalog, the job table, the flags, the motions, the refusal messages and the
    /// constants (FR-2, FR-3, FR-6, FR-7, FR-8); the effect table and the skill-to-effect table come with T4.3, so their
    /// arrays stay empty here. Authored values win over decoded ones by key; a decoded value that differs is listed as a
    /// conflict on every run (D3) and never written back. Pure: no Unity API besides <see cref="Color32"/>.
    /// </summary>
    public sealed class RoSkillDataBuilder
    {
        const string SectionAuthored = "authored rows";
        const string SectionCatalog = "catalog";
        const string SectionJobs = "jobs";
        const string SectionMotions = "motions";
        const string SectionActorStates = "actor states without an action";
        const string SectionRefusals = "refusals";
        const string SectionConstants = "constants";

        static readonly CasterKind[] Casters = { CasterKind.Player, CasterKind.Doram, CasterKind.Monster };

        readonly RoSkillClientTables _client;
        readonly IReadOnlyList<RoMessageRow> _messages;
        readonly RoSkillDb _server;
        readonly RoSkillAuthored _authored;
        readonly IReadOnlyList<RoUseSkillFailCause> _causes;
        readonly RoSkillDataResult _result = new RoSkillDataResult();
        readonly RoSkillDataReport _report;

        readonly Dictionary<int, SkillRecord> _records = new Dictionary<int, SkillRecord>();
        readonly Dictionary<string, int> _idByName = new Dictionary<string, int>(StringComparer.Ordinal);
        List<int> _sortedIds;

        RoSkillDataBuilder(RoSkillClientTables client, IReadOnlyList<RoMessageRow> messages, RoSkillDb server,
                           RoSkillAuthored authored, IReadOnlyList<RoUseSkillFailCause> causes)
        {
            _client = client;
            _messages = messages ?? Array.Empty<RoMessageRow>();
            _server = server;
            _authored = authored;
            _causes = causes ?? Array.Empty<RoUseSkillFailCause>();
            _report = _result.Report;
        }

        /// <summary>
        /// Builds the content of the assets. <paramref name="sounds"/> and <paramref name="effectKeyExists"/> are used by the effect
        /// table (T4.3) and may be null until then; <paramref name="causes"/> is the list of <c>enum useskill_fail_cause</c>
        /// (<see cref="RoClifFailCauses"/>), null when clif.h is not available.
        /// </summary>
        public static RoSkillDataResult Build(RoSkillClientTables client, IReadOnlyList<RoMessageRow> messages, RoSkillDb server,
                                              RoSkillAuthored authored, ISoundLookup sounds, Func<string, bool> effectKeyExists,
                                              IReadOnlyList<RoUseSkillFailCause> causes = null)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (authored == null) throw new ArgumentNullException(nameof(authored));
            var builder = new RoSkillDataBuilder(client, messages, server, authored, causes);
            builder.Run();
            return builder._result;
        }

        void Run()
        {
            foreach (RoSkillCsvIssue issue in _authored.Issues) _report.AddProblem(SectionAuthored, issue.ToString());

            BuildCatalog();
            BuildJobs();
            BuildMotions();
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
            _report.ToCheckRows = check;
            _report.SkillCount = _result.Skills.Length;
            _report.JobCount = _result.Jobs.Length;
            _report.MotionRowCount = _result.MotionRows.Length;
            _report.MessageCount = _result.Messages.Length;
            _report.ConstantCount = _result.Constants.Length;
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
            _result.Skills = _sortedIds.Select(i => _records[i]).ToArray();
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
                    r.Flags = Set(r.Flags, SkillFlags.HideName, row.HideName);
                    r.Flags = Set(r.Flags, SkillFlags.HideCastBar, row.HideCastBar);
                    r.Flags = Set(r.Flags, SkillFlags.HideCastAura, row.HideCastAura);
                    r.Flags = Set(r.Flags, SkillFlags.Guild, row.Guild);
                    r.Flags = Set(r.Flags, SkillFlags.FreeCastNormal, row.FreeCastNormal);
                    r.Flags = Set(r.Flags, SkillFlags.FreeCastReduced, row.FreeCastReduced);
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
            foreach (int id in names.Keys.OrderBy(i => i))
            {
                bool hasList = _client.TreeByJob.TryGetValue(id, out int[] list);
                bool hasParent = _client.JobParent.TryGetValue(id, out int parent);
                if (!hasList && !hasParent) continue;
                var job = new JobRecord { Job = id, Name = names[id], Parent = hasParent ? parent : -1, FirstSkill = skillIds.Count };
                if (hasList)
                {
                    skillIds.AddRange(list);
                    job.SkillCount = list.Length;
                }
                jobs.Add(job);
            }

            var known = new HashSet<int>(jobs.Select(j => j.Job));
            foreach (var row in _authored.CoveredJobs)
            {
                if (_client.JobIds.TryGetValue(row.Job, out int id) && known.Contains(id)) covered.Add(id);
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
                }
            }
        }

        string NameOf(int skillId)
        {
            return _records.TryGetValue(skillId, out var r) ? r.IdName : skillId.ToString(CultureInfo.InvariantCulture);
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
