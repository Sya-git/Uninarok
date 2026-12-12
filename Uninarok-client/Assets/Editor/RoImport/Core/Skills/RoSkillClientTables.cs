using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Uninarok.RoImport.Core.Catalog.Lua;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// The client's skill tables, decoded (PLAN-0014 4.3, FR-1, FR-2, FR-5): one reader per file over <see cref="RoLubReader"/>,
    /// <see cref="RoLuaReader"/> and <see cref="RoSkillTable"/>, in dependency order (plan 2 step 1). A missing file is
    /// <see cref="RoSkillDecodeLog.Missing"/> and an empty table; a file that depends on it decodes what it can. Never throws.
    /// </summary>
    public sealed class RoSkillClientTables
    {
        const string InfoFolder = "luafiles514/lua files/skillinfoz/";
        const string EffectFolder = "luafiles514/lua files/skilleffectinfo/";

        public RoSkillTable Skid;
        public IReadOnlyDictionary<int, RoSkillInfo> Info = new Dictionary<int, RoSkillInfo>();
        public IReadOnlyDictionary<string, int> JobIds = new Dictionary<string, int>();
        public IReadOnlyDictionary<int, int> JobParent = new Dictionary<int, int>();
        public IReadOnlyDictionary<int, int[]> TreeByJob = new Dictionary<int, int[]>();

        /// <summary>Slot (linha * 7 + coluna) de cada skill de <see cref="TreeByJob"/>, paralelo a ele (SPEC-0019 4.1), na mesma ordem.</summary>
        public IReadOnlyDictionary<int, int[]> TreeSlotsByJob = new Dictionary<int, int[]>();

        /// <summary>Linhas de descrição por skill, sem o título, já em rich text (SPEC-0019 4.10). Lido de skilldescript.lub (ReadDescriptions).</summary>
        public IReadOnlyDictionary<int, string[]> Descriptions = new Dictionary<int, string[]>();
        public IReadOnlyDictionary<string, int> ActorStates = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> EffectIds = new Dictionary<string, int>();
        public IReadOnlyList<RoSkillEffectInfo> EffectList = Array.Empty<RoSkillEffectInfo>();

        RoSkillClientTables()
        {
            RoSkillTable.TryRead("SKID = {}", out Skid, out _);
        }

        /// <summary>An empty table set whose public fields tests fill with synthetic data (InternalsVisibleTo Uninarok.RoImport.Tests).</summary>
        internal static RoSkillClientTables ForTests() => new RoSkillClientTables();

        /// <summary>Decodes every client skill table from <paramref name="data"/> (the data root); never throws.</summary>
        public static RoSkillClientTables Load(IRoSource data, RoSkillDecodeLog log)
        {
            var t = new RoSkillClientTables();
            log = log ?? new RoSkillDecodeLog();
            if (data == null) return t;

            Guard(log, "skillid.lub", () => t.ReadSkid(data, log));
            Guard(log, "jobinheritlist.lub", () => t.ReadJobs(data, log));
            Guard(log, "skilltreeview.lub", () => t.ReadTree(data, log));
            Guard(log, "skillinfolist.lub", () => t.ReadInfo(data, log));
            Guard(log, "skilldescript.lub", () => t.ReadDescriptions(data, log));
            Guard(log, "actorstate.lub", () => t.ActorStates = ReadConstants(data, EffectFolder, "actorstate.lub", "ACTOR_STATE", log));
            Guard(log, "effectid.lub", () => t.EffectIds = ReadConstants(data, EffectFolder, "effectid.lub", "EFID", log));
            Guard(log, "skilleffectinfolist.lub", () => t.ReadEffectList(data, log));
            return t;
        }

        static void Guard(RoSkillDecodeLog log, string file, Action read)
        {
            try
            {
                read();
            }
            catch (Exception e)
            {
                log.Undecodable(file, "", $"{e.GetType().Name}: {e.Message}");
            }
        }

        // ---- file access ----------------------------------------------------------------------------------------

        // The decoded Lua text of a client file; null (and logged) when the file is missing or cannot be decoded.
        static string ReadLua(IRoSource data, string folder, string file, RoLubEncoding encoding, RoSkillDecodeLog log)
        {
            var path = RoPath.Parse(folder + file);
            if (!data.TryGetFile(path, out var source))
            {
                log.Missing(file);
                return null;
            }
            byte[] bytes;
            try
            {
                bytes = source.ReadAllBytes();
            }
            catch (Exception e)
            {
                log.Undecodable(file, "", "could not be read: " + e.Message);
                return null;
            }
            if (RoLubReader.TryRead(path, bytes, encoding, out string lua, out string reason)) return lua;
            log.Undecodable(file, "", reason);
            return null;
        }

        static RoLuaChunk Parse(string lua, string file, IReadOnlyDictionary<string, RoLuaValue> imports, RoSkillDecodeLog log)
        {
            if (RoLuaReader.TryRead(lua, null, imports, out var chunk, out string reason)) return chunk;
            log.Undecodable(file, "", reason);
            return null;
        }

        static RoLuaTable Global(RoLuaChunk chunk, string name, string file, RoSkillDecodeLog log)
        {
            if (chunk.TryGetTable(name, out var table)) return table;
            log.Undecodable(file, name, "no table '" + name + "'");
            return null;
        }

        // A Lua table of name = number, for use as the imports of a later file.
        static RoLuaTable NumberTable(IEnumerable<KeyValuePair<string, int>> pairs)
        {
            var table = new RoLuaTable();
            foreach (var kv in pairs) table.Set(kv.Key, new RoLuaNumber(kv.Value));
            return table;
        }

        // A Lua table of name = "name": a reference resolves to the name itself, so a name the id file lacks is still kept.
        static RoLuaTable NameTable(IEnumerable<string> names)
        {
            var table = new RoLuaTable();
            foreach (var name in names) table.Set(name, new RoLuaString(name));
            return table;
        }

        static Dictionary<string, RoLuaValue> Imports(params (string, RoLuaTable)[] tables)
        {
            var imports = new Dictionary<string, RoLuaValue>(StringComparer.Ordinal);
            foreach (var (name, table) in tables) imports[name] = table;
            return imports;
        }

        static IEnumerable<string> ReferencedNames(string lua, string table)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in Regex.Matches(lua, @"\b" + table + @"\.([A-Za-z_][A-Za-z0-9_]*)"))
                if (seen.Add(m.Groups[1].Value)) yield return m.Groups[1].Value;
        }

        // ---- readers --------------------------------------------------------------------------------------------

        void ReadSkid(IRoSource data, RoSkillDecodeLog log)
        {
            const string file = "skillid.lub";
            string lua = ReadLua(data, InfoFolder, file, RoLubEncoding.Cp949, log);
            if (lua == null) return;
            if (RoSkillTable.TryRead(lua, out var table, out string reason))
            {
                Skid = table;
                log.Decoded(file, table.Ids.Count);
            }
            else
            {
                log.Undecodable(file, "SKID", reason);
            }
        }

        void ReadJobs(IRoSource data, RoSkillDecodeLog log)
        {
            const string file = "jobinheritlist.lub";
            string lua = ReadLua(data, InfoFolder, file, RoLubEncoding.Cp949, log);
            if (lua == null) return;
            var chunk = Parse(lua, file, null, log);
            if (chunk == null) return;

            var jobs = Global(chunk, "JOBID", file, log);
            if (jobs != null) JobIds = RoLuaTables.Constants(jobs);
            var parents = Global(chunk, "JOB_INHERIT_LIST", file, log);
            if (parents != null) JobParent = RoLuaTables.IntegerMap(parents);
            log.Decoded(file, JobParent.Count);
        }

        void ReadTree(IRoSource data, RoSkillDecodeLog log)
        {
            const string file = "skilltreeview.lub";
            string lua = ReadLua(data, InfoFolder, file, RoLubEncoding.Cp949, log);
            if (lua == null) return;
            if (Skid.Ids.Count == 0)
            {
                // An unknown SKID name is nil in a value, so the slots would silently vanish: list the file instead.
                log.Undecodable(file, "SKID", "no skill ids (skillid.lub is missing or could not be decoded)");
                return;
            }
            var chunk = Parse(lua, file, Imports(("JOBID", NumberTable(JobIds)), ("SKID", NumberTable(Skid.Ids))), log);
            if (chunk == null) return;
            var outer = Global(chunk, "SKILL_TREEVIEW_FOR_JOB", file, log);
            if (outer == null) return;

            var jobNames = ReverseNames(JobIds);
            var trees = new Dictionary<int, int[]>();
            var treeSlots = new Dictionary<int, int[]>();
            foreach (var job in outer.Indexed.OrderBy(kv => kv.Key))
            {
                string key = NameOrId(jobNames, job.Key);
                if (!(job.Value is RoLuaTable slots))
                {
                    log.Undecodable(file, key, "the job's entry is not a table");
                    continue;
                }
                var list = new List<KeyValuePair<long, long>>();
                for (int i = 0; i < slots.Items.Count; i++) AddSlot(list, i + 1, slots.Items[i], file, key, log);
                foreach (var slot in slots.Indexed) AddSlot(list, slot.Key, slot.Value, file, key, log);
                list.Sort((a, b) => a.Key.CompareTo(b.Key));
                trees[(int)job.Key] = list.Select(s => (int)s.Value).ToArray();
                treeSlots[(int)job.Key] = list.Select(s => (int)s.Key).ToArray();
            }
            TreeByJob = trees;
            TreeSlotsByJob = treeSlots;
            log.Decoded(file, trees.Count);
        }

        static void AddSlot(List<KeyValuePair<long, long>> list, long slot, RoLuaValue value, string file, string key, RoSkillDecodeLog log)
        {
            if (value != null && value.TryGetInteger(out long skill) && skill >= int.MinValue && skill <= int.MaxValue)
                list.Add(new KeyValuePair<long, long>(slot, skill));
            else
                log.Undecodable(file, key, "slot " + slot + " is not a skill id");
        }

        void ReadInfo(IRoSource data, RoSkillDecodeLog log)
        {
            var info = new Dictionary<int, RoSkillInfo>();
            var skillNames = ReverseNames(Skid.Ids);

            // Base list is pt-BR (LATAM); the _ptbr list, read after it, wins where it has a name.
            ReadInfoList(data, "skillinfolist.lub", "SKILL_INFO_LIST", SkillLanguage.PtBr, true, info, skillNames, log);
            ReadInfoList(data, "skillinfolist_enus.lub", "SkillInfoList_string", SkillLanguage.EnUs, false, info, skillNames, log);
            ReadInfoList(data, "skillinfolist_ptbr.lub", "SkillInfoList_string", SkillLanguage.PtBr, false, info, skillNames, log);
            ReadInfoList(data, "skillinfolist_eses.lub", "SkillInfoList_string", SkillLanguage.EsEs, false, info, skillNames, log);
            Info = info;
        }

        void ReadInfoList(IRoSource data, string file, string global, SkillLanguage language, bool readBase,
                          Dictionary<int, RoSkillInfo> info, Dictionary<int, string> skillNames, RoSkillDecodeLog log)
        {
            string lua = Guarded(() => ReadLua(data, InfoFolder, file, RoLubEncoding.Cp1252, log), file, log);
            if (lua == null) return;
            // The base list names jobs (JOBID.JT_*) in a field the importer does not read; a JOBID import keeps the file decodable.
            var chunk = Parse(lua, file, Imports(("SKID", NumberTable(Skid.Ids)), ("JOBID", NumberTable(JobIds))), log);
            if (chunk == null) return;
            if (!chunk.TryGetTable(global, out var list))
            {
                // The language lists name their table SkillInfoList_string; accept the base list's name too.
                if (!chunk.TryGetTable("SKILL_INFO_LIST", out list))
                {
                    log.Undecodable(file, global, "no table '" + global + "'");
                    return;
                }
            }

            int count = 0;
            foreach (var entry in list.Indexed.OrderBy(kv => kv.Key))
            {
                string key = NameOrId(skillNames, entry.Key);
                if (!(entry.Value is RoLuaTable fields) || entry.Key < int.MinValue || entry.Key > int.MaxValue)
                {
                    log.Undecodable(file, key, "the skill's entry is not a table");
                    continue;
                }
                int id = (int)entry.Key;
                if (!info.TryGetValue(id, out var skill)) info[id] = skill = new RoSkillInfo();
                if (fields.TryGet("SkillName", out var name) && name.TryGetString(out string text))
                    skill.Names[(int)language] = text;
                if (readBase)
                {
                    if (fields.TryGet("MaxLv", out var max) && max.TryGetInteger(out long level) && level >= 0 && level <= int.MaxValue)
                        skill.MaxLv = (int)level;
                    ReadBaseFields(fields, skill, file, key, log);
                }
                count++;
            }
            log.Decoded(file, count);
        }

        // SPEC-0019 4.1: só a lista base tem estes campos. Tipo errado deixa aquele valor vazio e vai para a listagem;
        // campo ausente é vazio, sem aviso.
        static void ReadBaseFields(RoLuaTable fields, RoSkillInfo skill, string file, string key, RoSkillDecodeLog log)
        {
            if (fields.TryGet("bSeperateLv", out var separate))
            {
                if (separate is RoLuaBoolean flag) skill.SeparateLevels = flag.Value;
                else log.Undecodable(file, key, "bSeperateLv is not a boolean");
            }

            if (fields.TryGet("_NeedSkillList", out var needs))
            {
                var read = ReadNeeds(needs, out string reason, out string dropped);
                if (read != null) skill.Needs = read;
                if (reason != null) log.Undecodable(file, key, reason);
                if (dropped != null) log.Undecodable(file, key, dropped);
            }

            if (fields.TryGet("SpAmount", out var sp))
            {
                var read = ReadSpAmount(sp);
                if (read != null) skill.SpAmount = read;
                else log.Undecodable(file, key, "SpAmount is not a table of integers >= 0");
            }
        }

        // {{SKID, nível}, ...} na ordem do arquivo; par sem nível = nível 1. Valor que não é tabela de pares-tabela: null (valor vazio) e o motivo.
        // Par cuja skill o importador não conhece (nil em Lua, um furo na posição 1) sai sozinho e é listado em `dropped`.
        static (int Skill, int Level)[] ReadNeeds(RoLuaValue value, out string reason, out string dropped)
        {
            reason = null;
            dropped = null;
            if (!(value is RoLuaTable table))
            {
                reason = "_NeedSkillList is not a table";
                return null;
            }

            var pairs = new List<KeyValuePair<long, RoLuaValue>>();
            for (int i = 0; i < table.Items.Count; i++) pairs.Add(new KeyValuePair<long, RoLuaValue>(i + 1, table.Items[i]));
            foreach (var kv in table.Indexed) pairs.Add(kv);
            pairs.Sort((a, b) => a.Key.CompareTo(b.Key));

            var result = new List<(int Skill, int Level)>();
            foreach (var pair in pairs)
            {
                if (!(pair.Value is RoLuaTable p))
                {
                    reason = "_NeedSkillList has a pair that is not a table (position " + pair.Key + ")";
                    return null;
                }
                // Par sem nível ({ SKID.X }) é dado real do cliente (HT_SPRINGTRAP, WS_CARTBOOST) e vale nível 1.
                long level = 1;
                if (p.TryGet(2, out var levelValue) && (!levelValue.TryGetInteger(out level) || level < 0 || level > int.MaxValue))
                {
                    reason = "_NeedSkillList has a pair with a level that is not an integer (position " + pair.Key + ")";
                    return null;
                }
                if (!p.TryGet(1, out var skillValue))
                {
                    dropped = "_NeedSkillList has a pair with a skill that is not in skillid.lub (position " + pair.Key + ")";
                    continue;
                }
                if (!skillValue.TryGetInteger(out long skillId) || skillId < int.MinValue || skillId > int.MaxValue)
                {
                    reason = "_NeedSkillList has a pair whose skill is not an id (position " + pair.Key + ")";
                    return null;
                }
                result.Add(((int)skillId, (int)level));
            }
            return result.ToArray();
        }

        // Tabela de inteiros >= 0, na ordem; qualquer outra coisa: null.
        static int[] ReadSpAmount(RoLuaValue value)
        {
            if (!(value is RoLuaTable table) || table.Indexed.Count > 0 || table.Fields.Count > 0) return null;
            var result = new int[table.Items.Count];
            for (int i = 0; i < result.Length; i++)
            {
                if (!table.Items[i].TryGetInteger(out long sp) || sp < 0 || sp > int.MaxValue) return null;
                result[i] = (int)sp;
            }
            return result;
        }

        // SPEC-0019 4.10: skilldescript.lub, global SKILL_DESCRIPT = { [SKID.X] = { "Título", "linha", ... } }. O título é descartado;
        // as linhas viram rich text do UI Toolkit. Entrada que não é tabela de strings é listada e fica sem descrição.
        void ReadDescriptions(IRoSource data, RoSkillDecodeLog log)
        {
            const string file = "skilldescript.lub";
            string lua = ReadLua(data, InfoFolder, file, RoLubEncoding.Cp1252, log);
            if (lua == null) return;
            var chunk = Parse(lua, file, Imports(("SKID", NumberTable(Skid.Ids))), log);
            if (chunk == null) return;
            var list = Global(chunk, "SKILL_DESCRIPT", file, log);
            if (list == null) return;

            var skillNames = ReverseNames(Skid.Ids);
            var result = new Dictionary<int, string[]>();
            foreach (var entry in list.Indexed.OrderBy(kv => kv.Key))
            {
                string key = NameOrId(skillNames, entry.Key);
                if (entry.Key < int.MinValue || entry.Key > int.MaxValue || !(entry.Value is RoLuaTable table) || table.Indexed.Count > 0 || table.Fields.Count > 0)
                {
                    log.Undecodable(file, key, "the skill's entry is not a table of strings");
                    continue;
                }
                var lines = new List<string>();
                bool ok = true;
                for (int i = 0; i < table.Items.Count && ok; i++)
                {
                    if (table.Items[i].TryGetString(out string text))
                    {
                        // A primeira linha é o título (a janela usa o nome da skill).
                        if (i > 0) lines.Add(ToRichText(text));
                    }
                    else
                    {
                        ok = false;
                    }
                }
                if (!ok)
                {
                    log.Undecodable(file, key, "the skill's entry is not a table of strings");
                    continue;
                }
                result[(int)entry.Key] = lines.ToArray();
            }
            Descriptions = result;
            log.Decoded(file, result.Count);
        }

        // ^RRGGBB abre <color>; ^000000 (a cor do texto) fecha; cor aberta no fim da linha é fechada ali; '<' literal vira &lt;;
        // nas linhas de tabela ("Nível l ", "[Nv ") o separador " l " vira " | ".
        static string ToRichText(string line)
        {
            if (line.StartsWith("Nível l ", StringComparison.Ordinal) || line.StartsWith("[Nv ", StringComparison.Ordinal))
                line = line.Replace(" l ", " | ");
            var sb = new StringBuilder(line.Length + 16);
            bool open = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '^' && IsHex6(line, i + 1))
                {
                    if (open) { sb.Append("</color>"); open = false; }
                    string hex = line.Substring(i + 1, 6);
                    if (hex != "000000")
                    {
                        sb.Append("<color=#").Append(hex.ToUpperInvariant()).Append('>');
                        open = true;
                    }
                    i += 6;
                }
                else if (c == '<')
                {
                    sb.Append("&lt;");
                }
                else
                {
                    sb.Append(c);
                }
            }
            if (open) sb.Append("</color>");
            return sb.ToString();
        }

        static bool IsHex6(string s, int start)
        {
            if (start + 6 > s.Length) return false;
            for (int i = start; i < start + 6; i++)
                if (!Uri.IsHexDigit(s[i])) return false;
            return true;
        }

        static string Guarded(Func<string> read, string file, RoSkillDecodeLog log)
        {
            try
            {
                return read();
            }
            catch (Exception e)
            {
                log.Undecodable(file, "", $"{e.GetType().Name}: {e.Message}");
                return null;
            }
        }

        static IReadOnlyDictionary<string, int> ReadConstants(IRoSource data, string folder, string file, string global, RoSkillDecodeLog log)
        {
            string lua = ReadLua(data, folder, file, RoLubEncoding.Cp949, log);
            if (lua == null) return new Dictionary<string, int>();
            var chunk = Parse(lua, file, null, log);
            if (chunk == null) return new Dictionary<string, int>();
            var table = Global(chunk, global, file, log);
            if (table == null) return new Dictionary<string, int>();
            var constants = RoLuaTables.Constants(table);
            log.Decoded(file, constants.Count);
            return constants;
        }

        void ReadEffectList(IRoSource data, RoSkillDecodeLog log)
        {
            const string file = "skilleffectinfolist.lub";
            string lua = ReadLua(data, EffectFolder, file, RoLubEncoding.Cp949, log);
            if (lua == null) return;

            // EFID and ACTOR_STATE references resolve to their own names (names the id files lack are kept too).
            var efids = new HashSet<string>(EffectIds.Keys, StringComparer.Ordinal);
            foreach (var name in ReferencedNames(lua, "EFID")) efids.Add(name);
            var states = new HashSet<string>(ActorStates.Keys, StringComparer.Ordinal);
            foreach (var name in ReferencedNames(lua, "ACTOR_STATE")) states.Add(name);
            var chunk = Parse(lua, file, Imports(("SKID", NumberTable(Skid.Ids)), ("EFID", NameTable(efids)), ("ACTOR_STATE", NameTable(states))), log);
            if (chunk == null) return;
            var list = Global(chunk, "SKILL_EFFECT_INFO_LIST", file, log);
            if (list == null) return;

            var skillNames = ReverseNames(Skid.Ids);
            var rows = new List<RoSkillEffectInfo>();
            foreach (var entry in list.Indexed.OrderBy(kv => kv.Key))
            {
                string key = NameOrId(skillNames, entry.Key);
                if (!(entry.Value is RoLuaTable f) || entry.Key < int.MinValue || entry.Key > int.MaxValue)
                {
                    log.Undecodable(file, key, "the skill's entry is not a table");
                    continue;
                }
                var row = new RoSkillEffectInfo { SkillId = (int)entry.Key, IdName = skillNames.TryGetValue((int)entry.Key, out var n) ? n : "" };
                row.BeginMotionType = Str(f, "beginMotionType");
                row.WaveFileName = Wav(f, "waveFileName");
                row.TargetWaveFileName = Wav(f, "targetWaveFileName");
                row.OnTarget = Flag(f, "onTarget");
                row.LaunchZcUseSkill = Flag(f, "LaunchZC_USE_SKILL");
                row.Target = Names(f, "targetEffectID", file, key, log);
                row.Caster = Names(f, "effectID", file, key, log);
                row.ToTarget = Names(f, "toTargetEffectID", file, key, log);
                row.Ground = Names(f, "groundEffectID", file, key, log);
                row.Begin = Names(f, "beginEffectID", file, key, log);
                rows.Add(row);
            }
            EffectList = rows;
            log.Decoded(file, rows.Count);
        }

        static string Str(RoLuaTable table, string field) =>
            table.TryGet(field, out var v) && v.TryGetString(out string s) ? s : null;

        static string Wav(RoLuaTable table, string field)
        {
            string s = Str(table, field);
            return s?.Normalize(NormalizationForm.FormC);
        }

        static bool Flag(RoLuaTable table, string field)
        {
            if (!table.TryGet(field, out var v)) return false;
            if (v is RoLuaBoolean b) return b.Value;
            return v.TryGetNumber(out double d) && d != 0;
        }

        // A role's effect names: a table of names or a single name; anything else is listed and left out.
        static string[] Names(RoLuaTable table, string field, string file, string key, RoSkillDecodeLog log)
        {
            if (!table.TryGet(field, out var value)) return Array.Empty<string>();
            var names = new List<string>();
            if (value is RoLuaTable t)
            {
                foreach (var item in t.Items) AddName(names, item, field, file, key, log);
                foreach (var item in t.Indexed.OrderBy(kv => kv.Key)) AddName(names, item.Value, field, file, key, log);
            }
            else
            {
                AddName(names, value, field, file, key, log);
            }
            return names.ToArray();
        }

        static void AddName(List<string> names, RoLuaValue value, string field, string file, string key, RoSkillDecodeLog log)
        {
            if (value != null && value.TryGetString(out string name)) names.Add(name);
            else log.Undecodable(file, key, field + " has an entry that is not an effect name");
        }

        static Dictionary<int, string> ReverseNames(IReadOnlyDictionary<string, int> ids)
        {
            var map = new Dictionary<int, string>();
            foreach (var kv in ids.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                if (!map.ContainsKey(kv.Value)) map[kv.Value] = kv.Key;
            return map;
        }

        static string NameOrId(Dictionary<int, string> names, long id) =>
            id >= int.MinValue && id <= int.MaxValue && names.TryGetValue((int)id, out string name)
                ? name
                : id.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
