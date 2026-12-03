using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Skills;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 4.6 (FR-1, FR-8): the importer over a small synthetic client (plain-text lub files), server db and authored CSVs in a
    /// temporary folder, writing to a throwaway output root. Sounds and effect keys are the test hooks of <see cref="RoImportOptions"/>,
    /// so no real client file, sound catalog or effect index is needed.
    /// </summary>
    public class SkillDataImportTests
    {
        const string Info = "luafiles514/lua files/skillinfoz/";
        const string Effect = "luafiles514/lua files/skilleffectinfo/";
        const int Basic = 1, Bash = 5;

        const string ServerDb = @"
skill_db: (
{
	Id: 1
	Name: ""NV_BASIC""
}, {
	Id: 5
	Name: ""SM_BASH""
}
)
";

        sealed class MapLookup : ISoundLookup
        {
            public readonly Dictionary<string, SoundCue> Names = new Dictionary<string, SoundCue>(SoundKey.Comparer);

            public bool TryResolve(string name, out SoundCue cue)
            {
                if (name != null && Names.TryGetValue(name, out cue)) return true;
                cue = null;
                return false;
            }
        }

        string _tmp, _data, _authored, _db;
        RoOutputRoots _roots;
        SoundCue _cueBash, _cueOther;
        MapLookup _sounds;
        readonly List<KeyValuePair<LogType, string>> _logs = new List<KeyValuePair<LogType, string>>();

        [SetUp]
        public void SetUp()
        {
            _tmp = Path.Combine(Path.GetTempPath(), "SkillDataImportTests", Guid.NewGuid().ToString("N"));
            _data = Path.Combine(_tmp, "data");
            _authored = Path.Combine(_tmp, "authored");
            _db = Path.Combine(_tmp, "skill_db.conf");
            Directory.CreateDirectory(_data);
            Directory.CreateDirectory(_authored);
            File.WriteAllText(_db, ServerDb);

            WriteClient();
            WriteMessages();
            Csv("actor-states", RoSkillCsv.ActorStatesHeader, "a", "ST_ATTACK2,Attack2,Lead,1");
            Csv("motions", RoSkillCsv.MotionsHeader, "a",
                "default,player,Skill,1,Skill,,,0,Lead,1",
                "default,doram,,,Attack2,,,,Lead,1",
                "default,monster,,,Attack,,,,Lead,1");

            _roots = RoImportTestRoot.Create();
            AssetDatabase.CreateFolder(RoImportTestRoot.Folder, "Cues");
            _cueBash = NewCue("Bash");
            _cueOther = NewCue("Other");
            _sounds = new MapLookup();
            _sounds.Names["effect/bash"] = _cueBash;
            _sounds.Names["effect/other"] = _cueOther;

            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (Directory.Exists(_tmp)) Directory.Delete(_tmp, recursive: true);
            RoImportTestRoot.Delete();
        }

        void OnLog(string message, string stack, LogType type) => _logs.Add(new KeyValuePair<LogType, string>(type, message));

        // ---- fixtures ----

        SoundCue NewCue(string name)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            AssetDatabase.CreateAsset(cue, RoImportTestRoot.Folder + "/Cues/" + name + ".asset");
            return cue;
        }

        void Client(string relative, string text)
        {
            string disk = Path.Combine(_data, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(disk));
            File.WriteAllText(disk, text, new UTF8Encoding(false));
        }

        void WriteClient(string basName = "Golpe")
        {
            Client(Info + "skillid.lub", "SKID = { NV_BASIC = 1, SM_BASH = 5 }");
            Client(Info + "jobinheritlist.lub",
                "JOBID = { JT_NOVICE = 0, JT_SWORDMAN = 1 }\nJOB_INHERIT_LIST = { [JOBID.JT_SWORDMAN] = JOBID.JT_NOVICE }");
            Client(Info + "skilltreeview.lub",
                "SKILL_TREEVIEW_FOR_JOB = { [JOBID.JT_NOVICE] = { [0] = SKID.NV_BASIC }, [JOBID.JT_SWORDMAN] = { [0] = SKID.SM_BASH } }");
            Client(Info + "skillinfolist.lub",
                "SKILL_INFO_LIST = {\n  [SKID.NV_BASIC] = { \"NV_BASIC\", SkillName = \"Habilidades\", MaxLv = 9 },\n" +
                "  [SKID.SM_BASH] = { \"SM_BASH\", SkillName = \"" + basName + "\", MaxLv = 10 },\n}");
            foreach (string lang in new[] { "enus", "eses" })
                Client(Info + "skillinfolist_" + lang + ".lub",
                    "SkillInfoList_string = { [SKID.NV_BASIC] = { SkillName = \"Basic " + lang + "\" }, [SKID.SM_BASH] = { SkillName = \"Bash " + lang + "\" } }");
            // No names: the pt-BR names stay the base list's (the _ptbr list wins only where it has a name).
            Client(Info + "skillinfolist_ptbr.lub", "SkillInfoList_string = { [SKID.NV_BASIC] = { }, [SKID.SM_BASH] = { } }");
            Client(Effect + "actorstate.lub", "ACTOR_STATE = { ST_STAND = 0, ST_ATTACK2 = 13 }");
            Client(Effect + "effectid.lub", "EFID = { EF_BEGINSPELL = 12, EF_BASH = 16 }");
            Client(Effect + "skilleffectinfolist.lub",
                "SKILL_EFFECT_INFO_LIST = { [SKID.SM_BASH] = { beginMotionType = ACTOR_STATE.ST_ATTACK2, effectID = { EFID.EF_BASH } } }");
        }

        void WriteMessages()
        {
            string B(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
            string line = string.Join(",", B("MSI_USESKILL_FAIL_SP_INSUFFICIENT"), B("ko"), B("Not enough SP"), "", "", "", "", B("SP insuficiente"), "", B("SP insuficiente"));
            File.WriteAllText(Path.Combine(_data, "msgstringtable_ml.csv"), line + "\n", new UTF8Encoding(false));
        }

        void Csv(string folder, string[] header, string file, params string[] lines)
        {
            string dir = Path.Combine(_authored, folder);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, file + ".csv"), string.Join("\n", new[] { string.Join(",", header) }.Concat(lines)) + "\n", new UTF8Encoding(false));
        }

        static string Part(string effect, string name, int part, string asset, string wav = "", string delay = "") =>
            string.Join(",", effect, name, part.ToString(), "Str", asset, wav, delay, "", "", "", "", "", "", "", "", "Lead", "1");

        RoImportOptions Options() => new RoImportOptions
        {
            Source = new RoFolderSource(_data),
            Roots = _roots,
            SkillDbPath = _db,
            SkillAuthoredFolder = _authored,
            SkillSounds = _sounds,
            SkillEffectKeyExists = _ => true,
            ShowProgress = false,
        };

        RoSkillDataImportResult Import() => RoSkillDataImporter.Run(Options());

        T Load<T>(string name) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(RoOutputPaths.Data(_roots, "Skills", name, ".asset"));
            Assert.IsNotNull(asset, name + " was not written");
            return asset;
        }

        SkillDatabase ReadBack() => SkillDatabase.Create(
            Load<SkillCatalogAsset>("SkillCatalog"), Load<SkillMotionAsset>("SkillMotions"), Load<EffectTableAsset>("EffectTable"),
            Load<SkillEffectAsset>("SkillEffects"), Load<SkillMessageAsset>("SkillMessages"), Load<SkillConstantsAsset>("SkillConstants"));

        IEnumerable<string> Messages(LogType type) => _logs.Where(l => l.Key == type).Select(l => l.Value);

        // ---- tests ----

        [Test]
        public void Fr1_TheFirstRunWritesTheSixAssets_TheSecondRunWritesNothing()
        {
            var first = Import();
            Assert.AreEqual(6, first.Written);
            Assert.AreEqual(0, first.Unchanged);

            var second = Import();

            Assert.AreEqual(0, second.Written, "a second run changes nothing (FR-1)");
            Assert.AreEqual(6, second.Unchanged);
            Assert.AreEqual(first.ListingText, second.ListingText, "the listing is deterministic");
        }

        [Test]
        public void Fr1_TheAssetsHoldTheDecodedNames_ReadBackThroughTheFacade()
        {
            Import();

            var db = ReadBack();

            Assert.AreEqual("Bash enus", db.DisplayName(Bash));
            Assert.AreEqual("Golpe", db.DisplayName(Bash, SkillLanguage.PtBr));
            Assert.IsTrue(db.TryGetJob(1, out var swordman));
            CollectionAssert.AreEqual(new[] { Bash }, db.SkillsOf(swordman).ToArray());
        }

        [Test]
        public void Fr8_AnExpectedFileThatWasRemoved_DoesNotStopTheRun_AndIsListedAndWarnedOnce()
        {
            File.Delete(Path.Combine(_data, Effect + "effectid.lub"));

            var result = Import();

            Assert.AreEqual(6, result.Written, "the run finished and wrote its assets");
            var missing = result.Report.Problems("missing client files");
            Assert.AreEqual(1, missing.Count);
            StringAssert.Contains("effectid.lub", missing[0]);
            StringAssert.Contains("missing client files (1)", result.ListingText);
            Assert.AreEqual(1, Messages(LogType.Warning).Count(m => m.Contains("missing: effectid.lub")), "one warning for the file");
            Assert.AreEqual(1, Messages(LogType.Log).Count(m => m.StartsWith("Skill data listing", StringComparison.Ordinal)), "one log entry for the listing");
            Assert.AreEqual(0, Messages(LogType.Error).Count());
        }

        [Test]
        public void Fr1_ACsvEdit_ChangesTheQuery()
        {
            Import();
            Assert.AreEqual(SkillAction.Skill, ReadBack().Motion(Basic, CasterKind.Player).Use, "the caster default before the edit");

            Csv("motions", RoSkillCsv.MotionsHeader, "b", "NV_BASIC,player,,,Attack,,,,Lead,1");
            var edited = Import();

            Assert.GreaterOrEqual(edited.Written, 1);
            Assert.GreaterOrEqual(edited.Unchanged, 1, "only the assets that changed are written");
            var motion = ReadBack().Motion(Basic, CasterKind.Player);
            Assert.AreEqual(SkillAction.Attack, motion.Use);
            Assert.AreEqual(MotionOrigin.Authored, motion.Origin);
            Assert.AreEqual(0, Import().Written, "and the run after the edit is a no-op again");
        }

        [Test]
        public void Fr1_AWavEditChangesTheCue_AndADelayEditChangesTheDelay()
        {
            string row(string wav, string delay) => Part("16", "EF_BASH", 0, "a/a.str", wav, delay);
            Csv("effects", RoSkillCsv.EffectsHeader, "e", row("effect\\bash.wav", "300"));
            Import();
            var db = ReadBack();
            Assert.IsTrue(db.TryGetEffect(16, out var entry));
            var part = db.Parts(entry).ToArray()[0];
            Assert.AreEqual(_cueBash, part.Cue);
            Assert.AreEqual(300, part.DelayMs);

            Csv("effects", RoSkillCsv.EffectsHeader, "e", row("effect\\other.wav", "300"));
            var wavEdit = Import();
            Assert.GreaterOrEqual(wavEdit.Written, 1);
            db = ReadBack();
            Assert.IsTrue(db.TryGetEffect(16, out entry));
            part = db.Parts(entry).ToArray()[0];
            Assert.AreEqual(_cueOther, part.Cue, "the wav edit changed the cue");
            Assert.AreEqual(300, part.DelayMs);

            Csv("effects", RoSkillCsv.EffectsHeader, "e", row("effect\\other.wav", "450"));
            var delayEdit = Import();
            Assert.GreaterOrEqual(delayEdit.Written, 1);
            db = ReadBack();
            Assert.IsTrue(db.TryGetEffect(16, out entry));
            part = db.Parts(entry).ToArray()[0];
            Assert.AreEqual(_cueOther, part.Cue);
            Assert.AreEqual(450, part.DelayMs, "the delay edit changed the delay");
        }

        [Test]
        public void Fr8_AnAuthoredRowSurvivesANewDecoding_AndItsConflictIsPrintedEveryRun()
        {
            Csv("motions", RoSkillCsv.MotionsHeader, "b", "SM_BASH,player,,,Attack,,,,Lead,1");

            var first = Import();
            Assert.AreEqual(1, first.Report.Conflicts.Count);
            StringAssert.Contains("SM_BASH", first.Report.Conflicts[0]);
            StringAssert.Contains("ST_ATTACK2", first.Report.Conflicts[0]);
            Assert.AreEqual(SkillAction.Attack, ReadBack().Motion(Bash, CasterKind.Player).Use, "the authored row beats the client state");

            WriteClient("Golpe novo");   // the client files change: a new decoding
            _logs.Clear();
            var second = Import();

            Assert.AreEqual(1, second.Report.Conflicts.Count, "the conflict is listed again");
            var db = ReadBack();
            Assert.AreEqual("Golpe novo", db.DisplayName(Bash, SkillLanguage.PtBr), "the new decoding reached the asset");
            var motion = db.Motion(Bash, CasterKind.Player);
            Assert.AreEqual(SkillAction.Attack, motion.Use, "the authored row survived it");
            Assert.AreEqual(MotionOrigin.Authored, motion.Origin);
            var printed = Messages(LogType.Log).Where(m => m.StartsWith("Skill data listing", StringComparison.Ordinal)).ToArray();
            Assert.AreEqual(1, printed.Length);
            StringAssert.Contains("conflicts (1)", printed[0]);
            StringAssert.Contains("SM_BASH", printed[0], "the conflict is in the printed listing");
        }

        [Test]
        public void Fr8_WithoutWriting_NoAssetIsTouched()
        {
            var result = RoSkillDataImporter.Run(Options(), write: false);

            Assert.AreEqual(0, result.Written + result.Unchanged);
            StringAssert.Contains("Skill data listing", result.ListingText);
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<SkillCatalogAsset>(RoOutputPaths.Data(_roots, "Skills", "SkillCatalog", ".asset")));
        }
    }
}
