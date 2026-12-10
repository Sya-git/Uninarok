using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Effects;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 6 (FR-5, FR-10, FR-11): o <c>effects.txt</c> real da cópia local com os dados commitados (CSVs, índice de
    /// efeitos e assets de linha). A importação roda sem escrever (<see cref="SkillDataReferenceData"/>). As expectativas
    /// vêm da task e do plano; um valor que os dados não têm falha aqui com o valor real, e não é ajustado.
    /// </summary>
    [Category("NeedsRefs")]
    [Category("NeedsData")]
    public class EffectsTxtReferenceTests
    {
        const string SoulStrikeKey = "texture/effect/_authored/soul_strike/soul_strike.proc";
        const string ImportSection = "effects.txt import";

        // Linhas de dados do arquivo local, por tipo (5.930 no total).
        readonly Dictionary<string, int> _linesByType = new Dictionary<string, int>
        {
            { "area", 4 }, { "cast", 901 }, { "caster", 837 }, { "every", 1 }, { "facing", 6 }, { "func", 55 },
            { "ground", 62 }, { "hit", 437 }, { "hitquake", 4 }, { "hitwav", 20 }, { "item", 454 }, { "keep", 5 },
            { "length", 165 }, { "minid", 96 }, { "misc", 9 }, { "part", 175 }, { "point", 4 }, { "ring", 49 },
            { "rsm", 23 }, { "skill", 463 }, { "skillquake", 3 }, { "skillwav", 27 }, { "spr", 68 }, { "status", 203 },
            { "str", 241 }, { "struck", 309 }, { "swing", 5 }, { "trap", 23 }, { "unit", 92 }, { "unitr", 2 },
            { "unitw", 1 }, { "used", 588 }, { "wav", 594 }, { "wdelay", 4 },
        };

        SkillDataReferenceData _ref;
        RoEffectsTxt _source;
        EffectCatalogIndex _index;
        HashSet<string> _indexKeys;
        string _listing;

        SkillDatabase Db => _ref.Db;

        [OneTimeSetUp]
        public void Build()
        {
            string setting = RoImportSettings.instance.EffectsTxtPath;
            string path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", setting));
            if (!File.Exists(path)) Assert.Ignore("a cópia local do effects.txt não existe: " + path);

            _source = RoEffectsTxt.Load(path);
            _ref = SkillDataReferenceData.Create();
            _listing = _ref.Data.Report.ToText();
            _index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(RoEffectOutputPaths.Index(new RoOutputRoots()));
            Assert.IsNotNull(_index, "o índice de efeitos commitado");
            _indexKeys = new HashSet<string>(_index.Keys, StringComparer.Ordinal);
        }

        [OneTimeTearDown]
        public void Release() => _ref?.Dispose();

        // ---- a fonte e a listagem (FR-8, FR-11) ----

        [Test]
        public void Fr11_LineCountsByType_AreTheOnesOfTheFile_AndAreInTheListing()
        {
            Assert.IsTrue(_ref.Data.HasImported, "a importação leu a fonte");
            CollectionAssert.AreEquivalent(_linesByType, _source.LineCounts);
            Assert.AreEqual(5930, _source.LineCounts.Values.Sum());
            foreach (var type in _linesByType)
                StringAssert.Contains("lines " + type.Key + ": read " + type.Value + ", used ", _listing);
        }

        [Test]
        public void Fr11_NoLineTypeAndNoParameter_IsLeftOutOfTheListing()
        {
            var listed = _ref.Data.Report.Problems(ImportSection);
            var read = new HashSet<string> { "str", "part", "ring", "spr", "func", "wav", "length", "hit", "caster", "cast", "struck", "used", "ground", "skill", "unit" };
            // `func` só é lido quando é `quake`, e no arquivo local todos são.
            Assert.AreEqual(_linesByType["func"], _source.Rows.Values.Sum(rows => rows.Count(r => r.Kind == RoEffectRowKind.Quake)));
            foreach (var type in _linesByType.Where(t => !read.Contains(t.Key)))
                Assert.IsTrue(listed.Any(p => p.StartsWith("unsupported line type " + type.Key + ": " + type.Value + " ", StringComparison.Ordinal)),
                    "tipo não suportado fora da listagem: " + type.Key);

            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (RoEffectRow row in _source.Rows.Values.SelectMany(rows => rows))
            {
                foreach (var parameter in row.Parameters)
                    if (!RoEffectRowParser.KnownParameters.Contains(parameter.Key)) names.Add(parameter.Key);
                foreach (string item in RoEffectRowParser.ToData(row, new List<string>(), new List<string>()).Unhandled)
                    names.Add(item.Substring(0, item.IndexOf('=')));
            }
            foreach (string name in names)
                Assert.IsTrue(listed.Any(p => p.StartsWith("unknown parameter " + name + ":", StringComparison.Ordinal) ||
                                              p.StartsWith("unhandled value of parameter " + name + ":", StringComparison.Ordinal)),
                    "parâmetro fora da listagem: " + name);

            foreach (RoEffectsTxtWav wav in _source.Wavs.Values.SelectMany(w => w).Where(w => w.Listener))
                CollectionAssert.Contains(listed, "effect " + wav.EffectId + ": wav listener is not supported");
            foreach (string problem in _source.Problems)
                CollectionAssert.Contains(listed, "malformed line, " + problem);
        }

        // ---- a tabela de efeitos (FR-4, FR-11) ----

        [TestCase(1)]
        [TestCase(25)]
        [TestCase(89)]
        [TestCase(92)]
        [TestCase(93)]
        [TestCase(94)]
        [TestCase(113)]
        public void Fr11_TheEntry_IsImported_AndItsKeysAreInTheIndex(int id)
        {
            Assert.IsFalse(_ref.Authored.Effects.Any(r => r.Effect != null && r.Effect.IsNumber && r.Effect.Number == id),
                "o id " + id + " não tem linha autorada");
            Assert.IsTrue(Db.TryGetEffect(id, out EffectEntry entry), "sem entrada para " + id);
            Assert.AreEqual(DataSource.Imported, entry.Source);

            EffectPart[] drawn = Db.Parts(entry).Where(p => p.Kind != EffectPartKind.Sound).ToArray();
            Assert.IsNotEmpty(drawn, "o id " + id + " não tem parte desenhada");
            foreach (EffectPart part in drawn)
                Assert.IsTrue(_indexKeys.Contains(part.Asset), "chave fora do índice: " + part.Asset);
        }

        // PLAN-0014 D42 (revisão 2026-12-10): o 317 sai da lista acima; é autorado com os anéis 0 e 3 importados e a coluna.
        [Test]
        public void Fr10_WarpPortal317_IsAuthored_WithTheImportedRings0And3AndTheColumn()
        {
            Assert.IsTrue(Db.TryGetEffect(317, out EffectEntry entry));
            Assert.AreEqual(DataSource.Lead, entry.Source);
            EffectPart[] parts = Db.Parts(entry).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "texture/effect/_imported/317/0.ring", "texture/effect/_imported/317/3.ring",
                "texture/effect/_authored/warp_portal/column.cylinder",
            }, parts.Select(p => p.Asset).ToArray());
            CollectionAssert.AreEqual(new[] { "effect/ef_readyportal.wav", "effect/ef_portal.wav", "" }, parts.Select(p => p.Wav).ToArray());
            Assert.AreEqual(300, parts[2].DelayMs, "a coluna cerca de 300 ms depois dos anéis");
            foreach (EffectPart part in parts) Assert.IsTrue(_indexKeys.Contains(part.Asset), "chave fora do índice: " + part.Asset);
        }

        [Test]
        public void Fr11_MeteorStorm_HasTheCameraShake()
        {
            Assert.IsTrue(Db.TryGetEffect(92, out EffectEntry entry));
            Assert.AreEqual(1, Db.Parts(entry).Count(p => p.Kind == EffectPartKind.Shake));
        }

        [Test]
        public void Fr11_SoulStrike15_IsOnlyTheAuthoredProcedural_WithItsSound()
        {
            Assert.IsTrue(Db.TryGetEffect(15, out EffectEntry entry));
            Assert.AreNotEqual(DataSource.Imported, entry.Source);
            EffectPart[] parts = Db.Parts(entry).ToArray();
            Assert.AreEqual(1, parts.Length, "uma só parte");
            Assert.AreEqual(EffectPartKind.Procedural, parts[0].Kind);
            Assert.AreEqual(SoulStrikeKey, parts[0].Asset);
            Assert.IsTrue(SoundKey.Comparer.Equals("effect/ef_soulstrike", parts[0].Wav), "wav: " + parts[0].Wav);
            Assert.IsNotNull(parts[0].Cue, "o cue de ef_soulstrike");
            Assert.IsTrue(_indexKeys.Contains(SoulStrikeKey) || File.Exists("Assets/Data/Effects/Authored/" + SoulStrikeKey + ".asset"),
                "o asset do procedural");

            Assert.AreEqual(1, _ref.Data.Report.Conflicts.Count(c => c.StartsWith("effect 15:", StringComparison.Ordinal)),
                "a divergência do 15, uma vez");
        }

        [Test]
        public void Fr11_SoulStrike15_TheLineAssetsAreStillGenerated()
        {
            string[] keys = _source.Rows[15].Select(RoEffectRowParser.KeyFor).ToArray();
            Assert.AreEqual(2, keys.Length, "as duas linhas part do 15");
            foreach (string key in keys)
            {
                StringAssert.StartsWith("texture/effect/_imported/15/", key);
                Assert.IsTrue(_indexKeys.Contains(key), "chave fora do índice: " + key);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<EffectAsset>(RoEffectOutputPaths.Asset(new RoOutputRoots(), RoPath.Parse(key))),
                    "asset ausente: " + key);
            }
        }

        // ---- as relações (FR-5, FR-10) ----

        SkillEffectRef[] Refs(string skill)
        {
            Assert.AreEqual(SkillEffectAnswer.Found, Db.GetSkillEffects(_ref.SkillId(skill), out SkillEffectRow row), skill);
            return Db.Refs(row).ToArray();
        }

        static SkillEffectRole[] RolesOf(SkillEffectRef[] refs, int effect) =>
            refs.Where(r => r.EffectId == effect).Select(r => r.Role).ToArray();

        static string Show(SkillEffectRef[] refs) => string.Join(", ", refs.Select(r => r.Role + " " + r.EffectId));

        [TestCase("MG_SOULSTRIKE", 15)]
        [TestCase("MG_FIREBALL", 24)]
        [TestCase("MG_FROSTDIVER", 27)]
        public void Fr10_TheTravellingEffect_IsOnlyInToTarget(string skill, int effect)
        {
            SkillEffectRef[] refs = Refs(skill);
            CollectionAssert.AreEqual(new[] { SkillEffectRole.ToTarget }, RolesOf(refs, effect), Show(refs));
            Assert.IsFalse(refs.Any(r => r.Role == SkillEffectRole.Caster), "sem Caster: " + Show(refs));
            Assert.IsFalse(refs.Any(r => r.Role == SkillEffectRole.BeforeHit), "sem BeforeHit: " + Show(refs));
        }

        [TestCase("MG_COLDBOLT", 26)]
        [TestCase("MG_FIREBOLT", 31)]
        public void Fr10_TheBolt_IsOnlyInTarget(string skill, int effect)
        {
            SkillEffectRef[] refs = Refs(skill);
            CollectionAssert.AreEqual(new[] { SkillEffectRole.Target }, RolesOf(refs, effect), Show(refs));
            Assert.IsFalse(refs.Any(r => r.Role == SkillEffectRole.BeforeHit), "sem BeforeHit: " + Show(refs));
        }

        [Test]
        public void Fr10_NapalmBeat_HasNoBeforeHit()
        {
            SkillEffectRef[] refs = Refs("MG_NAPALMBEAT");
            Assert.IsFalse(refs.Any(r => r.Role == SkillEffectRole.BeforeHit), "sem BeforeHit: " + Show(refs));
        }

        [Test]
        public void Fr5_Jupitel_93OnlyInToTarget_94OnlyInHit()
        {
            SkillEffectRef[] refs = Refs("WZ_JUPITEL");
            CollectionAssert.AreEqual(new[] { SkillEffectRole.ToTarget }, RolesOf(refs, 93), Show(refs));
            CollectionAssert.AreEqual(new[] { SkillEffectRole.Hit }, RolesOf(refs, 94), Show(refs));
        }
    }
}
