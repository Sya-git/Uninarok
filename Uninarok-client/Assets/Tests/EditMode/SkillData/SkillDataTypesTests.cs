using NUnit.Framework;
using UnityEngine;

namespace Uninarok.SkillData.Tests
{
    // SPEC-0014 FR-2..FR-7, plan 4.1: the data types and the six asset classes hold what they are given.
    public sealed class SkillDataTypesTests
    {
        [Test]
        public void SkillCatalogAsset_HoldsSkillsJobsAndIdsByJob()
        {
            var asset = ScriptableObject.CreateInstance<SkillCatalogAsset>();
            asset.Skills = new[] { new SkillRecord { Id = 1, IdName = "SM_SWORD", Names = new[] { "Sword", "", "", "" }, HasIcon = true, Flags = SkillFlags.HideName, HideSource = DataSource.Data } };
            asset.Jobs = new[] { new JobRecord { Job = 0, Name = "Novice", Parent = -1, FirstSkill = 0, SkillCount = 1, Covered = true } };
            asset.SkillIdsByJob = new[] { 1 };
            Assert.AreEqual(1, asset.Skills[0].Id);
            Assert.AreEqual(SkillFlags.HideName, asset.Skills[0].Flags);
            Assert.AreEqual(-1, asset.Jobs[0].Parent);
            Assert.AreEqual(1, asset.SkillIdsByJob[0]);
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void SkillMotionAsset_HoldsRowsAndThreeDefaults()
        {
            var asset = ScriptableObject.CreateInstance<SkillMotionAsset>();
            asset.Rows = new[] { new SkillMotionRow { SkillId = 1, Caster = CasterKind.Doram, Motion = new SkillMotion { Cast = SkillAction.Skill, Use = SkillAction.Attack1, SliceCount = 2, Origin = MotionOrigin.Authored } } };
            asset.Defaults = new SkillMotion[3];
            Assert.AreEqual(CasterKind.Doram, asset.Rows[0].Caster);
            Assert.AreEqual(SkillAction.Attack1, asset.Rows[0].Motion.Use);
            Assert.AreEqual(3, asset.Defaults.Length);
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void EffectTableAsset_HoldsEntriesPartsAndNames()
        {
            var asset = ScriptableObject.CreateInstance<EffectTableAsset>();
            asset.Entries = new[] { new EffectEntry { Id = 7, Name = "EF_FIRE", FirstPart = 0, PartCount = 1, Source = DataSource.Data } };
            asset.Parts = new[] { new EffectPart { Kind = EffectPartKind.Sprite, Asset = "a.spr", Wav = "fire.wav", Cue = null, DurationMs = 300, Direction = EffectDirection.TowardTarget } };
            asset.Names = new[] { new EffectNameId { Name = "EF_FIRE", Id = 7 } };
            Assert.AreEqual(7, asset.Entries[0].Id);
            Assert.AreEqual(EffectPartKind.Sprite, asset.Parts[0].Kind);
            Assert.IsNull(asset.Parts[0].Cue);
            Assert.AreEqual("EF_FIRE", asset.Names[0].Name);
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void SkillEffectAsset_HoldsRowsRefsGroundAurasLocksAndPerBlow()
        {
            var asset = ScriptableObject.CreateInstance<SkillEffectAsset>();
            asset.Rows = new[] { new SkillEffectRow { SkillId = 2, FirstRef = 0, RefCount = 1, WaveName = "w.wav", LaunchOnUseSkill = true } };
            asset.Refs = new[] { new SkillEffectRef { Role = SkillEffectRole.Hit, Level = 0, EffectId = 9, Given = "EF_HIT" } };
            asset.GroundUnits = new[] { new GroundUnitEffect { UnitType = 3, EffectId = 11 } };
            asset.CastAuraByElement = new int[10];
            asset.LockOnEffect = 5;
            asset.CellMarkerEffect = 6;
            asset.PerBlow = new PerBlowRule { DefaultEffect = 4, ExceptSkills = new[] { 2 }, ExceptEffects = new[] { -1 }, DamageTypes = new byte[] { 1 } };
            Assert.AreEqual(SkillEffectRole.Hit, asset.Refs[0].Role);
            Assert.AreEqual(3, asset.GroundUnits[0].UnitType);
            Assert.AreEqual(10, asset.CastAuraByElement.Length);
            Assert.AreEqual(5, asset.LockOnEffect);
            Assert.AreEqual(6, asset.CellMarkerEffect);
            Assert.AreEqual(4, asset.PerBlow.DefaultEffect);
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void SkillMessageAsset_HoldsMessages()
        {
            var asset = ScriptableObject.CreateInstance<SkillMessageAsset>();
            asset.Messages = new[] { new SkillMessage { Cause = 1, CauseName = "ITEM", Key = "k", Texts = new[] { "a", "b", "", "" }, Source = DataSource.Lead } };
            Assert.AreEqual(1, asset.Messages[0].Cause);
            Assert.AreEqual(DataSource.Lead, asset.Messages[0].Source);
            Assert.AreEqual("b", asset.Messages[0].Texts[1]);
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void SkillConstantsAsset_HoldsConstants()
        {
            var asset = ScriptableObject.CreateInstance<SkillConstantsAsset>();
            asset.Constants = new[] { new SkillConstant { Key = SkillConstantKey.CastBarWidth, Number = 120f, Colour = new Color32(1, 2, 3, 4), Source = DataSource.Server, ToCheck = true } };
            Assert.AreEqual(SkillConstantKey.CastBarWidth, asset.Constants[0].Key);
            Assert.AreEqual(120f, asset.Constants[0].Number);
            Assert.AreEqual(new Color32(1, 2, 3, 4), asset.Constants[0].Colour);
            Assert.IsTrue(asset.Constants[0].ToCheck);
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void SkillDataKeys_AreSixProjectAssetPathsAndGroup()
        {
            Assert.AreEqual("Assets/Data/Skills/SkillCatalog.asset", SkillDataKeys.Catalog);
            Assert.AreEqual("Assets/Data/Skills/SkillMotions.asset", SkillDataKeys.Motions);
            Assert.AreEqual("Assets/Data/Skills/EffectTable.asset", SkillDataKeys.Effects);
            Assert.AreEqual("Assets/Data/Skills/SkillEffects.asset", SkillDataKeys.SkillEffects);
            Assert.AreEqual("Assets/Data/Skills/SkillMessages.asset", SkillDataKeys.Messages);
            Assert.AreEqual("Assets/Data/Skills/SkillConstants.asset", SkillDataKeys.Constants);
            Assert.AreEqual("skills-data", SkillDataKeys.Group);
        }
    }
}
