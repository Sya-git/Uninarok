using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-4 (PLAN-0015 §4.4, D28): Fingir de Morto deita a unidade na pose de morto, sem os ganchos de morte, e o fim
    // do estado a põe de pé; o ícone 29 vale para qualquer unidade, por 0x0983 e por 0x0196.
    public class TrickDeadTests
    {
        SkillRig _rig;
        FakeSoundCentre _sounds;
        readonly List<VanishInfo> _vanished = new List<VanishInfo>();
        readonly List<SkillEventKind> _events = new List<SkillEventKind>();

        [SetUp]
        public void SetUp()
        {
            _rig = new SkillRig(null, TrickDead, Bash);
            _sounds = new FakeSoundCentre();
            _rig.Session.UseSkills(_rig.Settings, _rig.Db, _sounds);
            _rig.Rig.Model.Vanished += v => _vanished.Add(v);
            _rig.Session.SkillEvent += OnSkillEvent;
            _sounds.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Session.SkillEvent -= OnSkillEvent;
            _rig.Dispose();
            _vanished.Clear();
            _events.Clear();
        }

        void OnSkillEvent(in SkillEvent e) => _events.Add(e.Kind);

        Entity Get(uint id) => _rig.Rig.Get(id);

        void Deliver<T>(in T packet) where T : struct => _rig.Rig.Client.Deliver(packet);

        // Nenhum gancho de morte: nem sumiço, nem som, nem evento de skill, nem aviso de volta ao ponto de retorno.
        void AssertNoDeathHooks()
        {
            CollectionAssert.IsEmpty(_vanished, "no Vanished");
            CollectionAssert.IsEmpty(_sounds.Calls, "no sound");
            CollectionAssert.IsEmpty(_events, "no skill event");
            _rig.Session.Restart.Update(_rig.Now);
            Assert.IsFalse(_rig.Session.Restart.IsOpen, "no restart prompt");
        }

        [Test]
        public void TrickDead_Own_LiesWithoutDeathHooks_AndStandsAtTheEnd()
        {
            Deliver(TrickDeadOn(_rig.Own));
            Assert.AreEqual((EntityState.Dead, true), (Get(_rig.Own).State, Get(_rig.Own).Feigning));
            _rig.Run(1000);
            AssertNoDeathHooks();

            Deliver(TrickDeadState(_rig.Own, false));
            Assert.AreEqual((EntityState.Standing, false), (Get(_rig.Own).State, Get(_rig.Own).Feigning));
            AssertNoDeathHooks();
        }

        [Test]
        public void TrickDead_Other_LiesBy0983Or0196_AndStandsBy0196([Values(false, true)] bool by0196)
        {
            _rig.Player(PlayerB, 52, 50);
            if (by0196) Deliver(TrickDeadState(PlayerB, true));
            else Deliver(TrickDeadOn(PlayerB));
            Assert.AreEqual((EntityState.Dead, true), (Get(PlayerB).State, Get(PlayerB).Feigning));
            _rig.Run(1000);
            AssertNoDeathHooks();

            Deliver(TrickDeadState(PlayerB, false));
            Assert.AreEqual((EntityState.Standing, false), (Get(PlayerB).State, Get(PlayerB).Feigning));
            AssertNoDeathHooks();
        }

        [Test]
        public void TrickDead_UnitThatEnteredTheViewDead_StandsAtTheEnd()
        {
            // O servidor manda quem finge de morto com o byte de estado 1 (dead_sit) no pacote de entrada.
            Deliver(Stand(PlayerB, 52, 50, type: 0, gid: PlayerB, job: 1, state: 1));
            Assert.AreEqual(EntityState.Dead, Get(PlayerB).State);

            Deliver(TrickDeadState(PlayerB, false));
            Assert.AreEqual(EntityState.Standing, Get(PlayerB).State);
            AssertNoDeathHooks();
        }

        [Test]
        public void TrickDead_IsNotADeath_TheUnitIsNotRemoved()
        {
            _rig.Monster(MonsterA, 53, 50);
            Deliver(TrickDeadOn(MonsterA));
            _rig.Run(_rig.Rig.Settings.DeadMonsterLingerMs + 1000);
            Assert.IsTrue(_rig.Rig.Has(MonsterA), "a dead monster would be removed; a feigning one stays");
            Assert.AreEqual(EntityState.Dead, Get(MonsterA).State);
            AssertNoDeathHooks();
        }

        [Test]
        public void TrickDead_StopsAWalk()
        {
            var own = Get(_rig.Own);
            Deliver(OwnMove(own.CellX, own.CellY, own.CellX + 5, own.CellY, _rig.Now));
            _rig.Run(100);
            Assert.IsTrue(Get(_rig.Own).Walking);
            Deliver(TrickDeadOn(_rig.Own));
            Assert.IsFalse(Get(_rig.Own).Walking);
        }

        [Test]
        public void TrickDead_UnknownUnit_IsIgnored()
        {
            Assert.DoesNotThrow(() => Deliver(TrickDeadOn(PlayerB)));
            Assert.DoesNotThrow(() => Deliver(TrickDeadState(PlayerB, false)));
            Assert.IsFalse(_rig.Rig.Has(PlayerB));
        }

        [Test]
        public void TrickDead_EndOfAnotherIcon_DoesNotStandADeadUnit()
        {
            _rig.Player(PlayerB, 52, 50);
            Deliver(VanishPacket(PlayerB, 1));
            Deliver(new STATUS_CHANGE_END(Hex(Le16(46) + Le(PlayerB) + "00")));
            Assert.AreEqual(EntityState.Dead, Get(PlayerB).State);
        }

        // ---- o uso próprio: deitado, só Fingir de Morto pode ser usada, para levantar ----

        [Test]
        public void TrickDead_Own_WhileFeigning_OnlyTrickDeadIsSent()
        {
            Deliver(TrickDeadOn(_rig.Own));
            Assert.AreEqual(SkillUseResult.Dead, _rig.Session.SkillUse.Choose(Bash.Id));
            Assert.AreEqual(SkillUseResult.Sent, _rig.Session.SkillUse.Choose(TrickDead.Id));
            Assert.AreEqual(1, _rig.Count(PacketIds.USE_SKILL_TO_ID));
        }

        [Test]
        public void TrickDead_Own_ReallyDead_TrickDeadIsNotSent()
        {
            Deliver(VanishPacket(_rig.Own, 1));
            Assert.AreEqual(SkillUseResult.Dead, _rig.Session.SkillUse.Choose(TrickDead.Id));
            Assert.AreEqual(0, _rig.Count(PacketIds.USE_SKILL_TO_ID));
        }
    }
}
