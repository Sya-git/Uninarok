using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.SkillData.Tests
{
    // SPEC-0014 FR-2..FR-7, plan 4.2: the facade over hand-built assets.
    public sealed class SkillDatabaseTests
    {

        static SkillRecord Skill(int id, string idName, string en = "", string pt = "", string es = "", string ko = "") =>
            new SkillRecord { Id = id, IdName = idName, Names = new[] { en, pt, es, ko } };

        static SkillMotion Motion(SkillAction use, MotionOrigin origin = MotionOrigin.Authored) => new SkillMotion { Use = use, Origin = origin };

        // Builds a database from small hand-made assets; the asset instances are left to the editor to collect.
        static SkillDatabase Build(
            SkillCatalogAsset catalog = null, SkillMotionAsset motion = null, EffectTableAsset effects = null,
            SkillEffectAsset skillEffects = null, SkillMessageAsset messages = null, SkillConstantsAsset constants = null)
        {
            catalog = catalog ? catalog : Make<SkillCatalogAsset>(c => { c.Skills = new SkillRecord[0]; c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; });
            motion = motion ? motion : Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; });
            effects = effects ? effects : Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; });
            skillEffects = skillEffects ? skillEffects : Make<SkillEffectAsset>(s =>
            {
                s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
            });
            messages = messages ? messages : Make<SkillMessageAsset>(g => g.Messages = new SkillMessage[0]);
            constants = constants ? constants : Make<SkillConstantsAsset>(k => k.Constants = new SkillConstant[0]);
            return SkillDatabase.Create(catalog, motion, effects, skillEffects, messages, constants);
        }

        static T Make<T>(System.Action<T> fill) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill(a);
            return a;
        }

        static SkillDatabase WithSkills(params SkillRecord[] skills) =>
            Build(catalog: Make<SkillCatalogAsset>(c => { c.Skills = skills; c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; }));

        // SPEC-0014 FR-2 (R3): HealAmount liga só nas skills marcadas nos dados; mudar a linha muda a consulta, sem mudar código.

        static bool HasHealAmount(SkillDatabase db, int id) =>
            db.TryGetSkill(id, out SkillRecord skill) && (skill.Flags & SkillFlags.HealAmount) != 0;

        [Test]
        public void Fr2_HealAmount_OnHeal_OffIncreaseAgiAndBash_AndFollowsTheDataRow()
        {
            const int bash = 5, heal = 28, increaseAgi = 29;
            var db = WithSkills(
                new SkillRecord { Id = bash, IdName = "SM_BASH", Names = new string[4] },
                new SkillRecord { Id = heal, IdName = "AL_HEAL", Names = new string[4], Flags = SkillFlags.HealAmount },
                new SkillRecord { Id = increaseAgi, IdName = "AL_INCAGI", Names = new string[4] });
            Assert.IsTrue(HasHealAmount(db, heal), "Heal tem HealAmount");
            Assert.IsFalse(HasHealAmount(db, increaseAgi), "Increase AGI não tem");
            Assert.IsFalse(HasHealAmount(db, bash), "Bash não tem");

            // a mesma consulta, outra linha de dados: a resposta muda, o código não
            var edited = WithSkills(
                new SkillRecord { Id = bash, IdName = "SM_BASH", Names = new string[4] },
                new SkillRecord { Id = heal, IdName = "AL_HEAL", Names = new string[4] },
                new SkillRecord { Id = increaseAgi, IdName = "AL_INCAGI", Names = new string[4], Flags = SkillFlags.HealAmount });
            Assert.IsFalse(HasHealAmount(edited, heal));
            Assert.IsTrue(HasHealAmount(edited, increaseAgi));
        }

        [Test]
        public void Fr2_SkillFlags_ExistingValuesUnchanged_HealAmountIs64()
        {
            Assert.AreEqual(1, (int)SkillFlags.HideName);
            Assert.AreEqual(2, (int)SkillFlags.HideCastBar);
            Assert.AreEqual(4, (int)SkillFlags.HideCastAura);
            Assert.AreEqual(8, (int)SkillFlags.Guild);
            Assert.AreEqual(16, (int)SkillFlags.FreeCastNormal);
            Assert.AreEqual(32, (int)SkillFlags.FreeCastReduced);
            Assert.AreEqual(64, (int)SkillFlags.HealAmount);
        }

        // 1. Name fallback: preferred, EnUs, PtBr, EsEs, Ko, IdName.

        [Test]
        public void DisplayName_PreferredLanguageWins()
        {
            var db = WithSkills(Skill(1, "SM_X", "en", "pt", "es", "ko"));
            Assert.AreEqual("es", db.DisplayName(1, SkillLanguage.EsEs));
        }

        [Test]
        public void DisplayName_PreferredEmpty_FallsBackToEnUs()
        {
            var db = WithSkills(Skill(1, "SM_X", "en", "pt", "", "ko"));
            Assert.AreEqual("en", db.DisplayName(1, SkillLanguage.EsEs));
        }

        [Test]
        public void DisplayName_EnUsEmpty_FallsBackToPtBr()
        {
            var db = WithSkills(Skill(1, "SM_X", "", "pt", "es", "ko"));
            Assert.AreEqual("pt", db.DisplayName(1));
        }

        [Test]
        public void DisplayName_EnUsAndPtBrEmpty_FallsBackToEsEs()
        {
            var db = WithSkills(Skill(1, "SM_X", "", "", "es", "ko"));
            Assert.AreEqual("es", db.DisplayName(1));
        }

        [Test]
        public void DisplayName_OnlyKo_FallsBackToKo()
        {
            var db = WithSkills(Skill(1, "SM_X", "", "", "", "ko"));
            Assert.AreEqual("ko", db.DisplayName(1));
        }

        [Test]
        public void DisplayName_PreferredKoEmpty_FallsBackToEnUs()
        {
            var db = WithSkills(Skill(1, "SM_X", "en", "pt", "es", ""));
            Assert.AreEqual("en", db.DisplayName(1, SkillLanguage.Ko));
        }

        [Test]
        public void DisplayName_AllEmpty_FallsBackToIdName()
        {
            var db = WithSkills(Skill(1, "SM_X"));
            Assert.AreEqual("SM_X", db.DisplayName(1));
        }

        [Test]
        public void TryGetSkill_FindsByIdAndMissesUnknown()
        {
            var db = WithSkills(Skill(1, "A"), Skill(5, "B"), Skill(9, "C"));
            Assert.IsTrue(db.TryGetSkill(5, out var skill));
            Assert.AreEqual("B", skill.IdName);
            Assert.IsFalse(db.TryGetSkill(6, out _));
        }

        // 2. Motion: own row, else the caster default.

        [Test]
        public void Motion_OwnRow_ReturnedPerCaster()
        {
            var db = Build(motion: Make<SkillMotionAsset>(m =>
            {
                m.Rows = new[]
                {
                    new SkillMotionRow { SkillId = 7, Caster = CasterKind.Player, Motion = Motion(SkillAction.Attack1) },
                    new SkillMotionRow { SkillId = 7, Caster = CasterKind.Doram, Motion = Motion(SkillAction.Attack2) },
                };
                m.Defaults = new[] { Motion(SkillAction.Skill, MotionOrigin.Default), Motion(SkillAction.Skill, MotionOrigin.Default), Motion(SkillAction.Skill, MotionOrigin.Default) };
            }));
            Assert.AreEqual(SkillAction.Attack1, db.Motion(7, CasterKind.Player).Use);
            Assert.AreEqual(SkillAction.Attack2, db.Motion(7, CasterKind.Doram).Use);
        }

        [Test]
        public void Motion_NoRow_ReturnsTheCasterKindDefault()
        {
            var db = Build(motion: Make<SkillMotionAsset>(m =>
            {
                m.Rows = new[] { new SkillMotionRow { SkillId = 7, Caster = CasterKind.Player, Motion = Motion(SkillAction.Attack1) } };
                m.Defaults = new[] { Motion(SkillAction.Skill, MotionOrigin.Default), Motion(SkillAction.Attack, MotionOrigin.Default), Motion(SkillAction.Standby, MotionOrigin.Default) };
            }));
            Assert.AreEqual(SkillAction.Skill, db.Motion(99, CasterKind.Player).Use);
            Assert.AreEqual(SkillAction.Attack, db.Motion(99, CasterKind.Doram).Use);
            Assert.AreEqual(SkillAction.Standby, db.Motion(99, CasterKind.Monster).Use);
            Assert.AreEqual(MotionOrigin.Default, db.Motion(99, CasterKind.Monster).Origin);
            // A skill with a row for one caster only still falls back for the other casters.
            Assert.AreEqual(SkillAction.Attack, db.Motion(7, CasterKind.Doram).Use);
        }

        // 3. GetSkillEffects and Refs.

        static SkillDatabase WithEffectRows() => Build(skillEffects: Make<SkillEffectAsset>(s =>
        {
            s.Rows = new[]
            {
                new SkillEffectRow { SkillId = 10, FirstRef = 0, RefCount = 2 },
                new SkillEffectRow { SkillId = 20, NoEffect = true },
                new SkillEffectRow { SkillId = 30, FirstRef = 2, RefCount = 1 },
            };
            s.Refs = new[]
            {
                new SkillEffectRef { Role = SkillEffectRole.Caster, EffectId = 100 },
                new SkillEffectRef { Role = SkillEffectRole.Hit, Level = 2, EffectId = 101 },
                new SkillEffectRef { Role = SkillEffectRole.Ground, EffectId = 102 },
            };
            s.GroundUnits = new[] { new GroundUnitEffect { UnitType = 0x81, EffectId = 55 } };
            s.CastAuraByElement = new[] { 0, 11, 12, 13, 14, 15, 16, 17, 18, 19 };
            s.LockOnEffect = 77;
            s.CellMarkerEffect = 88;
            s.PerBlow = new PerBlowRule { DefaultEffect = 5, ExceptSkills = new[] { 3 }, ExceptEffects = new[] { -1 }, DamageTypes = new byte[] { 8 } };
        }));

        [Test]
        public void GetSkillEffects_RowWithRefs_IsFoundAndRefsAreTheRowsOwnInOrder()
        {
            var db = WithEffectRows();
            Assert.AreEqual(SkillEffectAnswer.Found, db.GetSkillEffects(10, out var row));
            Assert.AreEqual(10, row.SkillId);
            var refs = db.Refs(row);
            Assert.AreEqual(2, refs.Count);
            Assert.AreEqual(100, refs.Array[refs.Offset].EffectId);
            Assert.AreEqual(101, refs.Array[refs.Offset + 1].EffectId);
            Assert.AreEqual(SkillEffectAnswer.Found, db.GetSkillEffects(30, out var row30));
            var refs30 = db.Refs(row30);
            Assert.AreEqual(1, refs30.Count);
            Assert.AreEqual(102, refs30.Array[refs30.Offset].EffectId);
        }

        [Test]
        public void GetSkillEffects_NoEffectRow_IsNoEffect()
        {
            var db = WithEffectRows();
            Assert.AreEqual(SkillEffectAnswer.NoEffect, db.GetSkillEffects(20, out var row));
            Assert.IsTrue(row.NoEffect);
        }

        [Test]
        public void GetSkillEffects_NoRow_IsMissing()
        {
            var db = WithEffectRows();
            Assert.AreEqual(SkillEffectAnswer.Missing, db.GetSkillEffects(999, out _));
        }

        // 4. Effects by id and by name; Parts.

        static SkillDatabase WithEffectTable() => Build(effects: Make<EffectTableAsset>(e =>
        {
            e.Entries = new[]
            {
                new EffectEntry { Id = 1, Name = "EF_A", FirstPart = 0, PartCount = 2 },
                new EffectEntry { Id = 4, Name = "EF_B", FirstPart = 2, PartCount = 1 },
            };
            e.Parts = new[]
            {
                new EffectPart { Kind = EffectPartKind.Str, Asset = "a1" },
                new EffectPart { Kind = EffectPartKind.Sprite, Asset = "a2" },
                new EffectPart { Kind = EffectPartKind.Quad, Asset = "b1" },
            };
            e.Names = new[] { new EffectNameId { Name = "EF_A", Id = 1 }, new EffectNameId { Name = "EF_B", Id = 4 } };
        }));

        [Test]
        public void TryGetEffect_ById_FindsAndMisses()
        {
            var db = WithEffectTable();
            Assert.IsTrue(db.TryGetEffect(4, out var entry));
            Assert.AreEqual("EF_B", entry.Name);
            Assert.IsFalse(db.TryGetEffect(2, out _));
        }

        [Test]
        public void TryGetEffect_ByName_FindsAndMisses()
        {
            var db = WithEffectTable();
            Assert.IsTrue(db.TryGetEffect("EF_A", out var entry));
            Assert.AreEqual(1, entry.Id);
            Assert.IsFalse(db.TryGetEffect("EF_NOPE", out _));
        }

        [Test]
        public void Parts_AreTheEntrysOwnInStorageOrder()
        {
            var db = WithEffectTable();
            db.TryGetEffect(1, out var a);
            var partsA = db.Parts(a);
            Assert.AreEqual(2, partsA.Count);
            Assert.AreEqual("a1", partsA.Array[partsA.Offset].Asset);
            Assert.AreEqual("a2", partsA.Array[partsA.Offset + 1].Asset);
            db.TryGetEffect(4, out var b);
            var partsB = db.Parts(b);
            Assert.AreEqual(1, partsB.Count);
            Assert.AreEqual("b1", partsB.Array[partsB.Offset].Asset);
        }

        // 5. Refusal text.

        static SkillDatabase WithMessages() => Build(messages: Make<SkillMessageAsset>(g => g.Messages = new[]
        {
            new SkillMessage { Cause = 1, CauseName = "SKILLFAIL", Texts = new[] { "en one", "pt one", "es one", "ko one" } },
            new SkillMessage { Cause = 4, CauseName = "MONEY", Texts = new[] { "en four", "", "", "" } },
        }));

        [Test]
        public void TryGetRefusal_ByCause_FindsAndMisses()
        {
            var db = WithMessages();
            Assert.IsTrue(db.TryGetRefusal(4, out var message));
            Assert.AreEqual("MONEY", message.CauseName);
            Assert.IsFalse(db.TryGetRefusal(2, out _));
        }

        [Test]
        public void Text_ReturnsThePreferredLanguage()
        {
            var db = WithMessages();
            db.TryGetRefusal(1, out var message);
            Assert.AreEqual("pt one", db.Text(message, SkillLanguage.PtBr));
            Assert.AreEqual("en one", db.Text(message));
        }

        [Test]
        public void Text_PreferredEmpty_FallsBackToEnUs()
        {
            var db = WithMessages();
            db.TryGetRefusal(4, out var message);
            Assert.AreEqual("en four", db.Text(message, SkillLanguage.Ko));
        }

        // 6. Constants keep their value and source.

        [Test]
        public void Constant_ReturnsTheStoredValueAndSource()
        {
            var db = Build(constants: Make<SkillConstantsAsset>(k => k.Constants = new[]
            {
                new SkillConstant { Key = SkillConstantKey.BeforeHitLeadMs, Number = 200, Source = DataSource.Lead },
                new SkillConstant { Key = SkillConstantKey.UseHoldMinMs, Number = 0, Source = DataSource.Unknown },
            }));
            var lead = db.Constant(SkillConstantKey.BeforeHitLeadMs);
            Assert.AreEqual(200f, lead.Number);
            Assert.AreEqual(DataSource.Lead, lead.Source);
            Assert.AreEqual(DataSource.Unknown, db.Constant(SkillConstantKey.UseHoldMinMs).Source);
        }

        // 7. Jobs: SkillsOf is the job's own list only.

        [Test]
        public void SkillsOf_ReturnsOnlyTheJobsOwnList_NotTheParents()
        {
            var db = Build(catalog: Make<SkillCatalogAsset>(c =>
            {
                c.Skills = new SkillRecord[0];
                c.SkillIdsByJob = new[] { 1, 2, 3, 10, 11 };
                c.Jobs = new[]
                {
                    new JobRecord { Job = 0, Name = "Novice", Parent = -1, FirstSkill = 0, SkillCount = 3 },
                    new JobRecord { Job = 1, Name = "Swordman", Parent = 0, FirstSkill = 3, SkillCount = 2 },
                };
            }));
            Assert.IsTrue(db.TryGetJob(1, out var child));
            Assert.AreEqual("Swordman", child.Name);
            var own = db.SkillsOf(child);
            Assert.AreEqual(2, own.Count);
            Assert.AreEqual(10, own.Array[own.Offset]);
            Assert.AreEqual(11, own.Array[own.Offset + 1]);
            Assert.IsTrue(db.TryGetJob(0, out var parent));
            Assert.AreEqual(3, db.SkillsOf(parent).Count);
            Assert.IsFalse(db.TryGetJob(5, out _));
        }

        // 8. Ground unit effect, cast aura, lock-on, cell marker, per-blow.

        [Test]
        public void GroundUnitEffect_IsMinusOneWhenNone_AndTheEffectWhenPresent()
        {
            var db = WithEffectRows();
            Assert.AreEqual(55, db.GroundUnitEffect(0x81));
            Assert.AreEqual(-1, db.GroundUnitEffect(0x82));
        }

        // SPEC-0014 FR-5, plan 4.9 (D38): an entry with effect -1 is a type without drawing; GroundUnitEffect stays -1.
        [Test]
        public void GroundUnitHidden_IsTrueOnlyForATypeStoredWithoutEffect()
        {
            var db = Build(skillEffects: Make<SkillEffectAsset>(s =>
            {
                s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0];
                s.GroundUnits = new[]
                {
                    new GroundUnitEffect { UnitType = 0x81, EffectId = 55 },
                    new GroundUnitEffect { UnitType = 0x86, EffectId = -1 },
                };
            }));
            Assert.IsTrue(db.GroundUnitHidden(0x86));
            Assert.AreEqual(-1, db.GroundUnitEffect(0x86));
            Assert.IsFalse(db.GroundUnitHidden(0x81));
            Assert.IsFalse(db.GroundUnitHidden(0x82), "a type without a row is not hidden");
        }

        [Test]
        public void SimpleReads_CastAuraLockOnCellMarkerPerBlow()
        {
            var db = WithEffectRows();
            Assert.AreEqual(13, db.CastAura(3));
            Assert.AreEqual(77, db.LockOnEffect);
            Assert.AreEqual(88, db.CellMarkerEffect);
            Assert.AreEqual(5, db.PerBlow.DefaultEffect);
            Assert.AreEqual(new[] { 3 }, db.PerBlow.ExceptSkills);
        }

        // ---- SPEC-0019 (FR-1, FR-6, FR-9): pré-requisitos, SP e slots do catálogo (plano 4.1) ----

        const string Pending = "T1.2: PrerequisitesOf, SpCost e SlotsOf (SkillDatabase)";

        static SkillDatabase WithNewFields() => Build(catalog: Make<SkillCatalogAsset>(c =>
        {
            c.Skills = new[]
            {
                new SkillRecord { Id = 10, IdName = "A", Names = new string[4], FirstNeed = 1, NeedCount = 2, FirstSp = 1, SpCount = 3 },
                new SkillRecord { Id = 20, IdName = "B", Names = new string[4] },
                new SkillRecord { Id = 30, IdName = "C", Names = new string[4], FirstNeed = 0, NeedCount = 1 },
            };
            c.Prerequisites = new[]
            {
                new SkillPrerequisite { SkillId = 30, Level = 9 },
                new SkillPrerequisite { SkillId = 20, Level = 1 },
                new SkillPrerequisite { SkillId = 30, Level = 5 },
            };
            c.SpAmounts = new[] { 99, 10, 20, 30 };
            c.SkillIdsByJob = new[] { 1, 2, 3, 10, 20 };
            c.SkillSlotsByJob = new[] { 0, 7, 14, 3, -1 };
            c.Jobs = new[]
            {
                new JobRecord { Job = 0, Name = "Novice", Parent = -1, FirstSkill = 0, SkillCount = 3 },
                new JobRecord { Job = 1, Name = "Swordman", Parent = 0, FirstSkill = 3, SkillCount = 2 },
            };
        }));

        [Test, Ignore(Pending)]
        public void PrerequisitesOf_ReturnsTheRecordsOwnPairsInOrder_AndEmptyWithoutData()
        {
            var db = WithNewFields();

            var needs = db.PrerequisitesOf(10);
            Assert.AreEqual(2, needs.Count);
            Assert.AreEqual(20, needs.Array[needs.Offset].SkillId);
            Assert.AreEqual(1, needs.Array[needs.Offset].Level);
            Assert.AreEqual(5, needs.Array[needs.Offset + 1].Level);
            Assert.AreEqual(0, db.PrerequisitesOf(20).Count, "NeedCount 0");
            Assert.AreEqual(0, db.PrerequisitesOf(999).Count, "id desconhecido");
        }

        [Test, Ignore(Pending)]
        public void SpCost_IsTheLevelsValue_AndMinusOneOutsideOneToSpCountOrWithoutData()
        {
            var db = WithNewFields();

            Assert.AreEqual(10, db.SpCost(10, 1));
            Assert.AreEqual(30, db.SpCost(10, 3));
            Assert.AreEqual(-1, db.SpCost(10, 0), "abaixo do limite");
            Assert.AreEqual(-1, db.SpCost(10, 4), "acima do limite");
            Assert.AreEqual(-1, db.SpCost(20, 1), "SpCount 0");
            Assert.AreEqual(-1, db.SpCost(999, 1), "id desconhecido");
        }

        [Test, Ignore(Pending)]
        public void SlotsOf_IsParallelToSkillsOf_AndMinusOneMeansNoSlot()
        {
            var db = WithNewFields();

            Assert.IsTrue(db.TryGetJob(0, out var novice));
            CollectionAssert.AreEqual(new[] { 0, 7, 14 }, db.SlotsOf(novice).ToArray());
            Assert.IsTrue(db.TryGetJob(1, out var swordman));
            Assert.AreEqual(db.SkillsOf(swordman).Count, db.SlotsOf(swordman).Count);
            CollectionAssert.AreEqual(new[] { 3, -1 }, db.SlotsOf(swordman).ToArray());
        }

        [Test, Ignore(Pending)]
        public void OldAsset_WithoutTheNewArrays_AnswersEmptyAndNeverThrows()
        {
            // O catalogo antigo nao tem os arrays novos (nulos); SkillSlotsByJob de outro tamanho conta como todo -1.
            var old = Build(catalog: Make<SkillCatalogAsset>(c =>
            {
                c.Skills = new[] { new SkillRecord { Id = 10, IdName = "A", Names = new string[4], NeedCount = 2, SpCount = 3 } };
                c.SkillIdsByJob = new[] { 10, 20 };
                c.Jobs = new[] { new JobRecord { Job = 1, Name = "Swordman", Parent = -1, FirstSkill = 0, SkillCount = 2 } };
            }));
            var wrongSize = Build(catalog: Make<SkillCatalogAsset>(c =>
            {
                c.Skills = new SkillRecord[0];
                c.SkillIdsByJob = new[] { 10, 20 };
                c.SkillSlotsByJob = new[] { 4 };
                c.Jobs = new[] { new JobRecord { Job = 1, Name = "Swordman", Parent = -1, FirstSkill = 0, SkillCount = 2 } };
            }));

            Assert.DoesNotThrow(() => old.PrerequisitesOf(10));
            Assert.AreEqual(0, old.PrerequisitesOf(10).Count);
            Assert.AreEqual(-1, old.SpCost(10, 1));
            Assert.IsTrue(old.TryGetJob(1, out var job));
            CollectionAssert.AreEqual(new[] { -1, -1 }, old.SlotsOf(job).ToArray());
            Assert.IsTrue(wrongSize.TryGetJob(1, out var other));
            CollectionAssert.AreEqual(new[] { -1, -1 }, wrongSize.SlotsOf(other).ToArray());
        }
    }
}
