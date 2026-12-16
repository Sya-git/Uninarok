using NUnit.Framework;
using Uninarok.ClientData;
using Uninarok.Networking.Data;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0025 FR-3, FR-4 (PLAN-0025 4.2, D5): nome da classe, com o mesmo comportamento que a seleção de personagem tinha.
    public sealed class JobNamesTests
    {
        // Cobre o maior id de mensagem usado (4218 -> 3019).
        const int TableSize = 3100;

        ClientMessageTable _table;

        // Cada linha da tabela tem o próprio id no texto, para o teste ver qual mensagem foi escolhida.
        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<ClientMessageTable>();
            _table.Keys = new string[TableSize];
            _table.Texts = new string[TableSize];
            for (int id = 0; id < TableSize; id++) _table.Texts[id] = Message(id);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_table);

        static string Message(int id) => "msg " + id;

        void AssertMessage(int job, int maleId, int femaleId)
        {
            Assert.AreEqual(Message(maleId), JobNames.Of((short)job, false, _table), $"classe {job}, masculino");
            Assert.AreEqual(Message(femaleId), JobNames.Of((short)job, true, _table), $"classe {job}, feminino");
        }

        // As pontas de cada faixa da tabela; o sexo muda o id só onde há nome próprio.
        [Ignore("pending T1.9")]
        [TestCase(0, 861, 874)]
        [TestCase(7, 868, 881)]
        [TestCase(12, 873, 886)]
        [TestCase(14, 958, 964)]
        [TestCase(18, 962, 968)]
        [TestCase(19, 963, 963)]
        [TestCase(20, 969, 969)]
        [TestCase(23, 1115, 1116)]
        [TestCase(24, 1683, 1683)]
        [TestCase(25, 1684, 1684)]
        [TestCase(4001, 970, 977)]
        [TestCase(4007, 976, 983)]
        [TestCase(4008, 984, 990)]
        [TestCase(4013, 989, 995)]
        [TestCase(4015, 996, 1002)]
        [TestCase(4019, 1000, 1006)]
        [TestCase(4020, 1001, 1001)]
        [TestCase(4021, 1007, 1007)]
        [TestCase(4046, 1117, 1118)]
        [TestCase(4047, 1119, 1120)]
        [TestCase(4049, 1121, 1122)]
        [TestCase(4054, 1648, 1648)]
        [TestCase(4059, 1653, 1653)]
        [TestCase(4066, 1654, 1654)]
        [TestCase(4072, 1660, 1660)]
        [TestCase(4218, 3019, 3019)]
        public void Of_TakesTheMessageOfTheJob(int job, int maleId, int femaleId) => AssertMessage(job, maleId, femaleId);

        // Segunda forma montada usa o nome da classe; a 3ª transcendente, o da normal.
        [Ignore("pending T1.9")]
        [TestCase(PlayerJob.JOB_KNIGHT2, PlayerJob.JOB_KNIGHT)]
        [TestCase(PlayerJob.JOB_CRUSADER2, PlayerJob.JOB_CRUSADER)]
        [TestCase(PlayerJob.JOB_LORD_KNIGHT2, PlayerJob.JOB_LORD_KNIGHT)]
        [TestCase(PlayerJob.JOB_PALADIN2, PlayerJob.JOB_PALADIN)]
        [TestCase(PlayerJob.JOB_STAR_GLADIATOR2, PlayerJob.JOB_STAR_GLADIATOR)]
        [TestCase((PlayerJob)4060, PlayerJob.JOB_RUNE_KNIGHT)]
        [TestCase((PlayerJob)4065, PlayerJob.JOB_GUILLOTINE_CROSS)]
        [TestCase((PlayerJob)4073, (PlayerJob)4066)]
        [TestCase((PlayerJob)4079, (PlayerJob)4072)]
        public void Of_VariationHasTheNameOfItsClass(PlayerJob variation, PlayerJob job)
        {
            foreach (bool female in new[] { false, true })
                Assert.AreEqual(JobNames.Of((short)job, female, _table), JobNames.Of((short)variation, female, _table), $"feminino: {female}");
        }

        [Test, Ignore("pending T1.9")]
        public void Of_JobWithoutMessageId_IsThePlayerJobIdentifier()
        {
            Assert.AreEqual("WEDDING", JobNames.Of((short)PlayerJob.JOB_WEDDING, false, _table));
            Assert.AreEqual("BABY", JobNames.Of((short)PlayerJob.JOB_BABY, true, _table));
            Assert.AreEqual("9999", JobNames.Of(9999, false, _table), "id fora do PlayerJob");
        }

        [Test, Ignore("pending T1.9")]
        public void Of_EmptyMessage_IsThePlayerJobIdentifier()
        {
            _table.Texts[861] = string.Empty;

            Assert.AreEqual("NOVICE", JobNames.Of((short)PlayerJob.JOB_NOVICE, false, _table));
        }

        [Test, Ignore("pending T1.9")]
        public void Of_WithoutTheTable_IsThePlayerJobIdentifier()
        {
            Assert.AreEqual("KNIGHT2", JobNames.Of((short)PlayerJob.JOB_KNIGHT2, false, null));
            Assert.AreEqual("LORD_KNIGHT", JobNames.Of((short)PlayerJob.JOB_LORD_KNIGHT, true, null));
        }
    }
}
