using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 §5, conferência visual (PLAN-0014 4.11): as linhas da lista e a mescla, sobre dados sintéticos.</summary>
    public class RoSkillVisualCheckTests
    {
        const int Basic = 1, SwordMastery = 2, Bash = 5, Provoke = 6, Heal = 28, NpcPiercing = 158, Unlisted = 900;

        const string ServerDb = @"
skill_db: (
{
	Id: 1
	Name: ""NV_BASIC""
}, {
	Id: 2
	Name: ""SM_SWORD""
	SkillType: {
		Passive: true
	}
}, {
	Id: 5
	Name: ""SM_BASH""
	SkillType: {
		Enemy: true
	}
}, {
	Id: 6
	Name: ""SM_PROVOKE""
	SkillType: {
		Enemy: true
	}
}, {
	Id: 28
	Name: ""AL_HEAL""
	SkillType: {
		Friend: true
	}
}, {
	Id: 158
	Name: ""NPC_PIERCINGATT""
	SkillType: {
		Enemy: true
	}
}
)
";

        static RoSkillDb Server()
        {
            Assert.IsTrue(RoSkillDb.TryRead(ServerDb, out var db, out var reason), reason);
            return db;
        }

        static SkillRecord Record(int id, string idName, string en = "", string pt = "") =>
            new SkillRecord { Id = id, IdName = idName, Names = new[] { en, pt, "", "" } };

        // Acólito (4) vem antes do espadachim (1) em covered-jobs/; o novato (0) não é coberto.
        static RoSkillDataResult Data(params int[] swordman)
        {
            if (swordman.Length == 0) swordman = new[] { Provoke, Bash, SwordMastery, NpcPiercing, Heal };
            var acolyte = new[] { Heal };
            var novice = new[] { Basic };
            var data = new RoSkillDataResult
            {
                Skills = new[]
                {
                    Record(Basic, "NV_BASIC"), Record(SwordMastery, "SM_SWORD"), Record(Bash, "SM_BASH", "Bash", "Golpe Fulminante"),
                    Record(Provoke, "SM_PROVOKE", "Provoke", "Provocar"), Record(Heal, "AL_HEAL", "Heal", "Curar"),
                    Record(NpcPiercing, "NPC_PIERCINGATT"), Record(Unlisted, "XX_UNLISTED"),
                },
                Jobs = new[]
                {
                    new JobRecord { Job = 0, Name = "JT_NOVICE", FirstSkill = 0, SkillCount = novice.Length },
                    new JobRecord { Job = 1, Name = "JT_SWORDMAN", FirstSkill = 1, SkillCount = swordman.Length, Covered = true },
                    new JobRecord { Job = 4, Name = "JT_ACOLYTE", FirstSkill = 1 + swordman.Length, SkillCount = acolyte.Length, Covered = true },
                },
                SkillIdsByJob = novice.Concat(swordman).Concat(acolyte).ToArray(),
                SkillEffectRows = new[]
                {
                    new SkillEffectRow { SkillId = Bash, FirstRef = 0, RefCount = 4 },
                    new SkillEffectRow { SkillId = Provoke, NoEffect = true, FirstRef = 4 },
                },
                SkillEffectRefs = new[]
                {
                    new SkillEffectRef { Role = SkillEffectRole.Hit, EffectId = 0 },
                    new SkillEffectRef { Role = SkillEffectRole.Caster, EffectId = 15 },
                    new SkillEffectRef { Role = SkillEffectRole.Hit, EffectId = 1 },
                    new SkillEffectRef { Role = SkillEffectRole.Hit, Level = 5, EffectId = 1 },
                },
            };
            // Sem efeito por golpe, para que os outros testes vejam só os papéis.
            data.PerBlow = new PerBlowRule { DefaultEffect = -1 };
            Cover(data, 4, 3);
            Cover(data, 1, 4);
            return data;
        }

        static void Cover(RoSkillDataResult data, int job, int line)
        {
            var row = new RoCoveredJobRow { File = "base.csv", Line = line };
            data.Provenance.SetCoveredJob(job, RoAuthoredAt.Of("covered-jobs", row, "covered"));
        }

        static IReadOnlyList<RoVisualCheckRow> Rows(params int[] swordman) => RoSkillVisualCheck.Rows(Data(swordman), Server());

        static RoVisualCheckFile Merge(IReadOnlyList<RoVisualCheckRow> rows, string existing = null)
        {
            var file = RoSkillVisualCheck.Merge(rows, existing);
            Assert.IsTrue(file.Ok, string.Join("\n", file.Problems));
            return file;
        }

        static string Line(string text, int id) =>
            text.Split('\n').Single(l => l.StartsWith("| " + id + " |"));

        // O que o owner faz: troca as duas últimas colunas de uma linha.
        static string Annotate(string text, int id, string result, string note)
        {
            string line = Line(text, id);
            string changed = Regex.Replace(line, @"\| não conferida \|\s*\|$", m => "| " + result + " | " + note + " |");
            Assert.AreNotEqual(line, changed);
            return text.Replace(line, changed);
        }

        static string Section(string text, string title)
        {
            int start = text.IndexOf("## " + title, System.StringComparison.Ordinal);
            if (start < 0) return "";
            int end = text.IndexOf("\n## ", start + 3, System.StringComparison.Ordinal);
            return end < 0 ? text.Substring(start) : text.Substring(start, end - start);
        }

        [Test]
        public void Rows_AreTheActiveSkillsOfTheCoveredJobs_OnceEach_WithoutNpc()
        {
            var rows = Rows();

            // Heal é do acólito, o primeiro em covered-jobs/; depois o espadachim, por id.
            CollectionAssert.AreEqual(new[] { Heal, Bash, Provoke }, rows.Select(r => r.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "JT_ACOLYTE", "JT_SWORDMAN", "JT_SWORDMAN" }, rows.Select(r => r.Job).ToArray());
        }

        [Test]
        public void Rows_CarryNamesEffectsByRoleAndTheInitialResult()
        {
            var rows = Rows().ToDictionary(r => r.Id);

            Assert.AreEqual("SM_BASH", rows[Bash].IdName);
            Assert.AreEqual("Bash", rows[Bash].NameEnUs);
            Assert.AreEqual("Golpe Fulminante", rows[Bash].NamePtBr);
            Assert.AreEqual("Caster 15; Hit 0, 1", rows[Bash].Effects);
            Assert.AreEqual("sem efeito", rows[Provoke].Effects, "linha none");
            Assert.AreEqual("sem efeito", rows[Heal].Effects, "sem linha");
            Assert.AreEqual("não conferida", rows[Bash].Result);
            Assert.AreEqual("", rows[Bash].Note);
        }

        [Test]
        public void Rows_WriteTheNewRolesInPortuguese() // SPEC-0014 FR-5 (D44, D45)
        {
            RoSkillDataResult data = Data();
            data.SkillEffectRefs[0].Role = SkillEffectRole.FirstHit;
            data.SkillEffectRefs[1].Role = SkillEffectRole.Interrupted;

            var rows = RoSkillVisualCheck.Rows(data, Server()).ToDictionary(r => r.Id);

            Assert.AreEqual("Hit 1; PrimeiroGolpe 0; Interrompido 15", rows[Bash].Effects);
        }

        [Test]
        public void Rows_WriteStruckInPortuguese() // SPEC-0014 FR-5 (D50)
        {
            RoSkillDataResult data = Data();
            data.SkillEffectRefs[0].Role = SkillEffectRole.Struck;

            var rows = RoSkillVisualCheck.Rows(data, Server()).ToDictionary(r => r.Id);

            StringAssert.Contains("GolpeRecebido 0", rows[Bash].Effects);
        }

        [Test]
        public void Rows_ShowThePerBlowEffect_UnlessTheRuleCancelsIt() // spec §5 (PLAN-0014 4.11)
        {
            RoSkillDataResult data = Data();
            data.PerBlow = new PerBlowRule { DefaultEffect = 16, ExceptSkills = new[] { Provoke }, ExceptEffects = new[] { -1 } };

            var rows = RoSkillVisualCheck.Rows(data, Server()).ToDictionary(r => r.Id);

            Assert.AreEqual("Caster 15; Hit 0, 1; PorGolpe 16", rows[Bash].Effects);
            Assert.AreEqual("sem efeito", rows[Provoke].Effects, "a exceção anula");
            Assert.AreEqual("sem efeito", rows[Heal].Effects, "sem linha a skill responde Missing e nada toca");

            data.PerBlow.ExceptSkills = new[] { Bash };
            data.PerBlow.ExceptEffects = new[] { 82 };
            rows = RoSkillVisualCheck.Rows(data, Server()).ToDictionary(r => r.Id);

            Assert.AreEqual("Caster 15; Hit 0, 1; PorGolpe 82", rows[Bash].Effects, "a exceção troca o id");
            Assert.AreEqual("sem efeito; PorGolpe 16", rows[Provoke].Effects);
        }

        [Test]
        public void Merge_TheHeaderSaysThePerBlowEffectNeedsDamage() // spec §5 (PLAN-0014 4.11)
        {
            StringAssert.Contains("`PorGolpe` só toca se a skill causar dano", Merge(Rows()).Text);
        }

        [Test]
        public void Rows_ACoveredSkillTheServerDbLacks_IsIncludedAndNamed()
        {
            LogAssert.Expect(LogType.Warning, new Regex("XX_UNLISTED"));

            var rows = Rows(Bash, Unlisted);

            CollectionAssert.Contains(rows.Select(r => r.Id).ToArray(), Unlisted);
        }

        [Test]
        public void Merge_FirstTime_WritesTheHeaderTheCountsAndTheTable()
        {
            var file = Merge(Rows());

            StringAssert.Contains("| Id | IdName | Nome (en-US) | Nome (pt-BR) | Job | Efeitos | Resultado | Observação |", file.Text);
            StringAssert.Contains("- não conferida: 3\n", file.Text);
            StringAssert.Contains("- aprovada: 0\n", file.Text);
            foreach (string value in new[] { "`aprovada`", "`reprovada`", "`sem GIF`", "`fora do escopo`" })
                StringAssert.Contains(value, file.Text);
            StringAssert.Contains("| Bash | Golpe Fulminante | JT_SWORDMAN | Caster 15; Hit 0, 1 | não conferida |", Line(file.Text, Bash));
            Assert.AreEqual(3, file.NotApproved.Count);
            CollectionAssert.IsEmpty(file.Problems);
            Assert.IsFalse(file.Text.Contains("Fora da lista atual\n"));
        }

        [Test]
        public void Merge_Again_KeepsResultAndNote_RebuildsTheRest_AndIsStable()
        {
            string first = Merge(Rows()).Text;
            string edited = Annotate(first, Bash, "reprovada", @"faltam os clarões \| e o som");
            edited = edited.Replace("Golpe Fulminante", "nome velho").Replace("\n", "\r\n");

            var again = Merge(Rows(), edited);

            StringAssert.Contains("Golpe Fulminante", Line(again.Text, Bash));
            StringAssert.Contains(@"| reprovada | faltam os clarões \| e o som |", Line(again.Text, Bash));
            StringAssert.Contains("- reprovada: 1\n", again.Text);
            Assert.AreEqual(again.Text, Merge(Rows(), again.Text).Text);
            Assert.AreEqual(first, Merge(Rows(), first).Text);
        }

        [Test]
        public void Merge_APipeInANewName_IsEscaped()
        {
            var rows = new[] { new RoVisualCheckRow { Id = 7, IdName = "A|B", Result = "não conferida" } };

            var file = Merge(rows);

            StringAssert.Contains(@"| A\|B |", Line(file.Text, 7));
            Assert.AreEqual(file.Text, Merge(rows, file.Text).Text);
        }

        [Test]
        public void Merge_AnAnnotatedSkillThatLeaves_GoesToTheOutSection_AndComesBack()
        {
            string edited = Annotate(Merge(Rows()).Text, Bash, "aprovada", "ok");

            var without = Merge(Rows(Provoke), edited);

            StringAssert.Contains("| aprovada | ok |", Line(Section(without.Text, "Fora da lista atual"), Bash));
            StringAssert.Contains("- aprovada: 0\n", without.Text);
            Assert.AreEqual(without.Text, Merge(Rows(Provoke), without.Text).Text);

            var back = Merge(Rows(), without.Text);

            Assert.AreEqual("", Section(back.Text, "Fora da lista atual"));
            StringAssert.Contains("| aprovada | ok |", Line(back.Text, Bash));
        }

        [Test]
        public void Merge_AnUntouchedSkillThatLeaves_IsDropped()
        {
            var without = Merge(Rows(Provoke), Merge(Rows()).Text);

            Assert.IsFalse(without.Text.Contains("SM_BASH"));
        }

        static void AssertRefused(string existing, string cited)
        {
            var file = RoSkillVisualCheck.Merge(Rows(), existing);

            Assert.IsFalse(file.Ok);
            Assert.IsNull(file.Text);
            Assert.IsTrue(file.Problems.Any(p => p.Contains(cited)), string.Join("\n", file.Problems));
        }

        [Test]
        public void Merge_AMalformedLine_IsRefusedAndCited()
        {
            string text = Merge(Rows()).Text;
            string line = Line(text, Bash);

            AssertRefused(text.Replace(line, line + " a mais |"), "SM_BASH");
            AssertRefused(text.Replace(line, line.Substring(2)), "SM_BASH");
            AssertRefused(text.Replace(line, line.Replace("| 5 |", "| cinco |")), "SM_BASH");
            AssertRefused(Annotate(text, Bash, "reprovada", "linha um\nlinha dois"), "linha dois");
            AssertRefused("anotações soltas, sem tabela", "tabela");
        }

        [Test]
        public void Merge_ARepeatedId_IsRefusedAndCited()
        {
            string text = Merge(Rows()).Text;
            string line = Line(text, Bash);

            AssertRefused(text.Replace(line, line + "\n" + line), "SM_BASH");
        }

        [Test]
        public void Merge_AnUnknownResult_IsRefusedAndCited()
        {
            string text = Merge(Rows()).Text;

            AssertRefused(Annotate(text, Bash, "ok", ""), "SM_BASH");
            AssertRefused(Annotate(text, Bash, "", ""), "SM_BASH");
        }

        [Test]
        public void Merge_NotApproved_HasEverythingThatIsNotApproved_WithResultAndNote()
        {
            string text = Merge(Rows()).Text;
            text = Annotate(text, Heal, "aprovada", "");
            text = Annotate(text, Bash, "fora do escopo", "status é de outra spec");

            var file = Merge(Rows(), text);

            Assert.AreEqual(2, file.NotApproved.Count);
            StringAssert.Contains("SM_BASH", file.NotApproved[0]);
            StringAssert.Contains("fora do escopo", file.NotApproved[0]);
            StringAssert.Contains("status é de outra spec", file.NotApproved[0]);
            StringAssert.Contains("SM_PROVOKE", file.NotApproved[1]);
            StringAssert.Contains("não conferida", file.NotApproved[1]);
        }

        [Test]
        public void Merge_RejectedOrOutOfScopeWithoutANote_IsListedButStillWritten()
        {
            string text = Merge(Rows()).Text;
            text = Annotate(text, Bash, "reprovada", "");
            text = Annotate(text, Provoke, "fora do escopo", "");
            text = Annotate(text, Heal, "sem GIF", "");

            var file = Merge(Rows(), text);

            Assert.AreEqual(2, file.Problems.Count);
            StringAssert.Contains("SM_BASH", file.Problems[0]);
            StringAssert.Contains("SM_PROVOKE", file.Problems[1]);
        }
    }
}
