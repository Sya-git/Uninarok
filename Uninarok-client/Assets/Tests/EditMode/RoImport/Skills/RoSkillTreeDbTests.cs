using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0019 FR-6: skill_tree.conf lido sobre um trecho sintético (o arquivo real não é lido pelos testes).</summary>
    public class RoSkillTreeDbTests
    {
        const string Pending = "T1.6: leitura do skill_tree.conf (RoSkillTreeDb)";

        const string Fragment = @"
/* comentário
   Id: 999 */
Novice: {
	skills: {
		NV_BASIC: 9
	}
}
Swordsman: {
	inherit: ( ""Novice"" );

	skills: {
		SM_BASH: 10
		// SM_COMENTADA: 5
		SM_MAGNUM: {
			MaxLevel: 10
			SM_BASH: 5
		}
		SM_ENDURE: {
			MaxLevel: 10
			SM_PROVOKE: 5
			SM_BASH: 2
		}
	}
}
Acolyte: {
	skills: {
		AL_HEAL: 10
		AL_CURE: {
			MaxLevel: 1
			AL_HEAL: 2
		}
	}
}
Crusader: {
	inherit: ( ""Swordsman"" );

	skills: {
		AL_CURE: {
			MaxLevel: 1
			CR_TRUST: 5
		}
	}
}
";

        static RoSkillTreeDb Read(string text)
        {
            Assert.IsTrue(RoSkillTreeDb.TryRead(text, out var db, out var reason), reason);
            return db;
        }

        static RoServerTreeSkill Find(RoSkillTreeDb db, string job, string skill) =>
            db.Skills.Single(s => s.Job == job && s.Skill == skill);

        [Test, Ignore(Pending)]
        public void Reads_Every_Skill_Of_Every_Job_With_Its_MaxLevel_Ignoring_Comments()
        {
            var db = Read(Fragment);

            CollectionAssert.AreEquivalent(
                new[] { "Novice/NV_BASIC", "Swordsman/SM_BASH", "Swordsman/SM_MAGNUM", "Swordsman/SM_ENDURE", "Acolyte/AL_HEAL", "Acolyte/AL_CURE", "Crusader/AL_CURE" },
                db.Skills.Select(s => s.Job + "/" + s.Skill).ToArray());
            Assert.AreEqual(9, Find(db, "Novice", "NV_BASIC").MaxLevel);
            Assert.AreEqual(10, Find(db, "Swordsman", "SM_BASH").MaxLevel, "forma curta: o número é o MaxLevel");
            Assert.AreEqual(10, Find(db, "Swordsman", "SM_MAGNUM").MaxLevel, "forma em bloco: MaxLevel do bloco");
        }

        [Test, Ignore(Pending)]
        public void Reads_The_Needs_In_The_File_Order_And_None_For_The_Short_Form()
        {
            var db = Read(Fragment);

            Assert.AreEqual(0, Find(db, "Swordsman", "SM_BASH").Needs.Length);
            Assert.AreEqual(new[] { ("SM_BASH", 5) }, Find(db, "Swordsman", "SM_MAGNUM").Needs);
            Assert.AreEqual(new[] { ("SM_PROVOKE", 5), ("SM_BASH", 2) }, Find(db, "Swordsman", "SM_ENDURE").Needs, "MaxLevel não é pré-requisito");
        }

        [Test, Ignore(Pending)]
        public void The_Same_Skill_In_Two_Jobs_Keeps_Each_Jobs_Needs_Crusader_Cure_Differs()
        {
            var db = Read(Fragment);

            Assert.AreEqual(new[] { ("AL_HEAL", 2) }, Find(db, "Acolyte", "AL_CURE").Needs);
            Assert.AreEqual(new[] { ("CR_TRUST", 5) }, Find(db, "Crusader", "AL_CURE").Needs);
        }

        [Test, Ignore(Pending)]
        public void Empty_Or_Skill_Less_Text_Is_False_With_Reason()
        {
            Assert.IsFalse(RoSkillTreeDb.TryRead("", out var db, out var reason));
            Assert.IsNull(db);
            Assert.IsNotEmpty(reason);
            Assert.IsFalse(RoSkillTreeDb.TryRead(null, out db, out reason));
            Assert.IsFalse(RoSkillTreeDb.TryRead("// Swordsman: { skills: { SM_BASH: 10 } }", out db, out reason));
            Assert.IsNotEmpty(reason);
        }

        [Test, Ignore(Pending)]
        public void Missing_File_Is_False_With_Reason()
        {
            Assert.IsFalse(RoSkillTreeDb.TryReadFile("Z:/no/such/skill_tree.conf", out var db, out var reason));
            Assert.IsNull(db);
            Assert.IsNotEmpty(reason);
        }
    }
}
