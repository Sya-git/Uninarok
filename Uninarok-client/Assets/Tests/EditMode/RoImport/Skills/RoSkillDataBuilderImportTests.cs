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
    /// <summary>SPEC-0014 FR-4 e FR-11 (PLAN-0014 4.5, 4.8): as regras de importação do builder sobre um effects.txt sintético.</summary>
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
    }
}
