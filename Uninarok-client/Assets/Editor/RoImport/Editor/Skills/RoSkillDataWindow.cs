using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Editor.Skills
{
    /// <summary>
    /// Read-only viewer of the skill data (PLAN-0014 4.6; SPEC-0014 FR-9): one tab per table, a filter on id, name, job, source and
    /// "to check", and for a selected skill, job or effect its parent, jobs, catalog line, motions, effect refs with each part's asset
    /// and cue, and the authored file and line of each value. The data is built with <see cref="RoSkillDataImporter.Run"/> (write
    /// false) when the window opens or on Refresh; no asset is read or written. Edits go to the CSVs, then Import. Editor only.
    /// </summary>
    public sealed class RoSkillDataWindow : EditorWindow
    {
        const int MaxRows = 500;
        static readonly string[] TabNames = { "Skills", "Jobs", "Motions", "Effects", "Skill effects", "Messages", "Constants", "Report" };
        static readonly string[] Languages = { "en-US", "pt-BR", "es", "ko" };

        enum Kind { None, Skill, Job, Effect }

        struct Row
        {
            public string Text;
            public string Search;   // lower case: id, name, jobs, source
            public bool ToCheck;
            public int Id;          // exact-match key for a numeric filter, -1 when none
            public Kind Kind;
            public int Key;         // skill id, job id or effect id of the selection
        }

        RoSkillDataResult _data;
        string _error;
        int _tab;
        string _filter = "";
        bool _toCheckOnly;
        Vector2 _listScroll, _detailScroll;
        Kind _selKind;
        int _selKey;

        // Indexes built on Refresh.
        readonly Dictionary<int, int> _skillIndex = new Dictionary<int, int>();
        readonly Dictionary<int, int> _jobIndex = new Dictionary<int, int>();
        readonly Dictionary<int, int> _effectIndex = new Dictionary<int, int>();
        readonly Dictionary<int, List<int>> _jobsOfSkill = new Dictionary<int, List<int>>();
        readonly Dictionary<int, int> _effectRowOfSkill = new Dictionary<int, int>();
        readonly Dictionary<(int, CasterKind), int> _motionRow = new Dictionary<(int, CasterKind), int>();
        readonly List<Row> _rows = new List<Row>();
        bool _rowsDirty = true;

        public static void Open()
        {
            var window = GetWindow<RoSkillDataWindow>("Skill Data");
            window.minSize = new Vector2(640, 420);
            window.Show();
        }

        void OnEnable()
        {
            if (_data == null) EditorApplication.delayCall += RefreshIfOpen;
        }

        void RefreshIfOpen()
        {
            if (this != null && _data == null) Refresh();
        }

        void Refresh()
        {
            try
            {
                _data = RoSkillDataImporter.Run(write: false).Data;
                _error = null;
            }
            catch (Exception e)
            {
                _data = null;
                _error = e.Message;
                Debug.LogWarning("[RoSkillData] viewer: the skill data cannot be built: " + e.Message);
            }
            BuildIndexes();
            _selKind = Kind.None;
            _rowsDirty = true;
            Repaint();
        }

        void BuildIndexes()
        {
            _skillIndex.Clear(); _jobIndex.Clear(); _effectIndex.Clear();
            _jobsOfSkill.Clear(); _effectRowOfSkill.Clear(); _motionRow.Clear();
            if (_data == null) return;
            for (int i = 0; i < _data.Skills.Length; i++) _skillIndex[_data.Skills[i].Id] = i;
            for (int i = 0; i < _data.Effects.Length; i++) _effectIndex[_data.Effects[i].Id] = i;
            for (int i = 0; i < _data.SkillEffectRows.Length; i++) _effectRowOfSkill[_data.SkillEffectRows[i].SkillId] = i;
            for (int i = 0; i < _data.MotionRows.Length; i++) _motionRow[(_data.MotionRows[i].SkillId, _data.MotionRows[i].Caster)] = i;
            for (int j = 0; j < _data.Jobs.Length; j++)
            {
                JobRecord job = _data.Jobs[j];
                _jobIndex[job.Job] = j;
                for (int k = 0; k < job.SkillCount; k++)
                {
                    int idx = job.FirstSkill + k;
                    if (idx < 0 || idx >= _data.SkillIdsByJob.Length) continue;
                    int skill = _data.SkillIdsByJob[idx];
                    if (!_jobsOfSkill.TryGetValue(skill, out var list)) _jobsOfSkill[skill] = list = new List<int>();
                    if (!list.Contains(job.Job)) list.Add(job.Job);
                }
            }
        }

        // ---- GUI ----------------------------------------------------------------------------------------------------------

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70))) Refresh();
                int tab = GUILayout.Toolbar(_tab, TabNames, EditorStyles.toolbarButton);
                if (tab != _tab) { _tab = tab; _rowsDirty = true; _listScroll = Vector2.zero; }
            }

            if (_data == null)
            {
                EditorGUILayout.HelpBox(_error != null ? "The skill data cannot be built: " + _error : "Building the skill data... press Refresh if nothing appears.", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                string filter = EditorGUILayout.TextField("Filter", _filter);
                bool check = EditorGUILayout.ToggleLeft("only to check", _toCheckOnly, GUILayout.Width(100));
                if (filter != _filter || check != _toCheckOnly) { _filter = filter; _toCheckOnly = check; _rowsDirty = true; _listScroll = Vector2.zero; }
            }

            if (_tab == 7) { DrawReport(); return; }
            if (_rowsDirty) { CollectRows(); _rowsDirty = false; }

            float listHeight = _selKind == Kind.None ? position.height : Mathf.Max(120f, position.height * 0.45f);
            using (var scroll = new EditorGUILayout.ScrollViewScope(_listScroll, GUILayout.Height(listHeight - 50f)))
            {
                _listScroll = scroll.scrollPosition;
                int shown = Math.Min(_rows.Count, MaxRows);
                for (int i = 0; i < shown; i++)
                {
                    Row row = _rows[i];
                    bool selected = row.Kind != Kind.None && row.Kind == _selKind && row.Key == _selKey;
                    string text = (row.ToCheck ? "[check] " : "") + row.Text;
                    if (row.Kind == Kind.None) GUILayout.Label(text);
                    else if (GUILayout.Toggle(selected, text, EditorStyles.miniButtonLeft) && !selected) { _selKind = row.Kind; _selKey = row.Key; }
                }
                if (_rows.Count > shown) GUILayout.Label("... " + (_rows.Count - shown).ToString(CultureInfo.InvariantCulture) + " more, refine the filter");
                if (_rows.Count == 0) GUILayout.Label("(no rows)");
            }

            if (_selKind != Kind.None)
            {
                using (var scroll = new EditorGUILayout.ScrollViewScope(_detailScroll, EditorStyles.helpBox))
                {
                    _detailScroll = scroll.scrollPosition;
                    GUILayout.Label(Detail(), EditorStyles.wordWrappedLabel);
                }
            }
        }

        void DrawReport()
        {
            var lines = _data.Report.ToText().Split('\n');
            string f = _filter.Trim().ToLowerInvariant();
            using (var scroll = new EditorGUILayout.ScrollViewScope(_listScroll))
            {
                _listScroll = scroll.scrollPosition;
                int shown = 0, total = 0;
                foreach (string line in lines)
                {
                    if (f.Length > 0 && line.ToLowerInvariant().IndexOf(f, StringComparison.Ordinal) < 0) continue;
                    total++;
                    if (shown < MaxRows) { GUILayout.Label(line); shown++; }
                }
                if (total > shown) GUILayout.Label("... " + (total - shown).ToString(CultureInfo.InvariantCulture) + " more, refine the filter");
            }
        }

        // ---- rows ---------------------------------------------------------------------------------------------------------

        void CollectRows()
        {
            var all = new List<Row>();
            switch (_tab)
            {
                case 0: SkillRows(all); break;
                case 1: JobRows(all); break;
                case 2: MotionRows(all); break;
                case 3: EffectRows(all); break;
                case 4: SkillEffectRows(all); break;
                case 5: MessageRows(all); break;
                case 6: ConstantRows(all); break;
            }

            string f = _filter.Trim().ToLowerInvariant();
            bool numeric = f.Length > 0 && int.TryParse(f, NumberStyles.None, CultureInfo.InvariantCulture, out _);
            var exact = new List<Row>();
            var rest = new List<Row>();
            foreach (Row row in all)
            {
                if (_toCheckOnly && !row.ToCheck) continue;
                if (f.Length > 0 && row.Search.IndexOf(f, StringComparison.Ordinal) < 0) continue;
                if (numeric && row.Id.ToString(CultureInfo.InvariantCulture) == f) exact.Add(row); else rest.Add(row);
            }
            _rows.Clear();
            _rows.AddRange(exact);
            _rows.AddRange(rest);
        }

        static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }

        string SkillName(int id)
        {
            return _skillIndex.TryGetValue(id, out int i) ? _data.Skills[i].IdName : N(id);
        }

        string JobsListing(int skillId)
        {
            if (!_jobsOfSkill.TryGetValue(skillId, out var jobs)) return "";
            var sb = new StringBuilder();
            foreach (int job in jobs) sb.Append(sb.Length > 0 ? " " : "").Append(_data.Jobs[_jobIndex[job]].Name);
            return sb.ToString();
        }

        static string Where(RoAuthoredAt at) { return at == null ? "(no authored row)" : at.Where + " " + at.Source + (at.ToCheck ? " to check" : ""); }

        string AuthoredSummary(int skillId)
        {
            var list = _data.Provenance.ForSkill(skillId);
            if (list.Count == 0) return "(no authored row)";
            return list[0].Where + (list.Count > 1 ? " (+" + N(list.Count - 1) + ")" : "");
        }

        void SkillRows(List<Row> rows)
        {
            foreach (SkillRecord s in _data.Skills)
            {
                string name = s.Names != null && s.Names.Length > 0 ? s.Names[0] : "";
                string jobs = JobsListing(s.Id);
                string text = N(s.Id) + "  " + s.IdName + "  \"" + name + "\"  " + s.Flags + "  " + s.HideSource + "  | " + AuthoredSummary(s.Id);
                string search = (N(s.Id) + " " + s.IdName + " " + string.Join(" ", s.Names ?? new string[0]) + " " + jobs + " " + s.HideSource).ToLowerInvariant();
                rows.Add(new Row { Text = text, Search = search, ToCheck = s.HideToCheck, Id = s.Id, Kind = Kind.Skill, Key = s.Id });
            }
        }

        void JobRows(List<Row> rows)
        {
            foreach (JobRecord j in _data.Jobs)
            {
                string parent = _jobIndex.TryGetValue(j.Parent, out int p) ? _data.Jobs[p].Name : (j.Parent >= 0 ? N(j.Parent) : "-");
                string text = N(j.Job) + "  " + j.Name + "  parent " + parent + "  skills " + N(j.SkillCount) + (j.Covered ? "  covered  | " + Where(_data.Provenance.ForCoveredJob(j.Job)) : "");
                rows.Add(new Row { Text = text, Search = (N(j.Job) + " " + j.Name + " " + parent).ToLowerInvariant(), Id = j.Job, Kind = Kind.Job, Key = j.Job });
            }
        }

        void MotionRows(List<Row> rows)
        {
            for (int k = 0; k < _data.MotionDefaults.Length; k++)
            {
                SkillMotion m = _data.MotionDefaults[k];
                var kind = (CasterKind)k;
                rows.Add(new Row
                {
                    Text = "default " + kind + "  " + MotionText(m) + "  | " + Where(_data.Provenance.ForMotionDefault(kind)),
                    Search = ("default " + kind + " " + m.Source + " " + m.Origin).ToLowerInvariant(), ToCheck = m.ToCheck, Id = -1,
                });
            }
            foreach (SkillMotionRow r in _data.MotionRows)
            {
                string field = "motion " + r.Caster;
                RoAuthoredAt at = null;
                foreach (var a in _data.Provenance.ForSkill(r.SkillId)) if (a.Field == field) at = a;
                rows.Add(new Row
                {
                    Text = N(r.SkillId) + "  " + SkillName(r.SkillId) + "  " + r.Caster + "  " + MotionText(r.Motion) + "  | " + Where(at),
                    Search = (N(r.SkillId) + " " + SkillName(r.SkillId) + " " + JobsListing(r.SkillId) + " " + r.Caster + " " + r.Motion.Source + " " + r.Motion.Origin).ToLowerInvariant(),
                    ToCheck = r.Motion.ToCheck, Id = r.SkillId, Kind = Kind.Skill, Key = r.SkillId,
                });
            }
        }

        static string MotionText(SkillMotion m)
        {
            return "cast " + m.Cast + (m.CastFrozen ? " frozen" : "") + ", use " + m.Use + ", slice " + m.SliceFirst + "+" + m.SliceCount +
                   (m.FastMove ? ", fast move" : "") + "  " + m.Origin + "  " + m.Source;
        }

        void EffectRows(List<Row> rows)
        {
            foreach (EffectEntry e in _data.Effects)
            {
                var at = _data.Provenance.ForEffect(e.Id);
                string where = at.Count == 0 ? "(no authored row)" : at[0].Where + (at.Count > 1 ? " (+" + N(at.Count - 1) + ")" : "");
                rows.Add(new Row
                {
                    Text = N(e.Id) + "  " + e.Name + "  parts " + N(e.PartCount) + "  " + e.Source + "  | " + where,
                    Search = (N(e.Id) + " " + e.Name + " " + e.Source).ToLowerInvariant(), ToCheck = e.ToCheck, Id = e.Id, Kind = Kind.Effect, Key = e.Id,
                });
            }
        }

        void SkillEffectRows(List<Row> rows)
        {
            foreach (SkillEffectRow r in _data.SkillEffectRows)
            {
                string text = N(r.SkillId) + "  " + SkillName(r.SkillId) + "  " + (r.NoEffect ? "none" : "refs " + N(r.RefCount)) +
                              (r.LaunchOnUseSkill ? "  launch" : "") + "  " + r.Source + "  | " + AuthoredSummary(r.SkillId);
                rows.Add(new Row
                {
                    Text = text,
                    Search = (N(r.SkillId) + " " + SkillName(r.SkillId) + " " + JobsListing(r.SkillId) + " " + r.Source).ToLowerInvariant(),
                    ToCheck = r.ToCheck, Id = r.SkillId, Kind = Kind.Skill, Key = r.SkillId,
                });
            }
            // Unidades de chao (FR-5, D38): o tipo autorado `none` aparece sem desenho.
            foreach (GroundUnitEffect u in _data.GroundUnits)
            {
                string effect = u.EffectId >= 0 ? "effect " + N(u.EffectId) : "none (no drawing)";
                rows.Add(new Row
                {
                    Text = "unit " + N(u.UnitType) + "  " + effect,
                    Search = ("unit " + N(u.UnitType) + " " + effect).ToLowerInvariant(), Id = u.UnitType,
                    Kind = u.EffectId >= 0 ? Kind.Effect : Kind.None, Key = u.EffectId,
                });
            }
        }

        void MessageRows(List<Row> rows)
        {
            foreach (SkillMessage m in _data.Messages)
            {
                string en = m.Texts != null && m.Texts.Length > 0 ? m.Texts[0] : "";
                rows.Add(new Row
                {
                    Text = N(m.Cause) + "  " + m.CauseName + "  " + m.Key + "  " + m.Source + "  \"" + en + "\"  | " + Where(_data.Provenance.ForMessage(m.Cause)),
                    Search = (N(m.Cause) + " " + m.CauseName + " " + m.Key + " " + m.Source + " " + en).ToLowerInvariant(), ToCheck = m.ToCheck, Id = m.Cause,
                });
            }
        }

        void ConstantRows(List<Row> rows)
        {
            foreach (SkillConstant c in _data.Constants)
            {
                string value = c.Colour.a != 0 || c.Colour.r != 0 || c.Colour.g != 0 || c.Colour.b != 0
                    ? "#" + c.Colour.r.ToString("x2") + c.Colour.g.ToString("x2") + c.Colour.b.ToString("x2") + c.Colour.a.ToString("x2")
                    : c.Number.ToString(CultureInfo.InvariantCulture);
                rows.Add(new Row
                {
                    Text = c.Key + "  " + value + "  " + c.Source + "  | " + Where(_data.Provenance.ForConstant(c.Key)),
                    Search = (c.Key + " " + value + " " + c.Source).ToLowerInvariant(), ToCheck = c.ToCheck, Id = (int)c.Key,
                });
            }
        }

        // ---- detail -------------------------------------------------------------------------------------------------------

        string Detail()
        {
            var sb = new StringBuilder();
            switch (_selKind)
            {
                case Kind.Skill: SkillDetail(sb, _selKey); break;
                case Kind.Job: JobDetail(sb, _selKey); break;
                case Kind.Effect: EffectDetail(sb, _selKey); break;
            }
            return sb.ToString();
        }

        void JobDetail(StringBuilder sb, int jobId)
        {
            if (!_jobIndex.TryGetValue(jobId, out int ji)) { sb.Append("job ").Append(N(jobId)).Append(" is not in the table"); return; }
            JobRecord j = _data.Jobs[ji];
            string parent = _jobIndex.TryGetValue(j.Parent, out int p) ? _data.Jobs[p].Name + " (" + N(j.Parent) + ")" : "none";
            sb.Append("Job ").Append(N(j.Job)).Append(' ').Append(j.Name).Append('\n');
            sb.Append("parent: ").Append(parent).Append('\n');
            sb.Append("covered: ").Append(j.Covered ? "yes, " + Where(_data.Provenance.ForCoveredJob(j.Job)) : "no").Append('\n');
            sb.Append("skills (").Append(N(j.SkillCount)).Append("):\n");
            for (int k = 0; k < j.SkillCount; k++)
            {
                int idx = j.FirstSkill + k;
                if (idx < 0 || idx >= _data.SkillIdsByJob.Length) break;
                int id = _data.SkillIdsByJob[idx];
                sb.Append("  ").Append(N(id)).Append(' ').Append(SkillName(id)).Append('\n');
            }
        }

        void SkillDetail(StringBuilder sb, int id)
        {
            if (!_skillIndex.TryGetValue(id, out int si)) { sb.Append("skill ").Append(N(id)).Append(" is not in the catalog"); return; }
            SkillRecord s = _data.Skills[si];
            sb.Append("Skill ").Append(N(s.Id)).Append(' ').Append(s.IdName).Append('\n');
            sb.Append("catalog: flags ").Append(s.Flags).Append(", hide source ").Append(s.HideSource).Append(s.HideToCheck ? " (to check)" : "").Append('\n');
            for (int l = 0; l < Languages.Length && s.Names != null && l < s.Names.Length; l++)
                if (!string.IsNullOrEmpty(s.Names[l])) sb.Append("  name ").Append(Languages[l]).Append(": ").Append(s.Names[l]).Append('\n');
            string jobs = JobsListing(id);
            sb.Append("jobs that list it: ").Append(jobs.Length > 0 ? jobs : "(none)").Append('\n');

            sb.Append("motions:\n");
            foreach (CasterKind kind in new[] { CasterKind.Player, CasterKind.Doram, CasterKind.Monster })
            {
                SkillMotion m;
                string origin;
                if (_motionRow.TryGetValue((id, kind), out int mi)) { m = _data.MotionRows[mi].Motion; origin = m.Origin.ToString(); }
                else { m = _data.MotionDefaults[(int)kind]; origin = "Default"; }
                sb.Append("  ").Append(kind).Append(": ").Append(MotionText(m)).Append("  [").Append(origin).Append("]\n");
            }

            sb.Append("effect refs:\n");
            if (!_effectRowOfSkill.TryGetValue(id, out int ri)) sb.Append("  (no effect row)\n");
            else
            {
                SkillEffectRow row = _data.SkillEffectRows[ri];
                sb.Append("  ").Append(row.NoEffect ? "none" : N(row.RefCount) + " refs").Append(", ").Append(row.Source).Append(row.ToCheck ? " (to check)" : "")
                  .Append(row.LaunchOnUseSkill ? ", launch" : "").Append('\n');
                if (!string.IsNullOrEmpty(row.WaveName)) sb.Append("  wave ").Append(row.WaveName).Append(": ").Append(row.Wave != null ? "cue" : "no cue").Append('\n');
                if (!string.IsNullOrEmpty(row.TargetWaveName)) sb.Append("  target wave ").Append(row.TargetWaveName).Append(": ").Append(row.TargetWave != null ? "cue" : "no cue").Append('\n');
                for (int k = 0; k < row.RefCount; k++)
                {
                    SkillEffectRef r = _data.SkillEffectRefs[row.FirstRef + k];
                    sb.Append("  ").Append(r.Role).Append(r.Level > 0 ? " lv " + N(r.Level) : "").Append(": ");
                    if (r.EffectId < 0) sb.Append("unresolved ").Append(r.Given).Append('\n');
                    else
                    {
                        sb.Append("effect ").Append(N(r.EffectId)).Append('\n');
                        if (_effectIndex.TryGetValue(r.EffectId, out int ei)) AppendParts(sb, _data.Effects[ei], "    ");
                        else sb.Append("    (no effect entry)\n");
                    }
                }
            }

            sb.Append("authored:\n");
            var authored = _data.Provenance.ForSkill(id);
            if (authored.Count == 0) sb.Append("  (no authored row)\n");
            foreach (RoAuthoredAt a in authored)
                sb.Append("  ").Append(a.Field).Append(": ").Append(a.Where).Append(' ').Append(a.Source).Append(a.ToCheck ? " to check" : "")
                  .Append(string.IsNullOrEmpty(a.Note) ? "" : " (" + a.Note + ")").Append('\n');
        }

        void EffectDetail(StringBuilder sb, int id)
        {
            if (!_effectIndex.TryGetValue(id, out int ei)) { sb.Append("effect ").Append(N(id)).Append(" has no entry"); return; }
            EffectEntry e = _data.Effects[ei];
            sb.Append("Effect ").Append(N(e.Id)).Append(' ').Append(e.Name).Append(", ").Append(e.Source).Append(e.ToCheck ? " (to check)" : "").Append('\n');
            AppendParts(sb, e, "  ");
            sb.Append("source:\n");
            var sources = _data.Provenance.ForEffect(id);
            if (sources.Count == 0) sb.Append("  (no authored row)\n");
            foreach (RoAuthoredAt a in sources)
                sb.Append("  ").Append(a.Field).Append(": ").Append(a.Where).Append(' ').Append(a.Source)
                  .Append(string.IsNullOrEmpty(a.Note) ? "" : " (" + a.Note + ")").Append('\n');
        }

        void AppendParts(StringBuilder sb, EffectEntry e, string indent)
        {
            for (int p = 0; p < e.PartCount; p++)
            {
                int idx = e.FirstPart + p;
                if (idx < 0 || idx >= _data.EffectParts.Length) break;
                EffectPart part = _data.EffectParts[idx];
                string asset = string.IsNullOrEmpty(part.Asset) ? "(no path)" : part.Asset;
                string assetState = _data.Provenance.PartHasNoAsset(idx) ? "asset missing" : "asset present";
                string cue = string.IsNullOrEmpty(part.Wav) ? "no wav" : part.Wav + (part.Cue != null ? ": cue" : ": no cue");
                sb.Append(indent).Append(part.Kind).Append(' ').Append(asset).Append("  [").Append(assetState).Append("]  ").Append(cue)
                  .Append(part.Once ? "  once" : "").Append('\n');
            }
        }
    }
}
