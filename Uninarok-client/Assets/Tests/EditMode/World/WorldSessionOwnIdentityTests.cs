using NUnit.Framework;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;

namespace Uninarok.World.Tests
{
    // SPEC-0025 FR-3, FR-4 (PLAN-0025 4.2): nome e visual do próprio personagem para a janela de informações básicas.
    public sealed class WorldSessionOwnIdentityTests
    {
        const short Swordman = 1, Knight = 7;

        WorldSessionTests.Rig _rig;

        [SetUp]
        public void SetUp() => _rig = new WorldSessionTests.Rig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        // O registro de OwnCharacterTests: id 140593, "One", classe 7, slot 0.
        static byte[] Character() => OwnCharacterTests.Character();

        void ChangeClass(short job) =>
            _rig.Client.Deliver(new UNIT_LOOK_CHANGE(WorldSessionTests.Hex(
                WorldSessionTests.Le(_rig.Model.OwnId) + "00" + WorldSessionTests.Le((uint)job) + WorldSessionTests.Le(0))));

        short OwnJob()
        {
            Assert.IsTrue(_rig.Session.TryGetOwnLook(out var look), "sem visual do próprio personagem");
            return look.Job;
        }

        [Test]
        [Ignore("pending T1.11")]
        public void OwnName_WithoutTheCharacterList_IsEmpty() => Assert.AreEqual(string.Empty, _rig.Session.OwnName);

        [Test]
        [Ignore("pending T1.11")]
        public void OwnName_IsTheNameOfTheSessionCharacter()
        {
            var other = OwnCharacterTests.Character(c =>
            {
                c.CharId = 140594;
                c.Slot = 1;
                c.Name = "Two";
                return c;
            });
            _rig.Flow.StartLogin("u", "p");
            _rig.Client.RaiseConnected(ConnectionRole.Login);
            _rig.Client.Deliver(TestPackets.AcceptLogin(TestPackets.ServerEntry(new byte[] { 10, 0, 0, 1 }, 6121, "First")));
            _rig.Flow.SelectServer(0);
            _rig.Client.RaiseConnected(ConnectionRole.Character);
            _rig.Client.Deliver(TestPackets.CharacterData(other, Character()));
            _rig.Client.Deliver(TestPackets.PinLoginState(0));
            _rig.Flow.SelectCharacter(0);
            _rig.Client.Deliver(TestPackets.MapAccepted(140593, "prontera.gat", new byte[] { 10, 0, 0, 2 }, 6122));

            Assert.AreEqual("One", _rig.Session.OwnName);
        }

        [Test]
        [Ignore("pending T1.11")]
        public void TryGetOwnLook_BeforeTheFirstEntry_IsFalse() => Assert.IsFalse(_rig.Session.TryGetOwnLook(out _));

        [Test]
        [Ignore("pending T1.11")]
        public void TryGetOwnLook_OnTheMap_IsTheLookOfTheCharacter()
        {
            _rig.ToInGame(Character());

            Assert.AreEqual(Knight, OwnJob());
        }

        [Test]
        [Ignore("pending T1.11")]
        public void TryGetOwnLook_AfterTheClassChange_HasTheNewJob()
        {
            _rig.ToInGame(Character());

            ChangeClass(Swordman);

            Assert.AreEqual(Swordman, OwnJob());
        }

        [Test]
        [Ignore("pending T1.11")]
        public void TryGetOwnLook_BetweenMaps_KeepsTheLastLook()
        {
            _rig.ToInGame(Character());
            ChangeClass(Swordman);

            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            Assert.IsNull(_rig.Model, "entre mapas não há mundo");
            Assert.AreEqual(Swordman, OwnJob(), "sem mapa");

            _rig.Session.BeginMap(_rig.Grid);
            Assert.AreEqual(Swordman, OwnJob(), "no mapa novo");
        }
    }
}
