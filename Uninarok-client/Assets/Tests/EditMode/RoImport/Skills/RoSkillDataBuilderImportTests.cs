using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;
using UnityEngine;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-4, FR-5 e FR-11 (PLAN-0014 4.5, 4.8): as regras de importação do builder sobre um effects.txt sintético.</summary>
    public class RoSkillDataBuilderImportTests
    {
        sealed class EffectsCsv : IRoSkillCsvSource
        {
            readonly string _text;

            public EffectsCsv(params string[] rows) =>
                _text = rows.Length == 0 ? null : string.Join("\n", new[] { string.Join(",", RoSkillCsv.EffectsHeader) }.Concat(rows));

            public IReadOnlyList<string> ListFiles(string folder) =>
                folder == "effects" && _text != null ? new[] { "t0.csv" } : Array.Empty<string>();

            public string ReadText(string folder, string file) => _text;
        }

        sealed class FolderCsv : IRoSkillCsvSource
        {
            readonly Dictionary<string, List<string>> _rows = new Dictionary<string, List<string>>();

            public FolderCsv(params (string Folder, string Row)[] rows)
            {
                foreach (var (folder, row) in rows)
                {
                    if (!_rows.TryGetValue(folder, out var list))
                        _rows[folder] = list = new List<string> { string.Join(",", Header(folder)) };
                    list.Add(row);
                }
            }

            static string[] Header(string folder)
            {
                switch (folder)
                {
                    case "flags": return RoSkillCsv.FlagsHeader;
                    case "globals": return RoSkillCsv.GlobalsHeader;
                    case "families": return RoSkillCsv.FamiliesHeader;
                    case "effects": return RoSkillCsv.EffectsHeader;
                    default: return RoSkillCsv.SkillEffectsHeader;
                }
            }

            public IReadOnlyList<string> ListFiles(string folder) => _rows.ContainsKey(folder) ? new[] { "t0.csv" } : Array.Empty<string>();

            public string ReadText(string folder, string file) => string.Join("\n", _rows[folder]);
        }

        sealed class CountingLookup : ISoundLookup
        {
            public readonly List<string> Asked = new List<string>();
            readonly ISoundLookup _inner;

            public CountingLookup(ISoundLookup inner) { _inner = inner; }

            public bool TryResolve(string name, out SoundCue cue)
            {
                Asked.Add(name);
                return _inner.TryResolve(name, out cue);
            }
        }

        readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) UnityEngine.Object.DestroyImmediate(o);
            _made.Clear();
        }

        SoundCue NewCue()
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            _made.Add(cue);
            return cue;
        }

        static RoEffectsTxt Source(params string[] lines)
        {
            RoEffectsTxt source = RoEffectsTxt.Parse(string.Join("\n", lines), "abc123");
            Assert.IsEmpty(source.Problems);
            return source;
        }

        static RoSkillDataResult Build(RoEffectsTxt imported, ISoundLookup sounds = null, Func<string, bool> exists = null,
                                       params string[] authoredEffects)
        {
            var client = RoSkillClientTables.ForTests();
            Assert.IsTrue(RoSkillTable.TryRead("SKID = { NV_BASIC = 1 }", out var skid, out var reason), reason);
            client.Skid = skid;
            var authored = RoSkillAuthored.Load(new EffectsCsv(authoredEffects));
            Assert.IsEmpty(authored.Issues);
            return RoSkillDataBuilder.Build(client, null, null, authored, sounds, exists, imported: imported);
        }

        static EffectEntry Entry(RoSkillDataResult r, int id) => r.Effects.Single(e => e.Id == id);

        static EffectPart[] Parts(RoSkillDataResult r, int id)
        {
            EffectEntry entry = Entry(r, id);
            return r.EffectParts.Skip(entry.FirstPart).Take(entry.PartCount).ToArray();
        }

        [Test]
        public void Str_UsesTheFirstVariant_AndTheLengthInTicks() // FR-11, D17
        {
            var r = Build(Source("str\t89\tStormGust%d\t-\t1\t2\t4", "str\t90\tFlat\t-\t0", "length\t89\t50"));

            EffectPart storm = Parts(r, 89).Single();
            Assert.AreEqual(EffectPartKind.Str, storm.Kind);
            Assert.AreEqual("texture/effect/stormgust2.str", storm.Asset);
            Assert.AreEqual(800, storm.DurationMs);
            Assert.IsTrue(storm.Attached);
            Assert.AreEqual(0, Parts(r, 90).Single().DurationMs);
            Assert.IsFalse(Parts(r, 90).Single().Attached);
            Assert.AreEqual(DataSource.Imported, Entry(r, 89).Source);
            Assert.IsTrue(Entry(r, 89).ToCheck);
        }

        [Test]
        public void Rows_BecomePartsNamedByKeyFor() // FR-11
        {
            RoEffectsTxt source = Source(
                "part\t7\t2D\tattachedEntity=true;duration=250",
                "part\t7\t3D\tattachedEntity=false;duration=250",
                "ring\t7\tduration=100",
                "spr\t7\tsmoke\t1\tduration=100",
                "func\t7\tquake\t200\t650");
            var r = Build(source);

            EffectPart[] parts = Parts(r, 7);
            CollectionAssert.AreEqual(
                new[] { EffectPartKind.Part, EffectPartKind.Part, EffectPartKind.Ring, EffectPartKind.Spr, EffectPartKind.Shake },
                parts.Select(p => p.Kind).ToArray());
            CollectionAssert.AreEqual(source.Rows[7].Select(RoEffectRowParser.KeyFor).ToArray(), parts.Select(p => p.Asset).ToArray());
            CollectionAssert.AreEqual(new[] { true, false, false, true, false }, parts.Select(p => p.Attached).ToArray());
            foreach (EffectPart p in parts)
            {
                Assert.AreEqual(1, p.Duplicates);
                Assert.AreEqual(0, p.DelayMs);
                Assert.AreEqual(0, p.DurationMs);
                Assert.IsFalse(p.Loop);
                Assert.AreEqual(1f, p.Scale);
            }
        }

        [Test]
        public void Wav_WithoutDelayGoesToTheFirstFreePart_TheOthersAreSoundParts() // FR-4, FR-11
        {
            var centre = new FakeSoundCentre();
            SoundCue cue = NewCue();
            centre.Names["effect/a"] = cue;
            var sounds = new CountingLookup(centre);
            var r = Build(Source(
                "str\t5\tx\t-\t0",
                "wav\t5\teffect\\late\t250",
                "wav\t5\teffect\\a\t0",
                "wav\t5\teffect\\b%d\t0\t3\t5",
                "wav\t6\teffect\\a\t0"), sounds);

            EffectPart[] parts = Parts(r, 5);
            CollectionAssert.AreEqual(new[] { EffectPartKind.Str, EffectPartKind.Sound, EffectPartKind.Sound }, parts.Select(p => p.Kind).ToArray());
            CollectionAssert.AreEqual(new[] { "effect\\a", "effect\\late", "effect\\b3" }, parts.Select(p => p.Wav).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 250, 0 }, parts.Select(p => p.DelayMs).ToArray());
            Assert.AreSame(cue, parts[0].Cue);
            Assert.IsNull(parts[1].Cue);
            Assert.AreEqual("", parts[1].Asset);
            Assert.AreSame(cue, Parts(r, 6).Single().Cue);
            Assert.AreEqual(1, sounds.Asked.Count(n => n == "effect\\a"));
            Assert.IsEmpty(r.Report.Problems("effect part paths without an asset").Where(p => p.Contains("no asset path")));
        }

        [Test]
        public void AuthoredRows_ReplaceEveryImportedPartOfTheId_AndTheDivergenceIsListedOnce() // FR-11, D15
        {
            var sounds = new CountingLookup(new FakeSoundCentre());
            var r = Build(Source(
                    "part\t15\t3D\tduration=200",
                    "part\t15\t3D\tduration=300",
                    "wav\t15\teffect\\ef_soulstrike\t0",
                    "str\t16\tbash\t-\t0"),
                sounds, null,
                "15,,0,Procedural,texture/effect/_authored/soul_strike/soul_strike.proc,,,,,,,,,,,Lead,1,");

            EffectPart part = Parts(r, 15).Single();
            Assert.AreEqual(EffectPartKind.Procedural, part.Kind);
            Assert.AreEqual("", part.Wav);
            Assert.AreEqual(DataSource.Lead, Entry(r, 15).Source);
            Assert.AreEqual(DataSource.Imported, Entry(r, 16).Source);
            CollectionAssert.IsEmpty(sounds.Asked);

            string conflict = r.Report.Conflicts.Single();
            StringAssert.StartsWith("effect 15:", conflict);
            StringAssert.Contains("effects/t0.csv:2", conflict);
            StringAssert.Contains("_imported/15/0.part", conflict);
            StringAssert.Contains("effects.txt lines 1, 2, 3", conflict);
            StringAssert.Contains("authored without sound", conflict);
        }

        [Test]
        public void AuthoredSoundRow_ResolvesTheCue_KeepsTheDelay_AndNeedsNoAsset() // FR-4, FR-11
        {
            var centre = new FakeSoundCentre();
            SoundCue cue = NewCue();
            centre.Names["effect\\a"] = cue;
            var r = Build(null, centre, _ => false, "5,,0,Sound,,effect\\a,300,,,,,,,,,Lead,1,");

            EffectPart part = Parts(r, 5).Single();
            Assert.AreEqual(EffectPartKind.Sound, part.Kind);
            Assert.AreEqual("", part.Asset);
            Assert.AreSame(cue, part.Cue);
            Assert.AreEqual(300, part.DelayMs);
            Assert.IsFalse(r.Provenance.PartHasNoAsset(Entry(r, 5).FirstPart));
            CollectionAssert.IsEmpty(r.Report.Problems("effect part paths without an asset"));
        }

        [Test]
        public void AuthoredSoundRow_IsTheOnlySoundOfTheId() // FR-11, D15
        {
            var centre = new FakeSoundCentre();
            SoundCue cue = NewCue();
            centre.Names["effect\\ef_soulstrike"] = cue;
            var sounds = new CountingLookup(centre);
            var r = Build(Source(
                    "part\t15\t3D\tduration=200",
                    "wav\t15\teffect\\ef_imported\t0"),
                sounds, null,
                "15,,0,Procedural,texture/effect/_authored/soul_strike/soul_strike.proc,,,,,,,,,,,Lead,1,",
                "15,,1,Sound,,effect\\ef_soulstrike,,,,,,,,,,Lead,1,");

            EffectPart[] parts = Parts(r, 15);
            CollectionAssert.AreEqual(new[] { EffectPartKind.Procedural, EffectPartKind.Sound }, parts.Select(p => p.Kind).ToArray());
            Assert.AreSame(cue, parts[1].Cue);
            CollectionAssert.AreEqual(new[] { "effect\\ef_soulstrike" }, sounds.Asked);
            CollectionAssert.IsEmpty(r.Report.Problems("effect part paths without an asset"));
            StringAssert.DoesNotContain("authored without sound", r.Report.Conflicts.Single());
        }

        [Test]
        public void AuthoredRowsEqualToTheImportedOnes_AreNotADivergence() // FR-11
        {
            var r = Build(Source("str\t16\tbash\t-\t1"), null, null,
                "16,,0,Str,texture/effect/bash.str,,,,,,,1,,,,Lead,1,");

            CollectionAssert.IsEmpty(r.Report.Conflicts);
        }

        [Test]
        public void ImportedParts_KeepTheLineAndRevision_AndAMissingAssetIsListed() // FR-8, FR-11
        {
            var r = Build(Source("# fonte", "str\t16\tbash\t-\t0"), null, _ => false);

            RoAuthoredAt at = r.Provenance.ForEffect(16).Single();
            Assert.AreEqual("effects.txt:2", at.Where);
            Assert.AreEqual("revision abc123", at.Note);
            Assert.AreEqual(DataSource.Imported, at.Source);
            Assert.IsTrue(r.Provenance.PartHasNoAsset(Entry(r, 16).FirstPart));
            StringAssert.Contains("texture/effect/bash.str", r.Report.Problems("effect part paths without an asset").Single());
        }

        [Test]
        public void WavParameterOfARow_MakesNoSound_AndADifferenceFromTheWavLinesIsListed() // FR-11
        {
            var r = Build(Source(
                "part\t1\t2D\twav=effect/ef_hit2",
                "part\t2\t2D\twav=effect/other",
                "wav\t1\teffect\\ef_hit2\t0",
                "wav\t2\teffect\\ef_hit3\t100"));

            Assert.AreEqual("", Parts(r, 2)[0].Wav);
            Assert.AreEqual("effect 2: wav=effect/other has no wav line", r.Report.Problems("effects.txt import").Single());
        }

        [Test]
        public void HasImported_IsFalseWithoutTheSource() // FR-11, D16
        {
            Assert.IsFalse(Build(null).HasImported);
            Assert.IsTrue(Build(Source()).HasImported);
        }

        // ---- relações (FR-5) ----

        const int Skill = 5, Other = 6;

        static (string, string) Effects(string row) => ("skill-effects", row);
        static (string, string) Global(string row) => ("globals", row);

        static RoSkillDataResult Relations(RoEffectsTxt imported, params (string, string)[] authored) =>
            Relations(imported, null, authored);

        static RoSkillDataResult Relations(RoEffectsTxt imported, RoSkillEffectInfo decoded, params (string, string)[] authored)
        {
            var client = RoSkillClientTables.ForTests();
            Assert.IsTrue(RoSkillTable.TryRead("SKID = { SM_BASH = 5, SM_PROVOKE = 6 }", out var skid, out var reason), reason);
            client.Skid = skid;
            if (decoded != null) client.EffectList = new List<RoSkillEffectInfo> { decoded };
            var csv = RoSkillAuthored.Load(new FolderCsv(authored));
            Assert.IsEmpty(csv.Issues);
            return RoSkillDataBuilder.Build(client, null, null, csv, null, null, imported: imported);
        }

        // As refs de uma skill como "Papel:id", na ordem do asset.
        static string[] Refs(RoSkillDataResult r, int skill = Skill)
        {
            SkillEffectRow row = r.SkillEffectRows.Single(x => x.SkillId == skill);
            return r.SkillEffectRefs.Skip(row.FirstRef).Take(row.RefCount).Select(x => x.Role + ":" + x.EffectId).ToArray();
        }

        static string[] SkillConflicts(RoSkillDataResult r) =>
            r.Report.Conflicts.Where(c => c.StartsWith("skill effects")).ToArray();

        [Test]
        public void Relations_EachSpecificLineGivesItsRole() // FR-5, FR-11, D32
        {
            var r = Relations(Source(
                "hit\t5\t1\t2",
                "struck\t5\tcaster\t3",
                "struck\t5\ttarget\t4",
                "used\t5\tcaster\t7",
                "used\t5\ttarget\t8",
                "ground\t5\tground\t9",
                "ground\t5\tcaster\t10",
                "skill\t5\tsuccessEffectId\t11",
                "hit\t6\t-1\t13",
                "struck\t6\ttarget\t-1"));

            CollectionAssert.AreEqual(
                new[] { "Hit:1", "Hit:2", "Caster:3", "Target:4", "Caster:7", "Success:8", "Ground:9", "Caster:10", "Success:11" }, Refs(r));
            CollectionAssert.AreEqual(new[] { "Hit:13" }, Refs(r, Other));
            SkillEffectRow row = r.SkillEffectRows.First();
            Assert.AreEqual(DataSource.Imported, row.Source);
            Assert.IsTrue(row.ToCheck);
            Assert.AreEqual("effects.txt:1", r.Provenance.ForSkill(Skill)[0].Where);
        }

        [Test]
        public void Relations_SkillLinesFallBackInFileOrder() // FR-11, effects.rs table.skills
        {
            var r = Relations(Source(
                "skill\t5\thitEffectId\t1",
                "skill\t5\tbeginCastEffectId\t2",
                "skill\t5\teffectIdOnCaster\t3",
                "skill\t5\teffectId\t4",
                "skill\t5\tgroundEffectId\t7",
                "skill\t5\teffectId\t8",
                "skill\t5\tbeforeHitEffectId\t9"));

            // beforeHitEffectId é específico: entra antes do fallback; o effectId vai para Target e Success (D34).
            CollectionAssert.AreEqual(
                new[] { "BeforeHit:9", "Hit:1", "Casting:2", "Caster:3", "Target:4", "Success:4", "Ground:7", "Target:8", "Success:8" }, Refs(r));
        }

        [Test]
        public void Relations_SpecificLinesSuppressTheFallbackOfTheirRole() // FR-11
        {
            var r = Relations(Source(
                "used\t5\tcaster\t20",
                "used\t5\ttarget\t21",
                "ground\t5\tground\t22",
                "skill\t5\teffectIdOnCaster\t3",
                "skill\t5\teffectId\t4",
                "skill\t5\tgroundEffectId\t7"));

            CollectionAssert.AreEqual(new[] { "Caster:20", "Success:21", "Ground:22" }, Refs(r));
        }

        [Test]
        public void Relations_AHitLineStopsBeforeHitAndHitFallback_EvenWithNoEffect() // D29
        {
            var r = Relations(Source(
                "hit\t5\t-1\t-1",
                "skill\t5\tbeforeHitEffectId\t15",
                "skill\t5\thitEffectId\t1",
                "skill\t5\tbeginCastEffectId\t16"));

            CollectionAssert.AreEqual(new[] { "Casting:16" }, Refs(r));
        }

        [Test]
        public void Relations_UsedTargetGoesToSuccess_StruckTargetStaysTarget() // FR-5, FR-11, D34
        {
            var r = Relations(Source("used\t5\ttarget\t8", "struck\t6\ttarget\t4"));

            CollectionAssert.AreEqual(new[] { "Success:8" }, Refs(r));
            CollectionAssert.AreEqual(new[] { "Target:4" }, Refs(r, Other));
        }

        [Test]
        public void Relations_EffectIdWithoutStruckUsedOrGround_GoesToTargetAndSuccess() // FR-5, FR-11, D34
        {
            var r = Relations(Source("hit\t5\t0\t-1", "skill\t5\teffectId\t42"));

            CollectionAssert.AreEqual(new[] { "Hit:0", "Target:42", "Success:42" }, Refs(r));
        }

        [Test]
        public void Relations_AnAuthoredRoleStillWinsOverTheEffectIdBySkillAndRole() // FR-11, D15, D28, D34
        {
            var success = Relations(Source("skill\t5\teffectId\t42"), Effects("SM_BASH,Success,,312,Lead,1,"));
            CollectionAssert.AreEqual(new[] { "Success:312", "Target:42" }, Refs(success));
            Assert.AreEqual("skill effects SM_BASH Success: authored [312] (skill-effects/t0.csv:2), imported [42] (effects.txt line 1)",
                success.Report.Conflicts.Single());

            var none = Relations(Source("skill\t5\teffectId\t42"), Effects("SM_BASH,Target,,none,Lead,1,"));
            CollectionAssert.AreEqual(new[] { "Success:42" }, Refs(none));

            var used = Relations(Source("used\t5\ttarget\t8"), Effects("SM_BASH,Success,,none,Lead,1,"));
            CollectionAssert.IsEmpty(Refs(used));
        }

        [TestCase("struck\t5\tcaster\t93", "Caster:93")]
        [TestCase("used\t5\tcaster\t93", "Caster:93")]
        [TestCase("ground\t5\tcaster\t93", "Caster:93")]
        [TestCase("ground\t5\tground\t93", "Ground:93")]
        public void Relations_AnyStruckUsedOrGroundLineStopsEffectId(string line, string expected) // FR-5, FR-11, D30
        {
            var r = Relations(Source(line, "skill\t5\teffectId\t4"));

            CollectionAssert.AreEqual(new[] { expected }, Refs(r));
        }

        [Test]
        public void Relations_Cast12HasNoRef_MinusOneIsListedWhenTheAuraIsNotHidden() // FR-5, FR-11
        {
            RoEffectsTxt source = Source("cast\t5\t12", "cast\t6\t-1", "cast\t5\t54");

            var r = Relations(source);
            CollectionAssert.AreEqual(new[] { "Casting:54" }, Refs(r));
            Assert.IsFalse(r.SkillEffectRows.Any(x => x.SkillId == Other));
            Assert.AreEqual("cast aura SM_PROVOKE: effects.txt line 2 gives none, HideCastAura is clear", r.Report.Conflicts.Single());

            var hidden = Relations(source, ("flags", "SM_PROVOKE,,,1,,,,,,Lead,1,"));
            CollectionAssert.IsEmpty(hidden.Report.Conflicts);
        }

        [Test]
        public void Relations_CasterIsThePerBlowException_AndTheAuthoredRowWinsBySkill() // FR-5, FR-11
        {
            var r = Relations(Source("caster\t5\t-1", "caster\t6\t16"));
            CollectionAssert.AreEqual(new[] { Skill }, r.PerBlow.ExceptSkills);
            CollectionAssert.AreEqual(new[] { -1 }, r.PerBlow.ExceptEffects);
            CollectionAssert.IsEmpty(r.SkillEffectRows);

            var authored = Relations(Source("caster\t5\t-1", "caster\t6\t17"),
                Global("perblow-except,SM_BASH,500,Lead,1,"), Global("perblow-except,SM_PROVOKE,17,Lead,1,"));
            CollectionAssert.AreEqual(new[] { 500, 17 }, authored.PerBlow.ExceptEffects);
            Assert.AreEqual("per-blow SM_BASH: authored 500 (globals/t0.csv:2), imported none (effects.txt line 1)",
                authored.Report.Conflicts.Single());
        }

        [Test]
        public void Relations_UnitFillsGroundUnits_AndTheAuthoredRowWinsByType() // FR-5, FR-11
        {
            var r = Relations(Source("unit\t126\t25", "unit\t127\t26\tonce", "unit\t128\t27", "unit\t129\t-1"),
                Global("unit,126,500,Lead,1,"), Global("unit,128,none,Lead,1,"));

            // PLAN-0014 D38: o `none` autorado fica guardado com o efeito -1 (tipo sem desenho).
            CollectionAssert.AreEqual(new[] { 126, 127, 128 }, r.GroundUnits.Select(u => u.UnitType).ToArray());
            CollectionAssert.AreEqual(new[] { 500, 26, -1 }, r.GroundUnits.Select(u => u.EffectId).ToArray());
            CollectionAssert.AreEqual(new[]
            {
                "ground unit 126: authored 500 (globals/t0.csv:2), imported 25 (effects.txt line 1)",
                "ground unit 128: authored none (globals/t0.csv:3), imported 27 (effects.txt line 3)",
            }, r.Report.Conflicts.ToArray());
            CollectionAssert.Contains(r.Report.Problems("effects.txt import"), "effects.txt line 2: unit 127 once is not supported");
        }

        [Test]
        public void Relations_AnAuthoredRoleReplacesThatRoleOnly_AndTheDivergenceIsListedOnce() // FR-11, D15
        {
            var r = Relations(Source("hit\t5\t1\t-1", "used\t5\ttarget\t4"), Effects("SM_BASH,Hit,,49,Lead,1,"));

            CollectionAssert.AreEqual(new[] { "Hit:49", "Success:4" }, Refs(r));
            Assert.AreEqual(DataSource.Lead, r.SkillEffectRows.Single().Source);
            Assert.AreEqual("skill effects SM_BASH Hit: authored [49] (skill-effects/t0.csv:2), imported [1] (effects.txt line 1)",
                r.Report.Conflicts.Single());
        }

        [Test]
        public void Relations_AnAuthoredRoleEqualToTheImportedOne_IsNoDivergence() // FR-11
        {
            var r = Relations(Source("hit\t5\t1\t2"), Effects("SM_BASH,Hit,,1,Lead,1,"), Effects("SM_BASH,Hit,,2,Lead,1,"));

            CollectionAssert.AreEqual(new[] { "Hit:1", "Hit:2" }, Refs(r));
            CollectionAssert.IsEmpty(r.Report.Conflicts);
        }

        [Test]
        public void Relations_NonePerRoleDropsOnlyThatImportedRole() // D28
        {
            var r = Relations(Source("struck\t5\tcaster\t93", "hit\t5\t0\t94"),
                Effects("SM_BASH,ToTarget,,93,Lead,1,"), Effects("SM_BASH,Caster,,none,Lead,1,"));

            CollectionAssert.AreEqual(new[] { "ToTarget:93", "Hit:0", "Hit:94" }, Refs(r));
            Assert.AreEqual("skill effects SM_BASH Caster: authored none (skill-effects/t0.csv:3), imported [93] (effects.txt line 1)",
                r.Report.Conflicts.Single());
        }

        [Test]
        public void Relations_FirstHitAndInterrupted_ComeOnlyFromAuthoredRows() // FR-5, D44, D45
        {
            // A importação mapeia as duas colunas do hit para Hit; os papéis novos só vêm de linhas autoradas.
            var imported = Relations(Source("hit\t5\t0\t147", "struck\t6\tcaster\t131", "skill\t6\teffectId\t131"));
            Assert.IsFalse(imported.SkillEffectRefs.Any(x => x.Role == SkillEffectRole.FirstHit || x.Role == SkillEffectRole.Interrupted
                                                             || x.Role == SkillEffectRole.Struck), "D50: Struck só de linha autorada");
            CollectionAssert.AreEqual(new[] { "Hit:0", "Hit:147" }, Refs(imported));

            var r = Relations(Source("hit\t5\t0\t147"),
                Effects("SM_BASH,Hit,,none,Lead,1,"), Effects("SM_BASH,FirstHit,,0,Lead,1,"),
                Effects("SM_PROVOKE,Interrupted,,131,Lead,1,"));
            CollectionAssert.AreEqual(new[] { "FirstHit:0" }, Refs(r));
            CollectionAssert.AreEqual(new[] { "Interrupted:131" }, Refs(r, Other));
        }

        [Test]
        public void Relations_SkillNoneDropsEveryImportedRole() // D28
        {
            var r = Relations(Source("hit\t5\t1\t-1", "used\t5\ttarget\t4"), Effects("SM_BASH,none,,,Lead,1,"));

            SkillEffectRow row = r.SkillEffectRows.Single();
            Assert.IsTrue(row.NoEffect);
            Assert.AreEqual(0, row.RefCount);
            Assert.AreEqual(2, SkillConflicts(r).Length);
            StringAssert.Contains("authored none (skill-effects/t0.csv:2)", SkillConflicts(r)[0]);
        }

        [Test]
        public void Relations_TheSameEffectInAnAuthoredAndAnImportedRole_IsListed() // FR-11
        {
            var r = Relations(Source("used\t5\tcaster\t93"), Effects("SM_BASH,ToTarget,,93,Lead,1,"));

            Assert.AreEqual("skill effects SM_BASH: effect 93 plays twice, authored ToTarget and imported Caster (effects.txt line 1)",
                r.Report.Conflicts.Single());
        }

        [Test]
        public void Relations_TheImportedRoleWinsOverTheClientRow_ByRole() // D15
        {
            var decoded = new RoSkillEffectInfo { SkillId = Skill, IdName = "SM_BASH", Target = new[] { "EF_X" }, Ground = new[] { "EF_Y" } };
            var r = Relations(Source("struck\t5\ttarget\t4"), decoded);   // `used … target` é Success (D34)

            CollectionAssert.AreEqual(new[] { "Ground:-1", "Target:4" }, Refs(r));
            Assert.AreEqual("skill effects SM_BASH Target: imported [4] (effects.txt line 1), client [?EF_X]", r.Report.Conflicts.Single());
        }

        [Test]
        public void Relations_UnknownWhenAndUnknownSkillAreListed() // FR-8, FR-11
        {
            var r = Relations(Source("skill\t5\tnoSuchEffectId\t4", "hit\t999\t1\t-1", "caster\t999\t-1"));

            CollectionAssert.IsEmpty(r.SkillEffectRows);
            CollectionAssert.IsEmpty(r.PerBlow.ExceptSkills);
            CollectionAssert.AreEquivalent(new[]
            {
                "effects.txt line 1: skill SM_BASH has unknown when 'noSuchEffectId'",
                "effects.txt skill 999 is not in the catalog",
            }, r.Report.Problems("effects.txt import").ToArray());
        }

        // ---- seção de importação da listagem (FR-8, FR-11) ----

        static string[] ImportProblems(RoSkillDataResult r) => r.Report.Problems("effects.txt import").ToArray();

        [Test]
        public void ImportSection_ShowsThePathAndRevision_AndTheLinesReadAndUsed() // FR-8, FR-11
        {
            var r = Build(Source(
                    "# fonte",
                    "str\t16\tbash\t-\t0",
                    "length\t16\t10",
                    "part\t15\t3D\tduration=200",
                    "part\t17\t3D\tduration=200"),
                null, null,
                "15,,0,Procedural,texture/effect/_authored/soul_strike/soul_strike.proc,,,,,,,,,,,Lead,1,");
            r.Report.ImportSource = "Tools/refs/effects.txt";

            string text = r.Report.ToText();

            StringAssert.Contains("effects.txt import (0)\n  source: Tools/refs/effects.txt, revision abc123\n" +
                "  lines length: read 1, used 1\n  lines part: read 2, used 1\n  lines str: read 1, used 1\n" +
                "  unused line assets (authored id): 1, effects 15\n", text);
        }

        [Test]
        public void ImportSection_WithoutTheSource_SaysAusente() // FR-11, D16
        {
            StringAssert.Contains("effects.txt import (0)\n  source: ausente\n", Build(null).Report.ToText());
        }

        [Test]
        public void ImportSection_CountsRelationLinesThatGaveSomething() // FR-8, FR-11
        {
            var r = Relations(Source("hit\t5\t1\t2", "cast\t5\t12", "struck\t6\ttarget\t4", "caster\t6\t16"));

            string text = r.Report.ToText();

            StringAssert.Contains("lines cast: read 1, used 0\n", text);
            StringAssert.Contains("lines caster: read 1, used 0\n", text);
            StringAssert.Contains("lines hit: read 1, used 1\n", text);
            StringAssert.Contains("lines struck: read 1, used 1\n", text);
        }

        [Test]
        public void ImportSection_ListsUnsupportedTypesParametersAndRepeatedKeys() // FR-8, FR-11
        {
            var r = Build(Source(
                "misc\ta",
                "misc\tb",
                "str\t5\tx%d\tfolder\t0\t1\t3\tonce",
                "str\t6\ty\t-\t0\thold",
                "wav\t5\teffect\\a%d\t0\t2\t4\tlistener",
                "part\t7\t2D\tnotAParameter=1;arc=x",
                "part\t8\t2D\tnotAParameter=2",
                "length\t5\t1",
                "length\t5\t2"));

            CollectionAssert.AreEqual(new[]
            {
                "unsupported line type misc: 2 (first line 1)",
                "unhandled value of parameter arc: 1 lines",
                "unknown parameter notAParameter: 2 lines",
                "effect 5: str draw 1-3, variant 1 used",
                "effect 5: str texture folder 'folder' is not supported",
                "effect 5: str once is not supported",
                "effect 6: str hold is not supported",
                "effect 5: wav draw 2-4, variant 2 used",
                "effect 5: wav listener is not supported",
                "repeated key, linha 9: length 5 repetida, vale a última",
            }, ImportProblems(r));
        }

        [Test]
        public void ImportSection_CountsEntriesAndRefsByOrigin() // FR-8, FR-11
        {
            var decoded = new RoSkillEffectInfo { SkillId = Skill, IdName = "SM_BASH", Ground = new[] { "EF_Y" } };
            var r = Relations(Source("str\t4\ta\t-\t0", "used\t5\ttarget\t4"), decoded);
            var authored = Relations(Source("used\t5\ttarget\t4"), Effects("SM_BASH,Hit,,49,Lead,1,"),
                ("effects", "49,,0,Str,texture/effect/c.str,,,,,,,,,,,Server,1,"));

            StringAssert.Contains("effect entries by origin: Data 0, Imported 1, Lead 0, Server 0, Unknown 0\n", r.Report.ToText());
            StringAssert.Contains("skill effect refs by origin: Data 1, Imported 1, Lead 0, Server 0, Unknown 0\n", r.Report.ToText());
            StringAssert.Contains("effect entries by origin: Data 0, Imported 0, Lead 0, Server 1, Unknown 0\n", authored.Report.ToText());
            StringAssert.Contains("skill effect refs by origin: Data 0, Imported 1, Lead 1, Server 0, Unknown 0\n", authored.Report.ToText());
        }

        [Test]
        public void ImportSection_ChecksTheUnitTypesOfTheSourceAndOfGlobals() // FR-8, FR-11
        {
            Assert.IsTrue(RoHerculesUnitTypes.TryRead(
                "// client view ids for land skills\nenum { UNT_A = 126, UNT_B = 193, UNT_C = 193 };", out var units, out var reason), reason);
            var client = RoSkillClientTables.ForTests();
            var csv = RoSkillAuthored.Load(new FolderCsv(Global("unit,500,none,Lead,1,")));
            var r = RoSkillDataBuilder.Build(client, null, null, csv, null, null,
                imported: Source("unit\t126\t-1", "unit\t193\t-1"), units: units);

            CollectionAssert.AreEqual(new[]
            {
                "unit type 193 collision: UNT_B, UNT_C",
                "unit type 500 has no UNT_ in Hercules",
            }, ImportProblems(r));
            StringAssert.Contains("  unit type 126: UNT_A\n", r.Report.ToText());

            var unchecked_ = RoSkillDataBuilder.Build(client, null, null, csv, null, null);
            CollectionAssert.AreEqual(new[] { "unit types not checked: no Hercules skill.h" }, ImportProblems(unchecked_));
        }

        // ---- famílias (FR-8, FR-10) ----

        static (string, string) Family(string row) => ("families", row);

        static RoSkillDataResult Families(RoEffectsTxt imported, Func<string, bool> registered, params (string, string)[] authored)
        {
            var client = RoSkillClientTables.ForTests();
            Assert.IsTrue(RoSkillTable.TryRead("SKID = { SM_BASH = 5 }", out var skid, out var reason), reason);
            client.Skid = skid;
            var csv = RoSkillAuthored.Load(new FolderCsv(authored));
            Assert.IsEmpty(csv.Issues);
            return RoSkillDataBuilder.Build(client, null, null, csv, null, null, imported: imported, familyExists: registered);
        }

        static string[] FamilyLines(RoSkillDataResult r) => r.Report.Problems("effect families").ToArray();

        [Test]
        public void Families_UsedIdsWithoutEntry_ArePendingRegisteredOrWithoutSource() // FR-8, FR-10
        {
            var r = Families(null, f => f == "burst",
                Effects("SM_BASH,Target,,16,Lead,1,"), Effects("SM_BASH,Hit,,24,Lead,1,"), Effects("SM_BASH,Caster,,500,Lead,1,"),
                Global("lockon,,60,Lead,1,"), Global("unit,126,25,Lead,1,"), Global("perblow,,82,Lead,1,"),
                Family("24-25,projectile,,Lead,1,"), Family("16,burst,,Lead,1,"), Family("82,burst,,Lead,1,"),
                Family("999,burst,,Lead,1,"));

            CollectionAssert.AreEqual(new[]
            {
                "registered without entry, burst (2): 16, 82 (missing effects/procedural-burst.csv row)",
                "pending projectile (2): 24, 25",
                "no source (2): 60, 500",
            }, FamilyLines(r));
            StringAssert.Contains("effect families (3)\n  registered without entry, burst (2): 16, 82", r.Report.ToText());
        }

        [Test]
        public void Families_AnImportedEntryOfAnUnregisteredFamily_IsListedAsInUse() // FR-8, FR-10
        {
            RoEffectsTxt source = Source("str\t15\ta\t-\t0", "str\t16\tb\t-\t0", "str\t17\tc\t-\t0");
            (string, string)[] authored =
            {
                Family("15,arc_per_hit,,Lead,1,"), Family("16-17,burst,,Lead,1,"),
                ("effects", "17,,0,Str,texture/effect/c.str,,,,,,,,,,,Lead,1,"),
            };

            var r = Families(source, f => f == "burst", authored);

            CollectionAssert.AreEqual(new[] { "imported in use, pending arc_per_hit (1): 15" }, FamilyLines(r));
            StringAssert.Contains("effect families (1)\n  imported in use, pending arc_per_hit (1): 15\n", r.Report.ToText());
            CollectionAssert.AreEqual(
                new[] { "imported in use, pending arc_per_hit (1): 15", "imported in use, pending burst (1): 16" },
                FamilyLines(Families(source, null, authored)));
        }

        [Test]
        public void Families_AUsedIdWithOnlySoundParts_IsClassifiedLikeAnIdWithoutEntry() // FR-8, FR-10 (PLAN-0014 4.9)
        {
            // 11, 40 e 41 só têm som (importado); 43 só tem som (autorado); 42 tem desenho e som.
            RoEffectsTxt source = Source(
                "wav\t11\teffect\\ef_endure\t0", "wav\t40\teffect\\a\t0", "wav\t41\teffect\\b\t0",
                "str\t42\tc\t-\t0", "wav\t42\teffect\\c\t0");

            var r = Families(source, f => f == "burst",
                Effects("SM_BASH,Target,,11,Lead,1,"), Effects("SM_BASH,Hit,,40,Lead,1,"), Effects("SM_BASH,Casting,,41,Lead,1,"),
                Effects("SM_BASH,Caster,,42,Lead,1,"), Effects("SM_BASH,Success,,43,Lead,1,"),
                ("effects", "43,,0,Sound,,effect/x.wav,,,,,,,,,,Lead,1,"),
                Family("11,layered_parts,,Lead,1,"), Family("41,burst,,Lead,1,"));

            CollectionAssert.AreEqual(new[]
            {
                "registered without entry, burst (1): 41 (missing effects/procedural-burst.csv row)",
                "pending layered_parts (1): 11",
                "no source (2): 40, 43",
            }, FamilyLines(r));
        }

        [Test]
        public void Families_OverlappingRowsOfDifferentFamilies_TheFirstWinsAndTheOverlapIsListed() // FR-10
        {
            var r = Families(null, null, Effects("SM_BASH,Target,,16,Lead,1,"),
                Family("10-20,burst,,Lead,1,"), Family("16-30,projectile,,Lead,1,"), Family("12,burst,,Lead,1,"));

            CollectionAssert.AreEqual(new[] { "pending burst (1): 16" }, FamilyLines(r));
            Assert.AreEqual("families/t0.csv:3: effect 16-20 is already of family 'burst' (families/t0.csv:2); the first row wins",
                r.Report.Problems("authored rows").Single());
        }

        [Test]
        public void Families_NothingPending_PrintsTheSectionAtZero() // FR-8
        {
            StringAssert.Contains("effect families (0)\n", Families(null, null).Report.ToText());
        }
    }
}
