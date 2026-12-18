using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0028 FR-13 (PLAN-0028 4.8): as opções da unidade no modelo e a camuflagem de NPC, sem cena.
    // Test-first: os casos entram ignorados e a T8.4 (modelo) e a T8.5 (sessão) tiram o Ignore.
    public class WorldModelOptionsTests
    {
        sealed class Grid : IWalkGrid
        {
            public int Width => 300;
            public int Height => 300;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        const uint NpcId = 110000001, PlayerId = 2000002, Unknown = 999;
        const int Cloak = 0x4, Sight = 0x1;
        const byte TypeNpc = 6, TypePlayer = 0;

        WorldSettings _settings;
        WorldModel _world;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<WorldSettings>();
            _world = new WorldModel(new Grid(), _settings, 64);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        int Add(uint id, EntityKind kind) =>
            _world.Upsert(id, kind, new EntityLook { Job = 111 }, 200, 50, 50, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);

        // ---- modelo ----

        [Test, Ignore("pending T8.4")]
        public void Entity_Cloaked_OnlyNpcWithBit()
        {
            var npc = new Entity { Kind = EntityKind.Npc, Options = Cloak };
            var player = new Entity { Kind = EntityKind.Player, Options = Cloak };
            Assert.IsTrue(npc.Cloaked, "NPC com o bit");
            Assert.IsFalse(player.Cloaked, "jogador é da SPEC-0032");
            Assert.IsFalse(new Entity { Kind = EntityKind.Npc, Options = Sight }.Cloaked, "outro bit");
            Assert.IsFalse(new Entity { Kind = EntityKind.Npc }.Cloaked, "sem opções");
            Assert.AreEqual(0x4, Entity.OptionCloak);
        }

        [Test, Ignore("pending T8.4")]
        public void SetOptions_Changes_RaisesVersion()
        {
            int slot = Add(NpcId, EntityKind.Npc);
            int before = _world[slot].Version;

            _world.SetOptions(NpcId, Cloak);

            Assert.AreEqual(Cloak, _world[slot].Options);
            Assert.IsTrue(_world[slot].Cloaked);
            Assert.Greater(_world[slot].Version, before);

            int cloaked = _world[slot].Version;
            _world.SetOptions(NpcId, 0);
            Assert.AreEqual(0, _world[slot].Options);
            Assert.IsFalse(_world[slot].Cloaked);
            Assert.Greater(_world[slot].Version, cloaked);
        }

        [Test, Ignore("pending T8.4")]
        public void SetOptions_Repeated_KeepsVersion()
        {
            int slot = Add(NpcId, EntityKind.Npc);
            _world.SetOptions(NpcId, Cloak);
            int version = _world[slot].Version;

            _world.SetOptions(NpcId, Cloak);

            Assert.AreEqual(version, _world[slot].Version);
        }

        [Test, Ignore("pending T8.4")]
        public void SetOptions_UnknownId_DoesNothing()
        {
            int slot = Add(NpcId, EntityKind.Npc);
            int version = _world[slot].Version;

            Assert.DoesNotThrow(() => _world.SetOptions(Unknown, Cloak));

            Assert.IsFalse(_world.TryGetSlot(Unknown, out _));
            Assert.AreEqual(version, _world[slot].Version);
            Assert.AreEqual(0, _world[slot].Options);
        }

        // ---- sessão ----

        [Test, Ignore("pending T8.5")]
        public void WorldSession_Stand_AppliesOptions()
        {
            using var rig = new Rig().ToInGame();
            rig.Client.Deliver(Stand(NpcId, 50, 50, type: TypeNpc, job: 111, effect: Cloak));
            rig.Client.Deliver(Stand(PlayerId, 52, 50, type: TypePlayer, gid: 5, job: 7, effect: Cloak));

            Assert.IsTrue(rig.Get(NpcId).Cloaked);
            Assert.AreEqual(Cloak, rig.Get(NpcId).Options);
            Assert.IsFalse(rig.Get(PlayerId).Cloaked, "o bit em jogador não camufla");

            rig.Client.Deliver(Stand(NpcId, 50, 50, type: TypeNpc, job: 111, effect: 0));
            Assert.IsFalse(rig.Get(NpcId).Cloaked, "reenvio sem o bit");
        }

        [Test, Ignore("pending T8.5")]
        public void WorldSession_New_AppliesOptions()
        {
            using var rig = new Rig().ToInGame();
            rig.Client.Deliver(New(NpcId, 50, 50, type: TypeNpc, job: 111, effect: Cloak));
            Assert.IsTrue(rig.Get(NpcId).Cloaked);

            rig.Client.Deliver(New(NpcId, 50, 50, type: TypeNpc, job: 111, effect: 0));
            Assert.IsFalse(rig.Get(NpcId).Cloaked);
        }

        [Test, Ignore("pending T8.5")]
        public void WorldSession_MoveEntry_AppliesOptions()
        {
            using var rig = new Rig().ToInGame();
            rig.Client.Deliver(MoveEntry(NpcId, 50, 50, 55, 50, 1000, type: TypeNpc, effect: Cloak));
            Assert.IsTrue(rig.Get(NpcId).Cloaked);

            rig.Client.Deliver(MoveEntry(NpcId, 50, 50, 55, 50, 1000, type: TypeNpc, effect: 0));
            Assert.IsFalse(rig.Get(NpcId).Cloaked);
        }

        [Test, Ignore("pending T8.5")]
        public void WorldSession_StateChange_TurnsCloakOnAndOff()
        {
            using var rig = new Rig().ToInGame();
            rig.Client.Deliver(Stand(NpcId, 50, 50, type: TypeNpc, job: 111));
            Assert.IsFalse(rig.Get(NpcId).Cloaked);
            int version = rig.Get(NpcId).Version;

            rig.Client.Deliver(StateChange(NpcId, Cloak));
            Assert.IsTrue(rig.Get(NpcId).Cloaked, "bit ligado: some");
            Assert.Greater(rig.Get(NpcId).Version, version);

            rig.Client.Deliver(StateChange(NpcId, 0));
            Assert.IsFalse(rig.Get(NpcId).Cloaked, "bit desligado: aparece");

            Assert.DoesNotThrow(() => rig.Client.Deliver(StateChange(Unknown, Cloak)), "unidade desconhecida");
            Assert.IsFalse(rig.Has(Unknown));
        }

        // 0x0229: id, estado do corpo, estado de saúde, opções e karma.
        static UNIT_STATE_CHANGE StateChange(uint id, int effect) =>
            new UNIT_STATE_CHANGE(Hex(Le(id) + "0000" + "0000" + Le((uint)effect) + "00"));
    }
}
