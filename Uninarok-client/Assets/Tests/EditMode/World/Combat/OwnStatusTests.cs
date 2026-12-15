using System;
using System.Buffers.Binary;
using NUnit.Framework;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0026 FR-17 (PLAN-0026 4.3, 6): o peso do OwnStatus. Escritos antes do código (T2.1).
    // SPEC-0027 FR-9 (PLAN-0027 4.3, 6): pontos e valores de combate.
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

        // Na ordem das variáveis 9 e 41 a 53.
        int[] Combat() => new[]
        {
            Status.StatusPoints, Status.Atk1, Status.Atk2, Status.Matk1, Status.Matk2, Status.Def1, Status.Def2,
            Status.Mdef1, Status.Mdef2, Status.Hit, Status.Flee1, Status.Flee2, Status.Critical, Status.Aspd
        };

        static readonly int[] CombatVars = { 9, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53 };

        // 0x00BD com pontos 48 e os treze valores de combate 101 a 113.
        static STATUS_INITIAL Initial()
        {
            var payload = new byte[STATUS_INITIAL.Size - 2];
            BinaryPrimitives.WriteInt16LittleEndian(payload, 48);
            for (int i = 0; i < 13; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(14 + i * 2), (ushort)(101 + i));
            return new STATUS_INITIAL(payload);
        }

        static readonly int[] InitialValues = { 48, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113 };

        [Test]
        public void Combat_FromParameterChange_Vars9And41To53()
        {
            for (int i = 0; i < CombatVars.Length; i++)
            {
                int version = Status.Version;
                Deliver(CombatVars[i], 200 + i);
                Assert.Greater(Status.Version, version, $"variável {CombatVars[i]}");

                version = Status.Version;
                Deliver(CombatVars[i], 200 + i);
                Assert.AreEqual(version, Status.Version, "o mesmo valor não muda nada");
            }

            CollectionAssert.AreEqual(new[] { 200, 201, 202, 203, 204, 205, 206, 207, 208, 209, 210, 211, 212, 213 }, Combat());
        }

        [Test]
        public void SetCombat_WritesPointsAndCombatValues()
        {
            int version = Status.Version;
            Status.SetCombat(Initial());

            CollectionAssert.AreEqual(InitialValues, Combat());
            Assert.Greater(Status.Version, version);

            version = Status.Version;
            Status.SetCombat(Initial());
            Assert.AreEqual(version, Status.Version, "os mesmos valores não mudam nada");
        }

        [Test]
        public void Combat_ZeroedByReset()
        {
            Status.SetCombat(Initial());

            Status.Reset();

            CollectionAssert.AreEqual(new int[CombatVars.Length], Combat());
        }
    }
}
