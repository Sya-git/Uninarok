using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>FR-2 / FR-9: skill_db.conf read over a synthetic fragment (the real file is not read by tests).</summary>
    public class RoSkillDbTests
    {
        const string Fragment = @"
/* header comment
   Guild: true
   Id: 999 */
skill_db: (
// line comment Id: 998
{
	Id: 1
	Name: ""SM_BASH""
	Description: ""Bash""
	MaxLevel: 10
}, {
	Id: 2
	Name: ""GD_APPROVAL""
	SkillInfo: {
		Guild: true
	}
	Script: <"" Guild: true
		FreeCastNormal: true
	"">
}, {
	Id: 3
	Name: ""FREE_NORMAL""
	SkillInfo: {
		FreeCastNormal: true
	}
}, {
	Id: 4
	Name: ""FREE_REDUCED""
	SkillInfo: {
		FreeCastReduced: true
		GuildOnly: true
	}
	Script: <"" FreeCastReduced: true "">
}, {
	Id: 5
	Name: ""PLAIN_SCRIPT""
	Script: <""
		Guild: true
	"">
}
)
";

        static RoSkillDb Read(string text)
        {
            Assert.IsTrue(RoSkillDb.TryRead(text, out var db, out var reason), reason);
            return db;
        }

        static RoServerSkill Skill(RoSkillDb db, int id) => db.Skills.Single(s => s.Id == id);

        [Test]
        public void Reads_Ids_And_Names_Ignoring_Comments()
        {
            var db = Read(Fragment);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, db.Skills.Select(s => s.Id).ToArray());
            Assert.AreEqual("SM_BASH", Skill(db, 1).Name);
            Assert.AreEqual("GD_APPROVAL", Skill(db, 2).Name);
            Assert.AreEqual("FREE_NORMAL", Skill(db, 3).Name);
        }

        [Test]
        public void Guild_Inside_SkillInfo_Turns_On_The_Flag()
        {
            var db = Read(Fragment);
            Assert.IsTrue(Skill(db, 2).Guild);
            Assert.IsFalse(Skill(db, 1).Guild);
        }

        [Test]
        public void FreeCast_Flags_Inside_SkillInfo_Turn_On()
        {
            var db = Read(Fragment);
            Assert.IsTrue(Skill(db, 3).FreeCastNormal);
            Assert.IsFalse(Skill(db, 3).FreeCastReduced);
            Assert.IsTrue(Skill(db, 4).FreeCastReduced);
            Assert.IsFalse(Skill(db, 4).FreeCastNormal);
        }

        [Test]
        public void GuildOnly_Is_Not_Guild()
        {
            Assert.IsFalse(Skill(Read(Fragment), 4).Guild);
        }

        [Test]
        public void Flag_Words_Inside_Scripts_Are_Ignored()
        {
            var db = Read(Fragment);
            Assert.IsFalse(Skill(db, 5).Guild);
            Assert.IsFalse(Skill(db, 2).FreeCastNormal);
            Assert.IsFalse(Skill(db, 4).Guild);
        }

        [Test]
        public void Flags_Outside_SkillInfo_Are_Ignored()
        {
            var db = Read("{\n Id: 7\n Name: \"X\"\n Guild: true\n}");
            Assert.IsFalse(Skill(db, 7).Guild);
        }

        [TestCase("Enemy")]
        [TestCase("Place")]
        [TestCase("Self")]
        [TestCase("Friend")]
        public void SkillType_Target_Makes_The_Skill_Active(string type)
        {
            var db = Read(@"{
	Id: 7
	SkillType: {
		" + type + @": true
	}
}");
            Assert.IsTrue(Skill(db, 7).Active);
        }

        [Test]
        public void Skill_Without_SkillType_Or_Only_Passive_Is_Passive()
        {
            var db = Read(@"{
	Id: 1
}, {
	Id: 2
	SkillType: {
		Passive: true
	}
}, {
	Id: 3
	SkillType: {
		Enemy: false
	}
}");
            Assert.IsFalse(Skill(db, 1).Active);
            Assert.IsFalse(Skill(db, 2).Active);
            Assert.IsFalse(Skill(db, 3).Active);
        }

        [Test]
        public void Target_Words_Outside_SkillType_Do_Not_Make_The_Skill_Active()
        {
            // Depois do fim do bloco, e em outro bloco ou num script, as mesmas palavras não contam.
            var db = Read(@"{
	Id: 1
	SkillType: {
		Passive: true
	}
	SkillInfo: {
		Guild: true
	}
	Unit: {
		Self: true
	}
	Script: <""
		SkillType: {
		Enemy: true
	"">
}, {
	Id: 2
	SkillType: {
		Friend: true
	}
}, {
	Id: 3
}");
            Assert.IsFalse(Skill(db, 1).Active);
            Assert.IsTrue(Skill(db, 1).Guild);
            Assert.IsTrue(Skill(db, 2).Active);
            Assert.IsFalse(Skill(db, 3).Active);
        }

        [Test]
        public void Empty_Or_Skill_Less_Text_Is_False_With_Reason()
        {
            Assert.IsFalse(RoSkillDb.TryRead("", out var db, out var reason));
            Assert.IsNull(db);
            Assert.IsNotEmpty(reason);
            Assert.IsFalse(RoSkillDb.TryRead(null, out db, out reason));
            Assert.IsFalse(RoSkillDb.TryRead("skill_db: ( )\n// Id: 1", out db, out reason));
            Assert.IsNotEmpty(reason);
        }

        [Test]
        public void Missing_File_Is_False_With_Reason()
        {
            Assert.IsFalse(RoSkillDb.TryReadFile("Z:/no/such/skill_db.conf", out var db, out var reason));
            Assert.IsNull(db);
            Assert.IsNotEmpty(reason);
        }

        // ---- SPEC-0019 (FR-9, FR-10): SPCost e tempos de conjuração por nível ----

        const string LevelFieldsPending = "T1.5: leitura de SPCost, CastTime, FixedCastTime, AfterCastActDelay e CoolDown (RoSkillDb)";

        // Id 29 como no Hercules (SkillData1 com LvN não pode ser lido como SP); id 30 com CastTime por nível e SPCost único;
        // id 31 sem nenhum dos campos.
        const string LevelFragment = @"
skill_db: (
{
	Id: 29
	Name: ""AL_INCAGI""
	MaxLevel: 3
	CastTime: 800
	AfterCastActDelay: 1000
	SkillData1: {
		Lv1: 60000
		Lv2: 80000
		Lv3: 100000
	}
	FixedCastTime: 200
	Requirements: {
		HPCost: 15
		SPCost: {
			Lv1: 18
			Lv2: 21
			Lv3: 24
		}
	}
}, {
	Id: 30
	Name: ""PER_LEVEL""
	MaxLevel: 3
	CastTime: {
		Lv1: 100
		Lv2: 200
		Lv3: 300
	}
	CoolDown: 500
	Requirements: {
		SPCost: 30
	}
}, {
	Id: 31
	Name: ""NO_FIELDS""
	MaxLevel: 2
}
)
";

        [Test, Ignore(LevelFieldsPending)]
        public void SpCost_Is_Read_Per_Level_And_As_A_Single_Value_Repeated_For_Every_Level()
        {
            var db = Read(LevelFragment);

            CollectionAssert.AreEqual(new[] { 18, 21, 24 }, Skill(db, 29).SpCost);
            CollectionAssert.AreEqual(new[] { 30, 30, 30 }, Skill(db, 30).SpCost, "valor único vale para os MaxLevel níveis");
            Assert.AreEqual(0, Skill(db, 31).SpCost.Length, "sem o campo: vazio");
        }

        [Test, Ignore(LevelFieldsPending)]
        public void CastTimes_Are_Read_Per_Level_Or_As_A_Single_Value_And_Empty_Without_The_Field()
        {
            var db = Read(LevelFragment);

            var increaseAgi = Skill(db, 29);
            CollectionAssert.AreEqual(new[] { 800, 800, 800 }, increaseAgi.CastTime);
            CollectionAssert.AreEqual(new[] { 200, 200, 200 }, increaseAgi.FixedCastTime);
            CollectionAssert.AreEqual(new[] { 1000, 1000, 1000 }, increaseAgi.AfterCastActDelay);
            Assert.AreEqual(0, increaseAgi.CoolDown.Length, "sem o campo: vazio");

            var perLevel = Skill(db, 30);
            CollectionAssert.AreEqual(new[] { 100, 200, 300 }, perLevel.CastTime);
            CollectionAssert.AreEqual(new[] { 500, 500, 500 }, perLevel.CoolDown);
            Assert.AreEqual(0, perLevel.FixedCastTime.Length);

            var none = Skill(db, 31);
            Assert.AreEqual(0, none.CastTime.Length);
            Assert.AreEqual(0, none.AfterCastActDelay.Length);
        }

        [Test, Ignore(LevelFieldsPending)]
        public void Level_Fields_Do_Not_Disturb_The_Flags_Or_The_Active_Reading()
        {
            var db = Read(Fragment);

            Assert.IsTrue(Skill(db, 2).Guild);
            Assert.AreEqual(0, Skill(db, 1).SpCost.Length, "a lista antiga não tem os campos: vazios, sem erro");
        }
    }
}
