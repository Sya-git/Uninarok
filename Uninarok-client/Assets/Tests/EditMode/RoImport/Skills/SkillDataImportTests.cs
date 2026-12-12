using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Effects;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Skills;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 4.6 (FR-1, FR-8, FR-11): the importer over a small synthetic client (plain-text lub files), server db and authored CSVs in a
    /// temporary folder, writing to a throwaway output root. Sounds and effect keys are the test hooks of <see cref="RoImportOptions"/>,
    /// so no real client file, sound catalog or effect index is needed. The <c>effects.txt</c> and the ledgers are temporary too.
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

        const string LineKey = "texture/effect/_imported/7/0.part";

        string _tmp, _data, _authored, _db, _effects, _ledger;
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

            _ledger = Path.Combine(_tmp, "ledger");
            string copy = Path.Combine(_tmp, "copy");
            _effects = Path.Combine(copy, "src", "fx", "effects.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_effects));
            File.WriteAllText(Path.Combine(copy, "LICENSE-MIT"), "texto MIT de teste");
            File.WriteAllText(Path.Combine(copy, "LICENSE-APACHE"), "texto Apache de teste");
            File.WriteAllText(_effects, "# sem linhas\n");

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
            Client(Info + "skilldescript.lub", "SKILL_DESCRIPT = { [SKID.NV_BASIC] = { \"Basic\", \"linha\" }, [SKID.SM_BASH] = { \"Bash\" } }");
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
            EffectsTxtPath = _effects,
            LedgerFolder = _ledger,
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

        // Duas linhas part (uma com textura ausente) e a relação que usa o efeito delas.
        void WriteEffectLines()
        {
            Client("texture/effect/keep.txt", "");
            File.Copy(Path.Combine(RoFolderSourceTests.FixtureRoot, "texture", "a.bmp"), Path.Combine(_data, "texture", "effect", "a.bmp"));
            File.WriteAllText(_effects, string.Join("\n",
                "part\t7\t3D\tfile=effect\\a.bmp;duration=500",
                "part\t7\t2D\tfile=effect\\gone.bmp;duration=300",
                "struck\t5\ttarget\t7") + "\n");
        }

        // Conteúdo e data de escrita de todo arquivo gerado: os assets (com o índice e o aviso) e os ledgers.
        Dictionary<string, string> Snapshot()
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string folder in new[] { RoImportTestRoot.FullPath(RoImportTestRoot.Folder), _ledger })
                if (Directory.Exists(folder))
                    foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                        files[file] = File.GetLastWriteTimeUtc(file).Ticks + " " + Convert.ToBase64String(File.ReadAllBytes(file));
            return files;
        }

        string SkillAssetFile(string name) => RoImportTestRoot.FullPath(RoOutputPaths.Data(_roots, "Skills", name, ".asset"));

        EffectCatalogIndex Index() => AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(RoEffectOutputPaths.Index(_roots));

        IEnumerable<string> Messages(LogType type) => _logs.Where(l => l.Key == type).Select(l => l.Value);

        // ---- tests ----

        [Test]
        public void Fr1_TheFirstRunWritesTheSevenAssets_TheSecondRunWritesNothing()
        {
            var first = Import();
            Assert.AreEqual(7, first.Written);
            Assert.AreEqual(0, first.Unchanged);

            var second = Import();

            Assert.AreEqual(0, second.Written, "a second run changes nothing (FR-1)");
            Assert.AreEqual(7, second.Unchanged);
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

            Assert.AreEqual(7, result.Written, "the run finished and wrote its assets");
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
        public void Fr11_WithTheSource_TheLineKeysAreIndexedBeforeTheBuild_AndASecondRunChangesNothing()
        {
            WriteEffectLines();
            var options = Options();
            options.SkillEffectKeyExists = null;   // the index of the run's roots

            var first = RoSkillDataImporter.Run(options);

            Assert.AreEqual(7, first.Written);
            int at = Array.IndexOf(Index().Keys, LineKey);
            Assert.GreaterOrEqual(at, 0, "the line asset is indexed");
            Assert.IsFalse(Index().SourceMissing[at]);
            Assert.IsFalse(first.ListingText.Contains(LineKey), "the build saw the new key");
            var db = ReadBack();
            Assert.IsTrue(db.TryGetEffect(7, out var entry));
            Assert.AreEqual(LineKey, db.Parts(entry).ToArray()[0].Asset);
            StringAssert.Contains("source: " + _effects + ", revision", first.ListingText);
            StringAssert.Contains("line asset textures missing: 1", first.ListingText);
            string notice = RoImportTestRoot.FullPath(_roots.Art + "/effect/texture/effect/_imported/NOTICE-rustnarok.txt");
            StringAssert.Contains("texto MIT de teste", File.ReadAllText(notice), "the licences come from the run's copy");
            var before = Snapshot();

            var second = RoSkillDataImporter.Run(options);

            Assert.AreEqual(0, second.Written);
            CollectionAssert.AreEquivalent(before, Snapshot(), "a second run changes no asset (FR-11)");
        }

        [Test]
        public void Fr11_WithoutTheLocalCopy_Warns_AndKeepsTheLineAssetsAndTheEffectTables()
        {
            WriteEffectLines();
            Import();
            var before = Snapshot();
            byte[] effects = File.ReadAllBytes(SkillAssetFile("EffectTable"));
            byte[] skillEffects = File.ReadAllBytes(SkillAssetFile("SkillEffects"));

            // Edits that would change the two tables and one of the other four.
            Csv("effects", RoSkillCsv.EffectsHeader, "e", Part("16", "EF_BASH", 0, "a/a.str"));
            Csv("motions", RoSkillCsv.MotionsHeader, "b", "NV_BASIC,player,,,Attack,,,,Lead,1");
            _effects = Path.Combine(_tmp, "no-copy", "effects.txt");
            _logs.Clear();

            var result = Import();

            Assert.IsFalse(result.Data.HasImported);
            Assert.AreEqual(1, Messages(LogType.Warning).Count(m => m.Contains("SourceMissing") && m.Contains("effects.txt not found")));
            StringAssert.Contains("source: ausente (" + _effects + ")", result.ListingText);
            CollectionAssert.AreEqual(effects, File.ReadAllBytes(SkillAssetFile("EffectTable")));
            CollectionAssert.AreEqual(skillEffects, File.ReadAllBytes(SkillAssetFile("SkillEffects")));
            Assert.AreEqual(1, result.Written, "the other assets follow their sources");
            Assert.AreEqual(SkillAction.Attack, ReadBack().Motion(Basic, CasterKind.Player).Use);
            var after = Snapshot();
            foreach (var file in before.Where(f => !f.Key.Contains("SkillMotions")))
                Assert.AreEqual(file.Value, after[file.Key], file.Key);
            Assert.AreEqual(before.Count, after.Count);
        }

        [Test]
        public void Fr11_TheListing_ReadsTheSource_AndWritesNothing()
        {
            WriteEffectLines();
            var options = Options();
            options.SkillEffectKeyExists = null;
            var before = Snapshot();

            var result = RoSkillDataImporter.Run(options, write: false);

            Assert.IsTrue(result.Data.HasImported);
            StringAssert.Contains("source: " + _effects + ", revision", result.ListingText);
            StringAssert.Contains("line asset textures missing: 1", result.ListingText);
            Assert.IsFalse(result.ListingText.Contains(LineKey), "a key the import would create is not listed as missing");
            CollectionAssert.AreEquivalent(before, Snapshot());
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
