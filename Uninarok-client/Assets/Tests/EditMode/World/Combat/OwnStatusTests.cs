using NUnit.Framework;
using Uninarok.Networking.Data;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0026 FR-17 (PLAN-0026 4.3, 6): o peso do OwnStatus. Escritos antes do código (T2.1).
    public class OwnStatusTests
    {
        Rig _rig;

        OwnStatus Status => _rig.Session.Status;

        [SetUp]
        public void SetUp() => _rig = new Rig().ToInGame();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        void Deliver(int var, int value) => _rig.Client.Deliver(Parameter(var, value));

        [Test]
        public void Weight_FromParameterChange_Vars24And25()
        {
            int version = Status.Version;
            Deliver(24, 12345);
            Deliver(25, 24300);

            Assert.AreEqual((12345L, 24300L), (Status.Weight, Status.MaxWeight));
            Assert.Greater(Status.Version, version);

            version = Status.Version;
            Deliver(24, 12345);
            Assert.AreEqual(version, Status.Version, "o mesmo valor não muda nada");
        }

        [Test]
        public void Weight_KeptAcrossMaps_AndZeroedByReset()
        {
            Deliver(24, 100);
            Deliver(25, 20000);
            _rig.Session.BeginMap(_rig.Grid); // outro mapa
            Assert.AreEqual((100L, 20000L), (Status.Weight, Status.MaxWeight));

            Status.Reset();

            Assert.AreEqual((0L, 0L), (Status.Weight, Status.MaxWeight));
        }

        [Test]
        public void WeightText_IsInTenths()
        {
            Deliver(24, 12345);
            Deliver(25, 24300);

            Assert.AreEqual("1234 / 2430", Status.WeightText());
        }

        // SPEC-0022 FR-15: a carga do personagem escreve o zeny sem avisar ganho.
        [Test]
        public void Zeny_FromTheCharacter_AndReset_RaiseNoEvent()
        {
            int events = 0;
            Status.ZenyChanged += (_, __) => events++;

            Status.From(new CharInfo { Zeny = 500 });
            Assert.AreEqual(500L, Status.Zeny);

            Status.Reset();
            Assert.AreEqual(0L, Status.Zeny);
            Assert.AreEqual(0, events);
        }
    }
}
