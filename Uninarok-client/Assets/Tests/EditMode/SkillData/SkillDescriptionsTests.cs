using NUnit.Framework;
using UnityEngine;

namespace Uninarok.SkillData.Tests
{
    // SPEC-0019 FR-10, plano 4.10: as linhas de descrição e os tempos de conjuração por nível, sobre assets montados à mão.
    public sealed class SkillDescriptionsTests
    {
        const string Pending = "T1.8: SkillDescriptions e SkillDatabase.CastTimesOf";

        static SkillDescriptionAsset Asset() => ScriptableObject.CreateInstance<SkillDescriptionAsset>().With(a =>
        {
            a.SkillIds = new[] { 5, 28, 54 };
            a.FirstLine = new[] { 0, 2, 2 };
            a.LineCount = new[] { 2, 0, 3 };
            a.Lines = new[] { "b1", "b2", "t1", "t2", "t3" };
        });

        [Test, Ignore(Pending)]
        public void LinesOf_Returns_The_Skills_Own_Lines_In_Order()
        {
            var texts = new SkillDescriptions(Asset());

            var bash = texts.LinesOf(5);
            Assert.AreEqual(2, bash.Count);
            Assert.AreEqual("b1", bash.Array[bash.Offset]);
            Assert.AreEqual("b2", bash.Array[bash.Offset + 1]);
            var teleport = texts.LinesOf(54);
            Assert.AreEqual(3, teleport.Count);
            Assert.AreEqual("t3", teleport.Array[teleport.Offset + 2]);
        }

        [Test, Ignore(Pending)]
        public void LinesOf_Without_Data_Is_Empty_For_An_Unknown_Skill_And_For_A_Skill_With_No_Lines()
        {
            var texts = new SkillDescriptions(Asset());

            Assert.AreEqual(0, texts.LinesOf(999).Count);
            Assert.AreEqual(0, texts.LinesOf(28).Count, "só o título no arquivo: nenhuma linha");
        }

        [Test, Ignore(Pending)]
        public void A_Null_Asset_Means_Everything_Is_Empty()
        {
            var texts = new SkillDescriptions(null);

            Assert.AreEqual(0, texts.LinesOf(5).Count);
        }

        static SkillDatabase DbWith(SkillRecord[] skills, SkillCastTime[] casts)
        {
            var catalog = ScriptableObject.CreateInstance<SkillCatalogAsset>();
            catalog.Skills = skills; catalog.Jobs = new JobRecord[0]; catalog.SkillIdsByJob = new int[0]; catalog.CastTimes = casts;
            var motion = ScriptableObject.CreateInstance<SkillMotionAsset>();
            motion.Rows = new SkillMotionRow[0]; motion.Defaults = new SkillMotion[3];
            var effects = ScriptableObject.CreateInstance<EffectTableAsset>();
            effects.Entries = new EffectEntry[0]; effects.Parts = new EffectPart[0]; effects.Names = new EffectNameId[0];
            var skillEffects = ScriptableObject.CreateInstance<SkillEffectAsset>();
            skillEffects.Rows = new SkillEffectRow[0]; skillEffects.Refs = new SkillEffectRef[0]; skillEffects.GroundUnits = new GroundUnitEffect[0];
            skillEffects.CastAuraByElement = new int[10];
            skillEffects.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
            var messages = ScriptableObject.CreateInstance<SkillMessageAsset>();
            messages.Messages = new SkillMessage[0];
            var constants = ScriptableObject.CreateInstance<SkillConstantsAsset>();
            constants.Constants = new SkillConstant[0];
            return SkillDatabase.Create(catalog, motion, effects, skillEffects, messages, constants);
        }

        [Test, Ignore(Pending)]
        public void CastTimesOf_Returns_One_Row_Per_Level_And_Empty_Without_Data()
        {
            var db = DbWith(
                new[]
                {
                    new SkillRecord { Id = 29, IdName = "AL_INCAGI", Names = new string[4], FirstCast = 1, CastCount = 2 },
                    new SkillRecord { Id = 5, IdName = "SM_BASH", Names = new string[4] },
                },
                new[]
                {
                    new SkillCastTime { Fixed = 9 },
                    new SkillCastTime { Fixed = 200, Variable = 800, AfterCast = 1000, Cooldown = 0 },
                    new SkillCastTime { Fixed = 210, Variable = 810, AfterCast = 1000, Cooldown = 5 },
                });

            var casts = db.CastTimesOf(29);
            Assert.AreEqual(2, casts.Count);
            Assert.AreEqual(new SkillCastTime { Fixed = 200, Variable = 800, AfterCast = 1000, Cooldown = 0 }, casts.Array[casts.Offset]);
            Assert.AreEqual(5, casts.Array[casts.Offset + 1].Cooldown);
            Assert.AreEqual(0, db.CastTimesOf(5).Count, "skill sem dado");
            Assert.AreEqual(0, db.CastTimesOf(999).Count, "skill fora do catálogo");
        }

        [Test, Ignore(Pending)]
        public void CastTimesOf_On_An_Old_Asset_Without_The_Array_Is_Empty_And_Does_Not_Throw()
        {
            var db = DbWith(new[] { new SkillRecord { Id = 5, IdName = "SM_BASH", Names = new string[4] } }, null);

            Assert.DoesNotThrow(() => db.CastTimesOf(5));
            Assert.AreEqual(0, db.CastTimesOf(5).Count);
        }
    }

    static class SkillDescriptionsTestExtensions
    {
        public static T With<T>(this T asset, System.Action<T> fill) where T : ScriptableObject
        {
            fill(asset);
            return asset;
        }
    }
}
