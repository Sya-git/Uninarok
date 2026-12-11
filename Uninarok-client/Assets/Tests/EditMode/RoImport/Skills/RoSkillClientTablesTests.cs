using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 4.3 (FR-1, FR-2, FR-5): the client skill tables decoded from synthetic Lua text; encodings through synthetic
    /// bytes read by RoLubReader like the real files.
    /// </summary>
    public class RoSkillClientTablesTests
    {
        const string Info = "luafiles514/lua files/skillinfoz/";
        const string Effect = "luafiles514/lua files/skilleffectinfo/";

        static readonly Encoding Cp949 = Encoding.GetEncoding(949);

        string _root;
        readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "RoSkillClientTablesTests", Guid.NewGuid().ToString("N"));
            _files.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        }

        void Add(string relative, string text) => _files[relative] = Cp949.GetBytes(text);

        void Add(string relative, byte[] bytes) => _files[relative] = bytes;

        static byte[] Join(params object[] parts)
        {
            var bytes = new List<byte>();
            foreach (var part in parts)
            {
                if (part is string s) bytes.AddRange(Encoding.ASCII.GetBytes(s));
                else bytes.AddRange((byte[])part);
            }
            return bytes.ToArray();
        }

        RoSkillClientTables Load(out RoSkillDecodeLog log)
        {
            foreach (var kv in _files)
            {
                string disk = Path.Combine(_root, kv.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(disk));
                File.WriteAllBytes(disk, kv.Value);
            }
            Directory.CreateDirectory(_root);
            log = new RoSkillDecodeLog();
            return RoSkillClientTables.Load(new RoFolderSource(_root), log);
        }

        void AddSkillId() =>
            Add(Info + "skillid.lub", "SKID = { NV_BASIC = 1, NV_FIRSTAID = 6, SM_BASH = 5, KO_JYUMONJIKIRI = 3000 }");

        [Test]
        public void SkillId_Reads_Constants()
        {
            AddSkillId();

            var t = Load(out var log);

            Assert.AreEqual(5, t.Skid.Ids["SM_BASH"]);
            Assert.AreEqual(4, log.DecodedCount("skillid.lub"));
        }

        [Test]
        public void JobInheritList_Reads_Ids_And_Parents_And_Skips_Metatable_And_List2()
        {
            Add(Info + "jobinheritlist.lub",
                "JOBID = { JT_NOVICE = 0, JT_SWORDMAN = 1, JT_KNIGHT = 7 }\n" +
                "JOB_INHERIT_LIST = { [JOBID.JT_SWORDMAN] = JOBID.JT_NOVICE, [JOBID.JT_KNIGHT] = JOBID.JT_SWORDMAN }\n" +
                "JOB_INHERIT_LIST2 = { [JOBID.JT_KNIGHT] = JOBID.JT_NOVICE }\n" +
                "setmetatable(JOB_INHERIT_LIST, { __index = function(t, k) return nil end })\n");

            var t = Load(out var log);

            Assert.AreEqual(3, t.JobIds.Count);
            Assert.AreEqual(7, t.JobIds["JT_KNIGHT"]);
            Assert.AreEqual(2, t.JobParent.Count);
            Assert.AreEqual(0, t.JobParent[1]);
            Assert.AreEqual(1, t.JobParent[7], "JOB_INHERIT_LIST2 must not override JOB_INHERIT_LIST");
            Assert.AreEqual(0, log.UndecodableEntries.Count);
        }

        [Test]
        public void SkillTreeView_Reads_Own_List_By_Slot_Without_Merging_The_Parent_And_Skips_Calls()
        {
            AddSkillId();
            Add(Info + "jobinheritlist.lub",
                "JOBID = { JT_NOVICE = 0, JT_SWORDMAN = 1 }\nJOB_INHERIT_LIST = { [JOBID.JT_SWORDMAN] = JOBID.JT_NOVICE }");
            Add(Info + "skilltreeview.lub",
                "SKILL_TREEVIEW_FOR_JOB = {\n" +
                "  [JOBID.JT_NOVICE] = { [7] = SKID.NV_FIRSTAID, [0] = SKID.NV_BASIC },\n" +
                "  [JOBID.JT_SWORDMAN] = { [0] = SKID.SM_BASH },\n}\n" +
                "JobSkillTab.ChangeSkillTabName(JOBID.JT_NOVICE, \"Basic\")\n");

            var t = Load(out var log);

            Assert.AreEqual(new[] { 1, 6 }, t.TreeByJob[0], "ordered by slot");
            Assert.AreEqual(new[] { 5 }, t.TreeByJob[1], "the parent's list is not merged in");
            Assert.AreEqual(2, log.DecodedCount("skilltreeview.lub"));
        }

        [Test]
        public void SkillInfoLists_Fill_Names_Per_Language_And_MaxLv_And_PtBr_List_Wins_Over_The_Base()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub",
                "SKILL_INFO_LIST = {\n" +
                "  [SKID.NV_BASIC] = { \"NV_BASIC\", SkillName = \"Base basico\", MaxLv = 9, SpAmount = { 1, 2 }, bSeperateLv = false, AttackRange = { 1 },\n" +
                "    _NeedSkillList = { { SKID.SM_BASH, 3 }, { SKID.NV_FIRSTAID, 1 } } },\n" +
                "  [SKID.SM_BASH] = { \"SM_BASH\", SkillName = \"Golpe base\", MaxLv = 10 },\n}");
            Add(Info + "skillinfolist_enus.lub", "SkillInfoList_string = { [SKID.NV_BASIC] = { SkillName = \"Basic Skill\" }, [SKID.SM_BASH] = { SkillName = \"Bash\" } }");
            Add(Info + "skillinfolist_ptbr.lub", "SkillInfoList_string = { [SKID.SM_BASH] = { SkillName = \"Golpe\" } }");
            Add(Info + "skillinfolist_eses.lub", "SkillInfoList_string = { [SKID.NV_BASIC] = { SkillName = \"Habilidad basica\" } }");

            var t = Load(out var log);

            var basic = t.Info[1];
            Assert.AreEqual(9, basic.MaxLv);
            Assert.AreEqual("Basic Skill", basic.Names[(int)SkillLanguage.EnUs]);
            Assert.AreEqual("Base basico", basic.Names[(int)SkillLanguage.PtBr], "the base list is pt-BR and fills PtBr when _ptbr has no name");
            Assert.AreEqual("Habilidad basica", basic.Names[(int)SkillLanguage.EsEs]);
            Assert.AreEqual("", basic.Names[(int)SkillLanguage.Ko]);

            var bash = t.Info[5];
            Assert.AreEqual(10, bash.MaxLv);
            Assert.AreEqual("Bash", bash.Names[(int)SkillLanguage.EnUs]);
            Assert.AreEqual("Golpe", bash.Names[(int)SkillLanguage.PtBr], "a _ptbr name wins over the base name");
            Assert.AreEqual("", bash.Names[(int)SkillLanguage.EsEs]);

            Assert.AreEqual(2, log.DecodedCount("skillinfolist.lub"));
            Assert.AreEqual(0, log.UndecodableEntries.Count);
        }

        [Test]
        public void SkillInfoLists_Are_Read_As_Windows1252()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub", Join("SKILL_INFO_LIST = { [SKID.NV_BASIC] = { \"NV_BASIC\", SkillName = \"Habilidades B", new byte[] { 0xE1 }, "sicas\", MaxLv = 9 } }"));
            Add(Info + "skillinfolist_eses.lub", Join("SkillInfoList_string = { [SKID.NV_BASIC] = { SkillName = \"Habilidad b", new byte[] { 0xE1 }, "sica\" } }"));

            var t = Load(out var log);

            Assert.AreEqual("Habilidades Básicas", t.Info[1].Names[(int)SkillLanguage.PtBr]);
            Assert.AreEqual("Habilidad básica", t.Info[1].Names[(int)SkillLanguage.EsEs]);
            Assert.AreEqual(0, log.UndecodableEntries.Count);
        }

        [Test]
        public void ActorState_And_EffectId_Read_Constants()
        {
            Add(Effect + "actorstate.lub", "ACTOR_STATE = { ST_STAND = 0, ST_ATTACK2 = 13 }");
            Add(Effect + "effectid.lub", "EFID = { EF_BEGINSPELL = 12, EF_BASH = 16 }");

            var t = Load(out var log);

            Assert.AreEqual(13, t.ActorStates["ST_ATTACK2"]);
            Assert.AreEqual(2, t.EffectIds.Count);
            Assert.AreEqual(16, t.EffectIds["EF_BASH"]);
            Assert.AreEqual(2, log.DecodedCount("actorstate.lub"));
            Assert.AreEqual(2, log.DecodedCount("effectid.lub"));
        }

        [Test]
        public void EffectList_Reads_Names_Wavs_And_Flags_Keeping_Effect_Names_Unresolved_Too()
        {
            AddSkillId();
            Add(Effect + "actorstate.lub", "ACTOR_STATE = { ST_STAND = 0, ST_ATTACK2 = 13 }");
            Add(Effect + "effectid.lub", "EFID = { EF_BEGINSPELL = 12, EF_BASH = 16 }");
            Add(Effect + "skilleffectinfolist.lub",
                "SKILL_EFFECT_INFO_LIST = {\n" +
                "  [SKID.KO_JYUMONJIKIRI] = { beginMotionType = ACTOR_STATE.ST_ATTACK2, waveFileName = \"effect\\\\cru_holy cross.wav\",\n" +
                "    targetWaveFileName = \"effect\\\\t_hit.wav\", targetEffectNum = 1, targetEffectID = { EFID.EF_BASH }, onTarget = true,\n" +
                "    effectNum = 2, effectID = { EFID.EF_BEGINSPELL, EFID.EF_NOT_IN_TABLE }, toTargetEffectNum = 1, toTargetEffectID = { EFID.EF_BASH },\n" +
                "    groundEffectNum = 1, groundEffectID = { EFID.EF_BASH }, beginEffectID = { EFID.EF_BEGINSPELL }, LaunchZC_USE_SKILL = true },\n" +
                "  [SKID.SM_BASH] = { effectID = { EFID.EF_BASH } },\n}");

            var t = Load(out var log);

            Assert.AreEqual(2, t.EffectList.Count);
            var bash = t.EffectList[0];
            Assert.AreEqual(5, bash.SkillId, "rows are ordered by skill id");
            Assert.AreEqual("SM_BASH", bash.IdName);
            CollectionAssert.AreEqual(new[] { "EF_BASH" }, bash.Caster);
            Assert.IsNull(bash.BeginMotionType);
            Assert.IsNull(bash.WaveFileName);
            Assert.IsFalse(bash.OnTarget);
            Assert.IsFalse(bash.LaunchZcUseSkill);
            Assert.AreEqual(0, bash.Target.Length);

            var ko = t.EffectList[1];
            Assert.AreEqual(3000, ko.SkillId);
            Assert.AreEqual("ST_ATTACK2", ko.BeginMotionType);
            Assert.AreEqual("effect\\cru_holy cross.wav", ko.WaveFileName, "\\\\ in the file is one backslash");
            Assert.AreEqual("effect\\t_hit.wav", ko.TargetWaveFileName);
            CollectionAssert.AreEqual(new[] { "EF_BASH" }, ko.Target);
            Assert.IsTrue(ko.OnTarget);
            CollectionAssert.AreEqual(new[] { "EF_BEGINSPELL", "EF_NOT_IN_TABLE" }, ko.Caster, "a name effectid.lub lacks is kept for the builder to list");
            CollectionAssert.AreEqual(new[] { "EF_BASH" }, ko.ToTarget);
            CollectionAssert.AreEqual(new[] { "EF_BASH" }, ko.Ground);
            CollectionAssert.AreEqual(new[] { "EF_BEGINSPELL" }, ko.Begin);
            Assert.IsTrue(ko.LaunchZcUseSkill);
            Assert.AreEqual(2, log.DecodedCount("skilleffectinfolist.lub"));
        }

        [Test]
        public void EffectList_Is_Read_As_Cp949()
        {
            AddSkillId();
            Add(Effect + "skilleffectinfolist.lub",
                Join("SKILL_EFFECT_INFO_LIST = { [SKID.KO_JYUMONJIKIRI] = { targetWaveFileName = \"effect\\\\T_", new byte[] { 0xC0, 0xFC, 0xB1, 0xE2 }, ".wav\" } }"));

            var t = Load(out var log);

            Assert.AreEqual(1, t.EffectList.Count);
            Assert.AreEqual("effect\\T_전기.wav", t.EffectList[0].TargetWaveFileName);
            Assert.AreEqual(0, log.UndecodableEntries.Count);
        }

        [Test]
        public void A_Missing_File_Is_Logged_And_The_Rest_Continues()
        {
            AddSkillId();
            Add(Effect + "effectid.lub", "EFID = { EF_BASH = 16 }");

            var t = Load(out var log);

            Assert.AreEqual(5, t.Skid.Ids["SM_BASH"]);
            Assert.AreEqual(16, t.EffectIds["EF_BASH"]);
            Assert.IsFalse(log.MissingFiles.Contains("skillid.lub"));
            Assert.IsTrue(log.MissingFiles.Contains("jobinheritlist.lub"));
            Assert.IsTrue(log.MissingFiles.Contains("skilltreeview.lub"));
            Assert.IsTrue(log.MissingFiles.Contains("skillinfolist_ptbr.lub"));
            Assert.IsTrue(log.MissingFiles.Contains("actorstate.lub"));
            Assert.IsTrue(log.MissingFiles.Contains("skilleffectinfolist.lub"));
            Assert.IsFalse(log.MissingFiles.Contains("effectid.lub"));
            Assert.AreEqual(0, t.JobIds.Count);
            Assert.AreEqual(0, t.Info.Count);
            Assert.AreEqual(0, t.EffectList.Count);
        }

        [Test]
        public void With_No_Files_At_All_Every_Table_Is_Empty_And_Nothing_Throws()
        {
            var t = Load(out var log);

            Assert.IsNotNull(t.Skid);
            Assert.AreEqual(0, t.Skid.Ids.Count);
            Assert.AreEqual(0, t.TreeByJob.Count);
            Assert.AreEqual(10, log.MissingFiles.Count);
            Assert.DoesNotThrow(() => RoSkillClientTables.Load(null, null));
        }

        [Test]
        public void A_File_That_Depends_On_A_Missing_One_Is_Listed_As_Undecodable_With_Its_Name()
        {
            Add(Info + "jobinheritlist.lub", "JOBID = { JT_NOVICE = 0 }");
            Add(Info + "skilltreeview.lub", "SKILL_TREEVIEW_FOR_JOB = { [JOBID.JT_NOVICE] = { [0] = SKID.NV_BASIC } }");

            var t = Load(out var log);

            Assert.AreEqual(0, t.TreeByJob.Count);
            Assert.IsTrue(log.MissingFiles.Contains("skillid.lub"));
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skilltreeview.lub|")));
            Assert.AreEqual(0, t.JobIds["JT_NOVICE"]);
        }

        [Test]
        public void An_Undecodable_Entry_Is_Listed_With_File_And_Key_And_The_Rest_Is_Kept()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub", "SKILL_INFO_LIST = { [SKID.NV_BASIC] = { SkillName = \"Basic\", MaxLv = 9 }, [SKID.SM_BASH] = 5 }");

            var t = Load(out var log);

            Assert.AreEqual(9, t.Info[1].MaxLv);
            Assert.IsFalse(t.Info.ContainsKey(5));
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skillinfolist.lub|SM_BASH|")), string.Join("; ", log.UndecodableEntries));
        }

        [Test]
        public void The_Skill_Info_List_May_Name_Jobs_Through_JOBID()
        {
            AddSkillId();
            Add(Info + "jobinheritlist.lub", "JOBID = { JT_NOVICE = 0 }\nJOB_INHERIT_LIST = { }");
            Add(Info + "skillinfolist.lub",
                "SKILL_INFO_LIST = { [SKID.NV_BASIC] = { SkillName = \"Basic\", MaxLv = 9, Job = { JOBID.JT_NOVICE, JOBID.JT_NOT_LISTED } } }");

            var t = Load(out var log);

            Assert.AreEqual(9, t.Info[1].MaxLv);
            Assert.IsFalse(log.UndecodableEntries.Any(e => e.StartsWith("skillinfolist.lub|")), string.Join("; ", log.UndecodableEntries));
        }

        [Test]
        public void A_Lua_Construct_The_Reader_Rejects_Lists_The_File_And_Does_Not_Stop_The_Others()
        {
            AddSkillId();
            Add(Effect + "skilleffectinfolist.lub", "SKILL_EFFECT_INFO_LIST = { [SKID.SM_BASH] = 1 + 2 }");
            Add(Effect + "effectid.lub", "EFID = { EF_BASH = 16 }");

            var t = Load(out var log);

            Assert.AreEqual(0, t.EffectList.Count);
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skilleffectinfolist.lub|")));
            Assert.AreEqual(16, t.EffectIds["EF_BASH"]);
        }

        [Test]
        public void Binary_Garbage_Is_Listed_Not_Thrown()
        {
            Add(Info + "skillid.lub", new byte[] { 0x1B, 0x4C, 0x75, 0x61, 0x00, 0x01 });

            RoSkillClientTables t = null;
            RoSkillDecodeLog log = null;
            Assert.DoesNotThrow(() => t = Load(out log));

            Assert.IsNotNull(t);
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skillid.lub|")));
        }

        // ---- SPEC-0019 (FR-1, FR-4, FR-6, FR-9): campos novos da lista base e slots da árvore ----

        [Test]
        public void SkillInfoList_Reads_SeparateLevels_Needs_SpAmount_And_MaxLv_Of_The_Base_List()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub",
                "SKILL_INFO_LIST = {\n" +
                "  [SKID.NV_BASIC] = { \"NV_BASIC\", SkillName = \"Basico\", MaxLv = 3, SpAmount = { 1, 2, 3 }, bSeperateLv = true,\n" +
                "    _NeedSkillList = { { SKID.SM_BASH, 3 }, { SKID.NV_FIRSTAID, 1 } } },\n" +
                "  [SKID.SM_BASH] = { \"SM_BASH\", SkillName = \"Golpe\", MaxLv = 10 },\n}");

            var t = Load(out var log);

            var basic = t.Info[1];
            Assert.IsTrue(basic.SeparateLevels);
            Assert.AreEqual(3, basic.MaxLv);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, basic.SpAmount);
            Assert.AreEqual(2, basic.Needs.Length);
            Assert.AreEqual((5, 3), basic.Needs[0], "na ordem do arquivo");
            Assert.AreEqual((6, 1), basic.Needs[1]);

            var bash = t.Info[5];
            Assert.IsFalse(bash.SeparateLevels, "ausente: falso");
            Assert.AreEqual(0, bash.Needs.Length);
            Assert.AreEqual(0, bash.SpAmount.Length);
            Assert.AreEqual(0, log.UndecodableEntries.Count, "ausente não gera aviso: " + string.Join("; ", log.UndecodableEntries));
        }

        [Test]
        public void SkillInfoList_WrongTypes_Leave_That_Value_Empty_And_List_It_The_Rest_Is_Kept()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub",
                "SKILL_INFO_LIST = {\n" +
                "  [SKID.NV_BASIC] = { SkillName = \"Basico\", MaxLv = 9, bSeperateLv = 1, _NeedSkillList = 5, SpAmount = { 1, \"a\" } },\n" +
                "  [SKID.SM_BASH] = { SkillName = \"Golpe\", MaxLv = 10, _NeedSkillList = { { SKID.NV_BASIC, 1 }, 7 }, SpAmount = { 4, 5 } },\n}");

            var t = Load(out var log);

            var basic = t.Info[1];
            Assert.AreEqual(9, basic.MaxLv, "o resto da entrada fica");
            Assert.IsFalse(basic.SeparateLevels);
            Assert.AreEqual(0, basic.Needs.Length);
            Assert.AreEqual(0, basic.SpAmount.Length);
            var bash = t.Info[5];
            Assert.AreEqual(0, bash.Needs.Length, "par que não é tabela: o valor fica vazio");
            CollectionAssert.AreEqual(new[] { 4, 5 }, bash.SpAmount);
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skillinfolist.lub|NV_BASIC|")), string.Join("; ", log.UndecodableEntries));
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skillinfolist.lub|SM_BASH|")), string.Join("; ", log.UndecodableEntries));
        }

        [Test]
        public void SkillInfoList_A_Need_Pair_Without_Level_Is_Level_1_Keeps_The_Others_And_Is_Not_Listed()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub",
                "SKILL_INFO_LIST = { [SKID.SM_BASH] = { SkillName = \"Golpe\", MaxLv = 10, _NeedSkillList = { { SKID.NV_BASIC }, { SKID.NV_FIRSTAID, 3 } } } }");

            var t = Load(out var log);

            Assert.AreEqual(new[] { (1, 1), (6, 3) }, t.Info[5].Needs);
            Assert.IsFalse(log.UndecodableEntries.Any(e => e.StartsWith("skillinfolist.lub|SM_BASH|")), string.Join("; ", log.UndecodableEntries));
        }

        [Test]
        public void SkillInfoList_A_Need_With_An_Unknown_Skill_Drops_The_Pair_And_Lists_It()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub",
                "SKILL_INFO_LIST = { [SKID.SM_BASH] = { SkillName = \"Golpe\", MaxLv = 10, _NeedSkillList = { { SKID.NV_BASIC, 2 }, { SKID.NO_SUCH_SKILL, 1 } } } }");

            var t = Load(out var log);

            Assert.AreEqual(new[] { (1, 2) }, t.Info[5].Needs);
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skillinfolist.lub|SM_BASH|")), string.Join("; ", log.UndecodableEntries));
        }

        [Test]
        public void The_Language_Lists_Do_Not_Fill_The_New_Fields_Only_The_Base_List_Does()
        {
            AddSkillId();
            Add(Info + "skillinfolist.lub", "SKILL_INFO_LIST = { [SKID.NV_BASIC] = { SkillName = \"Basico\", MaxLv = 9 } }");
            Add(Info + "skillinfolist_enus.lub",
                "SkillInfoList_string = { [SKID.NV_BASIC] = { SkillName = \"Basic Skill\", bSeperateLv = true, SpAmount = { 7 }, _NeedSkillList = { { SKID.SM_BASH, 1 } } } }");

            var t = Load(out _);

            Assert.IsFalse(t.Info[1].SeparateLevels);
            Assert.AreEqual(0, t.Info[1].SpAmount.Length);
            Assert.AreEqual(0, t.Info[1].Needs.Length);
            Assert.AreEqual("Basic Skill", t.Info[1].Names[(int)SkillLanguage.EnUs]);
        }

        [Test]
        public void SkillTreeView_Keeps_The_Slot_Numbers_In_TreeSlotsByJob_Parallel_To_TreeByJob()
        {
            AddSkillId();
            Add(Info + "jobinheritlist.lub",
                "JOBID = { JT_NOVICE = 0, JT_SWORDMAN = 1 }\nJOB_INHERIT_LIST = { [JOBID.JT_SWORDMAN] = JOBID.JT_NOVICE }");
            Add(Info + "skilltreeview.lub",
                "SKILL_TREEVIEW_FOR_JOB = {\n" +
                "  [JOBID.JT_NOVICE] = { [7] = SKID.NV_FIRSTAID, [0] = SKID.NV_BASIC },\n" +
                "  [JOBID.JT_SWORDMAN] = { [14] = SKID.SM_BASH },\n}");

            var t = Load(out _);

            Assert.AreEqual(new[] { 1, 6 }, t.TreeByJob[0]);
            Assert.AreEqual(new[] { 0, 7 }, t.TreeSlotsByJob[0], "ordenados como TreeByJob");
            Assert.AreEqual(new[] { 14 }, t.TreeSlotsByJob[1]);
            Assert.AreEqual(t.TreeByJob.Count, t.TreeSlotsByJob.Count);
        }

        // ---- SPEC-0019 FR-10: skilldescript.lub ----

        const string DescriptionsPending = "T1.8: leitura de skilldescript.lub (RoSkillClientTables.ReadDescriptions)";

        void AddDescriptions(string entries) =>
            Add(Info + "skilldescript.lub", "SKILL_DESCRIPT = {\n" + entries + "\n}");

        [Test, Ignore(DescriptionsPending)]
        public void Descriptions_Drop_The_Title_And_Keep_The_Lines_In_Order()
        {
            AddSkillId();
            AddDescriptions("  [SKID.NV_BASIC] = { \"Titulo\", \"Nivel maximo : 9\", \"Descricao:\", \"texto\" },\n  [SKID.SM_BASH] = { \"Golpe\" },");

            var t = Load(out var log);

            CollectionAssert.AreEqual(new[] { "Nivel maximo : 9", "Descricao:", "texto" }, t.Descriptions[1]);
            Assert.AreEqual(0, t.Descriptions[5].Length, "só o título: nenhuma linha");
            Assert.AreEqual(2, log.DecodedCount("skilldescript.lub"));
        }

        [Test, Ignore(DescriptionsPending)]
        public void Descriptions_Turn_Caret_Colors_Into_Color_Tags_And_Close_The_Open_One_At_The_End_Of_The_Line()
        {
            AddSkillId();
            AddDescriptions("  [SKID.NV_BASIC] = { \"T\", \"^FF0000Vermelho^000000 normal\", \"^0000FFazul sem fechar\", \"sem cor\" },");

            var t = Load(out _);

            Assert.AreEqual("<color=#FF0000>Vermelho</color> normal", t.Descriptions[1][0]);
            Assert.AreEqual("<color=#0000FF>azul sem fechar</color>", t.Descriptions[1][1], "cor aberta no fim é fechada ali");
            Assert.AreEqual("sem cor", t.Descriptions[1][2]);
        }

        [Test, Ignore(DescriptionsPending)]
        public void Descriptions_Turn_The_Separator_Into_A_Bar_Only_On_Table_Lines()
        {
            AddSkillId();
            Add(Info + "skilldescript.lub", Join(
                "SKILL_DESCRIPT = { [SKID.NV_BASIC] = { \"T\", \"N", new byte[] { 0xED }, "vel l Teleporte l Custo de SP\", \"[Nv 1]: Teleporte l 10\", \"texto com l no meio\" } }"));

            var t = Load(out _);

            Assert.AreEqual("Nível | Teleporte | Custo de SP", t.Descriptions[1][0]);
            Assert.AreEqual("[Nv 1]: Teleporte | 10", t.Descriptions[1][1]);
            Assert.AreEqual("texto com l no meio", t.Descriptions[1][2], "linha que não é de tabela fica como está");
        }

        [Test, Ignore(DescriptionsPending)]
        public void Descriptions_Escape_A_Literal_Less_Than_Sign()
        {
            AddSkillId();
            AddDescriptions("  [SKID.NV_BASIC] = { \"T\", \"se a < b e ^FF0000c<d^000000\" },");

            var t = Load(out _);

            string line = t.Descriptions[1][0];
            string withoutColorTags = System.Text.RegularExpressions.Regex.Replace(line, "</?color(=#[0-9A-Fa-f]{6})?>", "");
            Assert.IsFalse(withoutColorTags.Contains("<"), "nenhum '<' cru além das tags de cor: " + line);
            StringAssert.Contains("<color=#FF0000>", line);
        }

        [Test, Ignore(DescriptionsPending)]
        public void Descriptions_An_Entry_That_Is_Not_A_String_Table_Is_Listed_And_Has_No_Description()
        {
            AddSkillId();
            AddDescriptions("  [SKID.NV_BASIC] = 5,\n  [SKID.SM_BASH] = { \"Golpe\", \"linha\" },");

            var t = Load(out var log);

            Assert.IsFalse(t.Descriptions.ContainsKey(1));
            CollectionAssert.AreEqual(new[] { "linha" }, t.Descriptions[5]);
            Assert.IsTrue(log.UndecodableEntries.Any(e => e.StartsWith("skilldescript.lub|NV_BASIC|")), string.Join("; ", log.UndecodableEntries));
        }
    }
}
