using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Uninarok.Map;
using Uninarok.Networking.Packets;
using Uninarok.Sprites;
using Uninarok.World.View;
using MouseCursor = Uninarok.World.View.MouseCursor;

namespace Uninarok.World.Tests
{
    // SPEC-0010 FR-9, FR-13, FR-19 (PLAN-0010 4.11, T7.3): every action through simulated devices, to the own character of a session.
    public class OwnInputTests : InputTestFixture
    {
        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        WorldSessionTests.Rig _rig;
        GameObject _go;
        OwnInput _input;
        Mouse _mouse;
        Keyboard _keyboard;
        KeyBindings _keys;
        double _now;
        int _x = 155, _y = 200;
        uint _unit;
        bool _over = true;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _rig = new WorldSessionTests.Rig();
            _rig.ToInGame(OwnCharacterTests.Character());
            _go = new GameObject("Input");
            _input = _go.AddComponent<OwnInput>();
            _input.Actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _input.Own = () => _rig.Session.Own;
            _input.Combat = () => _rig.Session.Combat;
            _keys = new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
            _input.Keys = _keys;
            _input.Bind();
            _now = 100.0;
            (_x, _y, _over, _unit) = (155, 200, true, 0u);
        }

        public override void TearDown()
        {
            var actions = _input.Actions;
            _input.Unbind();
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(actions);
            _rig.Dispose();
            base.TearDown();
        }

        void Frame(double seconds = 0.016)
        {
            _now += seconds;
            _input.Step(_now, _over, _x, _y, _unit);
        }

        int Moves => _rig.Client.SentCount(PacketIds.REQUEST_MOVE);

        [Test]
        public void LeftClick_AsksToWalk_Once()
        {
            Press(_mouse.leftButton);
            Frame();
            Assert.AreEqual(1, Moves);
            Assert.AreEqual(WorldSessionTests.Hex("5F03" + WorldSessionTests.Pos(155, 200, 0)), _rig.Client.Sent[0].Bytes);
            Release(_mouse.leftButton);
            for (int i = 0; i < 100; i++) Frame();
            Assert.AreEqual(1, Moves);
        }

        [Test]
        public void Holding_AsksAgainEvery500ms_AndWhenTheCellChanges()
        {
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            for (int i = 0; i < 49; i++) Frame(0.01);
            Assert.AreEqual(1, Moves, "490 ms");
            Frame(0.011);
            Assert.AreEqual(2, Moves, "500 ms");
            _x = 156;
            Frame();
            Assert.AreEqual(3, Moves, "another cell at once");
            Frame(0.4);
            Assert.AreEqual(3, Moves);
            _over = false;
            Frame(2);
            Assert.AreEqual(3, Moves, "no cell under the mouse");
            _over = true;
            Frame();
            Assert.AreEqual(4, Moves);
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame(5);
            Assert.AreEqual(4, Moves);
        }

        // D36: the server starts a repeated walk over on its next cell, which is felt.
        [Test]
        public void Holding_OnACellItWalksTo_AsksNoMore()
        {
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            _rig.Client.Deliver(WorldSessionTests.OwnMove(150, 200, 155, 200, _rig.Clock.Now));
            Assert.IsTrue(_rig.Session.Own.IsWalkingTo(155, 200));
            Assert.IsFalse(_rig.Session.Own.IsWalkingTo(154, 200));
            Frame(0.6);
            Assert.AreEqual(1, Moves, "on its way there");
            _x = 157;
            Frame();
            Assert.AreEqual(2, Moves, "another cell at once");
            Frame(0.6);
            Assert.AreEqual(3, Moves, "not walking there yet: again");
        }

        [Test]
        public void ShiftClick_Turns_AndDoesNotWalk()
        {
            Press(_keyboard.leftShiftKey);
            Press(_mouse.leftButton);
            (_x, _y) = (155, 200);
            Frame();
            InputSystem.Update();
            Frame(1);
            Assert.AreEqual((0, 1), (Moves, _rig.Client.SentCount(PacketIds.CHANGE_DIRECTION)));
            Release(_keyboard.leftShiftKey);
            InputSystem.Update();
            Frame(1);
            Assert.AreEqual(0, Moves, "letting shift go does not start a walk");
        }

        [Test]
        public void Insert_TogglesSitting()
        {
            Press(_keyboard.insertKey);
            Frame();
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.REQUEST_ACT));
            InputSystem.Update();
            Frame();
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.REQUEST_ACT), "once per press");
        }

        // SPEC-0024 FR-16: a tecla de sentar é a do KeyBindings; a antiga deixa de agir.
        [Test]
        public void Sit_RemappedKey_ReplacesInsert()
        {
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Sit, new KeyChord(Key.Semicolon, alt: true)));

            Press(_keyboard.insertKey);
            Frame();
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.REQUEST_ACT), "a antiga não senta");
            Release(_keyboard.insertKey);
            InputSystem.Update();

            Press(_keyboard.leftAltKey);
            InputSystem.Update();
            Press(_keyboard.semicolonKey);
            Frame();
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.REQUEST_ACT), "a nova senta");
        }

        [Test]
        public void WithoutFocus_NothingIsSent()
        {
            _input.InputEnabled = false;
            Press(_mouse.leftButton);
            Press(_keyboard.insertKey);
            Frame();
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [Test]
        public void AClickBesideTheMap_SendsNothing()
        {
            _over = false;
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            _over = true;
            Frame(1);
            Assert.AreEqual(0, Moves, "nor when the held button comes back over the ground");
        }

        [Test]
        public void ARefusedClick_SendsNothing()
        {
            _rig.Grid.Wall = (x, y) => x == 155;
            Press(_mouse.leftButton);
            Frame();
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // FR-11 as the owner corrected it (2026-11-22): a walkable cell is marked, over another the mouse cursor says it.
        [Test]
        public void TheCursor_MarksWalkableCells_AndTheMouseSaysTheOthers()
        {
            const int n = 200;
            var map = ScriptableObject.CreateInstance<MapData>();
            map.Assign("flat", n, n * 2, 0.5f, Vector2.zero, 1f, false, new float[n * n * 2 * 4], new byte[n * n * 2], new byte[n * n * 2], new byte[n * n * 2]);
            var cursor = _go.AddComponent<CellCursor>();
            cursor.Map = map;
            _input.Cursor = cursor;
            var mouse = _go.AddComponent<MouseCursor>();
            _input.Mouse = mouse;
            _rig.Grid.Wall = (x, y) => x == 156;
            Frame();
            Assert.AreEqual((true, 155, 200, MouseCursorKind.Default), (cursor.Visible, cursor.CellX, cursor.CellY, mouse.Kind));
            _x = 156;
            Frame();
            Assert.AreEqual((false, MouseCursorKind.NoWalk), (cursor.Visible, mouse.Kind), "a wall");
            (_x, _y) = (150, 230);
            Frame();
            Assert.AreEqual((true, MouseCursorKind.Default), (cursor.Visible, mouse.Kind), "walkable, though too far for one walk");
            _x = 156;
            Frame();
            _over = false;
            Frame();
            Assert.AreEqual((false, MouseCursorKind.Default), (cursor.Visible, mouse.Kind), "over no cell");
            (_x, _over) = (156, true);
            Frame();
            _input.InputEnabled = false;
            Frame();
            Assert.AreEqual((false, MouseCursorKind.Default), (cursor.Visible, mouse.Kind), "typing");
            Object.DestroyImmediate(map);
        }

        [Test, Category("NeedsData")]
        public void TheMouseCursor_PlaysTheClientsCursors()
        {
            var animation = AssetDatabase.LoadAssetAtPath<SpriteAnimation>("Assets/Art/Imported/sprite/cursors.asset");
            if (animation == null) Assert.Ignore("no converted cursors");
            var mouse = _go.AddComponent<MouseCursor>();
            mouse.Animation = animation;
            var shown = new System.Collections.Generic.List<(Texture2D texture, Vector2 hotspot, CursorMode mode)>();
            mouse.Apply = (texture, hotspot, mode) => shown.Add((texture, hotspot, mode));
            mouse.Step(10.0);
            mouse.Step(10.01);
            Assert.AreEqual(1, shown.Count, "only when the frame changes");
            Assert.AreEqual((32, 32, Vector2.zero, CursorMode.Auto), (shown[0].texture.width, shown[0].texture.height, shown[0].hotspot, shown[0].mode), "todo cursor é de hardware, de 32 x 32 (SPEC-0021 FR-1)");
            int opaque = 0;
            foreach (var p in shown[0].texture.GetPixels32()) if (p.a > 0) opaque++;
            Assert.Greater(opaque, 100);
            for (double t = 10.0; t < 11.0; t += 0.01) mouse.Step(t);
            Assert.AreEqual(10, shown.Count, "100 ms each, half the ACT's speed");
            shown.RemoveRange(1, shown.Count - 1);

            mouse.Kind = MouseCursorKind.NoWalk;
            for (double t = 20.0; t < 22.2; t += 0.01) mouse.Step(t);
            Assert.AreEqual((32, 32, new Vector2(10f, 4f), CursorMode.Auto), (shown[1].texture.width, shown[1].texture.height, shown[1].hotspot, shown[1].mode), "the arrow's tip stays where it was");
            int distinct = new System.Collections.Generic.HashSet<Texture2D>(shown.ConvertAll(s => s.texture)).Count;
            Assert.AreEqual(1 + 22, distinct, "22 frames in 2.2 s");
            mouse.Apply = (_, _, _) => { };
        }

        [Test]
        public void TheCursor_LiesOnTheCellsSlope()
        {
            var map = ScriptableObject.CreateInstance<MapData>();
            map.Assign("slope", 2, 2, 0.5f, new Vector2(10f, 20f), -1f, false, new[] { 0f, 1f, 2f, 3f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f },
                       new byte[4], new byte[4], new byte[4]);
            var cursor = _go.AddComponent<CellCursor>();
            cursor.Map = map;
            cursor.Show(0, 0);
            var v = cursor.Mesh.vertices;
            Assert.AreEqual(new Vector3(10f, 0.01f, 20f), v[0]);
            Assert.AreEqual(new Vector3(10.5f, 1.01f, 20f), v[1]);
            Assert.AreEqual(new Vector3(10f, 2.01f, 19.5f), v[2]);
            Assert.AreEqual(new Vector3(10.5f, 3.01f, 19.5f), v[3]);
            var t = cursor.Mesh.triangles;
            for (int i = 0; i < 6; i += 3)
                Assert.Greater(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).y, 0f, "both triangles face up");
            cursor.Show(5, 5);
            Assert.IsFalse(cursor.Visible, "outside the map");
            Object.DestroyImmediate(map);
        }

        // ---- SPEC-0011 T7.2 (FR-2, FR-8, FR-10; PLAN-0011 4.10): monsters, players, NPCs and items under the pointer ----

        const uint MonsterA = 0x068EB5EC, PlayerId = 2000003, NpcId = 110000123, ItemA = 9001;
        const byte Single = 0, Continuous = 7;

        uint OwnId => _rig.Flow.Context.AccountId;
        int Attacks => _rig.Client.SentCount(PacketIds.REQUEST_ACT);
        byte LastAttack => _rig.Client.Sent.FindLast(p => p.Bytes[0] == 0x37 && p.Bytes[1] == 0x04).Bytes[6];

        void Monster() => _rig.Client.Deliver(WorldSessionTests.Stand(MonsterA, 151, 200));

        void Click()
        {
            Press(_mouse.leftButton);
            Frame();
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame();
        }

        [Test]
        public void OwnInput_ClickOnAMonster_AttacksOnce_AndNeverWalks()
        {
            Monster();
            _unit = MonsterA;
            Click();
            Assert.AreEqual((1, Single, 0), (Attacks, LastAttack, Moves));
            Frame(1);
            Assert.AreEqual((1, 0), (Attacks, Moves));
        }

        [Test]
        public void OwnInput_CtrlClick_AttacksWithoutEnd()
        {
            Monster();
            _unit = MonsterA;
            Press(_keyboard.leftCtrlKey);
            Click();
            Assert.AreEqual((1, Continuous, 0), (Attacks, LastAttack, Moves));
        }

        [Test]
        public void OwnInput_Hold300_AttacksWithoutEnd_ReleaseDoesNotStop()
        {
            Monster();
            _unit = MonsterA;
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            Frame(0.2);
            Assert.AreEqual((1, Single), (Attacks, LastAttack), "200 ms: still the single attack");
            Frame(0.11);
            Assert.AreEqual((2, Continuous), (Attacks, LastAttack), "300 ms held: continuous");
            Frame(1);
            Assert.AreEqual(2, Attacks, "once");
            _unit = 0;
            Frame(1);
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame(1);
            Assert.AreEqual((0, 0), (Moves, _rig.Client.SentCount(PacketIds.STOP_ATTACK)), "a hold that began on a monster never walks; letting go does not stop");
            Assert.IsTrue(_rig.Session.Combat.Continuous);
        }

        // ---- Phase 12 (owner, 2026-11-24): holding the button on a monster, as it is played ----

        void Blow(uint target) =>
            _rig.Client.Deliver(new Uninarok.Networking.Packets.In.Map.DAMAGE(WorldSessionTests.Hex(WorldSessionTests.Le(OwnId) + WorldSessionTests.Le(target)
                + WorldSessionTests.Le(_rig.Clock.Now) + WorldSessionTests.Le(500u) + WorldSessionTests.Le(300u) + WorldSessionTests.Le(10u) + "00"
                + WorldSessionTests.Le16(1) + "00" + WorldSessionTests.Le(0u))));

        // FR-2, D38: in range the single blow comes back before HoldAttackMs and ends the single attack; the hold still turns it
        // into a continuous one.
        [Test]
        public void OwnInput_Hold_InRange_BlowBeforeHoldAttackMs_StillContinuous()
        {
            Monster();
            _unit = MonsterA;
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            Assert.AreEqual((1, Single), (Attacks, LastAttack));
            Frame(0.1);
            Blow(MonsterA);
            Assert.AreEqual(CombatState.Idle, _rig.Session.Combat.State, "the single blow ended the single attack");
            Frame(0.1);
            Assert.AreEqual(1, Attacks, "200 ms: not yet");
            Frame(0.11);
            Assert.AreEqual((2, Continuous), (Attacks, LastAttack), "300 ms held: continuous");
            Assert.AreEqual((CombatState.Attacking, MonsterA, true), (_rig.Session.Combat.State, _rig.Session.Combat.TargetId, _rig.Session.Combat.Continuous));
            Blow(MonsterA);
            Frame(1);
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame(1);
            Assert.AreEqual((2, 0, 0), (Attacks, Moves, _rig.Client.SentCount(PacketIds.STOP_ATTACK)), "once; letting go does not stop");
            Assert.AreEqual((CombatState.Attacking, true), (_rig.Session.Combat.State, _rig.Session.Combat.Continuous));
        }

        // FR-2, FR-3: a monster 8 cells away; the approach is under way when the hold reaches HoldAttackMs.
        [Test]
        public void OwnInput_Hold_Approaching_BecomesContinuous()
        {
            _rig.Client.Deliver(WorldSessionTests.Stand(MonsterA, 158, 200));
            _unit = MonsterA;
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            Assert.AreEqual((0, CombatState.Approaching), (Attacks, _rig.Session.Combat.State));
            Frame(0.31);
            Assert.AreEqual((CombatState.Approaching, MonsterA, true), (_rig.Session.Combat.State, _rig.Session.Combat.TargetId, _rig.Session.Combat.Continuous));
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame(1);
            Assert.IsTrue(_rig.Session.Combat.Continuous, "letting go does not stop");
        }

        // D38: something else during the hold (here: sitting) is not undone by the hold.
        [Test]
        public void OwnInput_Hold_SitDuringHold_DoesNotAttackAgain()
        {
            Monster();
            _unit = MonsterA;
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            Frame(0.1);
            Blow(MonsterA);
            _rig.Session.Combat.Cancel();
            Frame(0.3);
            Assert.AreEqual(1, Attacks, "a cancelled attack is not started again by the hold");
        }

        [Test]
        public void OwnInput_ShiftOnAMonster_Turns()
        {
            Monster();
            _unit = MonsterA;
            Press(_keyboard.leftShiftKey);
            Click();
            Assert.AreEqual((0, 0, 1), (Attacks, Moves, _rig.Client.SentCount(PacketIds.CHANGE_DIRECTION)));
        }

        [Test]
        public void OwnInput_Item_PicksUp()
        {
            _rig.Model.AddItem(ItemA, 501, true, 151, 200, 6, 6, 1);
            _unit = ItemA;
            Click();
            Assert.AreEqual((1, 0), (_rig.Client.SentCount(PacketIds.PICKUP_ITEM), Moves));
        }

        [Test]
        public void OwnInput_GroundWhileAttacking_StopsThenWalks()
        {
            Monster();
            _unit = MonsterA;
            Press(_keyboard.leftCtrlKey);
            Click();
            Release(_keyboard.leftCtrlKey);
            InputSystem.Update();
            _unit = 0;
            Click();
            var sent = _rig.Client.Sent;
            Assert.AreEqual(PacketIds.STOP_ATTACK, (ushort)(sent[sent.Count - 2].Bytes[0] | sent[sent.Count - 2].Bytes[1] << 8));
            Assert.AreEqual(1, Moves);
            Assert.AreEqual(CombatState.Idle, _rig.Session.Combat.State);
        }

        [Test]
        public void OwnInput_Dead_SendsNothing()
        {
            Monster();
            _rig.Client.Deliver(WorldSessionTests.VanishPacket(OwnId, 1));
            _unit = MonsterA;
            Click();
            _unit = 0;
            Click();
            Press(_keyboard.insertKey);
            Frame();
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [Test]
        public void OwnInput_OverAMonster_AttackCursorAndNoCell()
        {
            const int n = 200;
            var map = ScriptableObject.CreateInstance<MapData>();
            map.Assign("flat", n, n * 2, 0.5f, Vector2.zero, 1f, false, new float[n * n * 2 * 4], new byte[n * n * 2], new byte[n * n * 2], new byte[n * n * 2]);
            var cursor = _go.AddComponent<CellCursor>();
            cursor.Map = map;
            _input.Cursor = cursor;
            var mouse = _go.AddComponent<MouseCursor>();
            _input.Mouse = mouse;
            Monster();
            _rig.Client.Deliver(WorldSessionTests.Stand(PlayerId, 155, 201, type: 0, gid: 150001, job: 0));
            _unit = MonsterA;
            Frame();
            Assert.AreEqual((false, MouseCursorKind.Attack), (cursor.Visible, mouse.Kind), "a monster");
            _unit = PlayerId;
            Frame();
            Assert.AreEqual((true, MouseCursorKind.Default), (cursor.Visible, mouse.Kind), "a player: as the ground");
            _unit = 0;
            Frame();
            Assert.AreEqual((true, MouseCursorKind.Default), (cursor.Visible, mouse.Kind), "the ground");
            Object.DestroyImmediate(map);
        }

        // ---- SPEC-0021 T2.6 (FR-5, FR-6, FR-16; PLAN-0021 4.4): o aperto sobre cada tipo de alvo ----

        const uint MonsterB = MonsterA + 1, PortalId = 110000124;

        List<uint> NpcPresses()
        {
            var pressed = new List<uint>();
            _input.NpcPressed += pressed.Add;
            return pressed;
        }

        void Npc() => _rig.Client.Deliver(WorldSessionTests.Stand(NpcId, 155, 201, type: 6, job: 100));

        int PickUps => _rig.Client.SentCount(PacketIds.PICKUP_ITEM);

        [Test]
        public void OwnInput_PressNpc_RaisesNpcPressed_NoWalk()
        {
            var pressed = NpcPresses();
            Npc();
            (_unit, _y) = (NpcId, 201);
            Press(_mouse.leftButton);
            Frame();
            CollectionAssert.AreEqual(new[] { NpcId }, pressed);
            Assert.AreEqual((0, NpcId), (Moves, _input.HoverTarget));
            InputSystem.Update();
            (_unit, _x) = (0u, 156);
            Frame(0.6);
            Assert.AreEqual((0, 0u), (Moves, _input.HoverTarget), "segurar e arrastar não anda");
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame(1);
            Assert.AreEqual((1, 0), (pressed.Count, Moves), "um pedido por aperto");
        }

        [Test]
        public void OwnInput_PressItem_HoldDrag_NoWalk()
        {
            _rig.Model.AddItem(ItemA, 501, true, 151, 200, 6, 6, 1);
            (_unit, _x) = (ItemA, 151);
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            (_unit, _x) = (0u, 156);
            Frame(0.6);
            _x = 157;
            Frame(0.6);
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame(1);
            Assert.AreEqual((1, 0), (PickUps, Moves));
        }

        [Test]
        public void OwnInput_PressMonster_Hold_SameTarget()
        {
            Monster();
            _rig.Client.Deliver(WorldSessionTests.Stand(MonsterB, 151, 201));
            _unit = MonsterA;
            Press(_mouse.leftButton);
            Frame();
            InputSystem.Update();
            (_unit, _y) = (MonsterB, 201);
            Frame(0.2);
            _unit = 0;
            Frame(0.11);
            Assert.AreEqual((2, Continuous, 0), (Attacks, LastAttack, Moves));
            Assert.AreEqual((MonsterA, true), (_rig.Session.Combat.TargetId, _rig.Session.Combat.Continuous), "o alvo é o do aperto");
        }

        [Test]
        public void OwnInput_ShiftOverTarget_Turns()
        {
            var pressed = NpcPresses();
            Monster();
            _rig.Model.AddItem(ItemA, 501, true, 150, 201, 6, 6, 1);
            Npc();
            Press(_keyboard.leftShiftKey);
            (_unit, _x, _y) = (MonsterA, 151, 200);
            Click();
            (_unit, _x, _y) = (ItemA, 150, 201);
            Click();
            (_unit, _x, _y) = (NpcId, 155, 201);
            Click();
            Assert.AreEqual(3, _rig.Client.SentCount(PacketIds.CHANGE_DIRECTION));
            Assert.AreEqual((0, 0, 0, 0), (Attacks, PickUps, pressed.Count, Moves));
        }

        [Test]
        public void OwnInput_PressPlayerOrPortal_Walks()
        {
            var pressed = NpcPresses();
            _rig.Client.Deliver(WorldSessionTests.Stand(PlayerId, 155, 200, type: 0, gid: 150001, job: 0));
            _rig.Client.Deliver(WorldSessionTests.Stand(PortalId, 155, 201, type: 6, job: 45));
            _unit = PlayerId;
            Press(_mouse.leftButton);
            Frame();
            Assert.AreEqual(1, Moves, "jogador");
            InputSystem.Update();
            (_unit, _x) = (0u, 156);
            Frame();
            Assert.AreEqual(2, Moves, "segurar segue como no chão");
            Release(_mouse.leftButton);
            InputSystem.Update();
            Frame();
            (_unit, _x, _y) = (PortalId, 155, 201);
            Click();
            Assert.AreEqual((3, 0, 0), (Moves, Attacks, pressed.Count), "portal");
        }

        // FR-5: o próprio personagem não bloqueia o clique, mas é alvo para o nome.
        [Test]
        public void OwnInput_PressOwn_WalksAndHovers()
        {
            _unit = OwnId;
            Click();
            Assert.AreEqual((1, OwnId), (Moves, _input.HoverTarget));
        }

        [Test]
        public void OwnInput_Dead_KeepsHoverTarget()
        {
            Monster();
            _rig.Client.Deliver(WorldSessionTests.VanishPacket(OwnId, 1));
            _unit = MonsterA;
            Frame();
            Assert.AreEqual(MonsterA, _input.HoverTarget);
            _input.InputEnabled = false;
            Frame();
            Assert.AreEqual(0u, _input.HoverTarget, "digitando não há alvo");
        }

        // ---- SPEC-0021 T3.3 (FR-1, FR-2, FR-12; PLAN-0021 4.5): o cursor do mouse ----

        const uint PetId = 2000100, HomunculusId = 2000101;

        // Um mapa plano de células andáveis, menos a coluna x = 156, com os dois cursores ligados ao OwnInput.
        (MouseCursor mouse, CellCursor cell, MapData map) Cursors()
        {
            const int n = 200;
            var map = ScriptableObject.CreateInstance<MapData>();
            map.Assign("flat", n, n * 2, 0.5f, Vector2.zero, 1f, false, new float[n * n * 2 * 4], new byte[n * n * 2], new byte[n * n * 2], new byte[n * n * 2]);
            var cell = _go.AddComponent<CellCursor>();
            cell.Map = map;
            _input.Cursor = cell;
            var mouse = _go.AddComponent<MouseCursor>();
            _input.Mouse = mouse;
            _rig.Grid.Wall = (x, y) => x == 156;
            return (mouse, cell, map);
        }

        // Um alvo de cada tipo do modelo (jogador, NPC, portal, monstro, item, pet e companheiro).
        void EveryTarget()
        {
            Monster();
            Npc();
            _rig.Model.AddItem(ItemA, 501, true, 150, 201, 6, 6, 1);
            _rig.Client.Deliver(WorldSessionTests.Stand(PlayerId, 155, 201, type: 0, gid: 150001, job: 0));
            _rig.Client.Deliver(WorldSessionTests.Stand(PortalId, 155, 202, type: 6, job: 45));
            _rig.Client.Deliver(WorldSessionTests.Stand(PetId, 154, 201, type: 7, job: 1002));
            _rig.Client.Deliver(WorldSessionTests.Stand(HomunculusId, 154, 202, type: 8, job: 6001));
        }

        [Test]
        public void OwnInput_CursorPerTarget()
        {
            var (mouse, cell, map) = Cursors();
            EveryTarget();
            foreach (var (unit, cursor, marked, what) in new[]
            {
                (MonsterA, MouseCursorKind.Attack, false, "monstro"),
                (NpcId, MouseCursorKind.Talk, false, "NPC"),
                (ItemA, MouseCursorKind.Pick, false, "item"),
                (PortalId, MouseCursorKind.Door, true, "portal"),
                (PlayerId, MouseCursorKind.Default, true, "jogador"),
                (OwnId, MouseCursorKind.Default, true, "próprio"),
                (PetId, MouseCursorKind.Default, true, "pet"),
                (HomunculusId, MouseCursorKind.Default, true, "companheiro"),
                (0u, MouseCursorKind.Default, true, "chão"),
            })
            {
                _unit = unit;
                Frame();
                Assert.AreEqual((cursor, (int)cursor, marked), (mouse.Kind, mouse.ActiveAction, cell.Visible), what);
            }

            // Numa célula não andável: o alvo mantém o cursor dele e não há marca.
            _x = 156;
            _unit = MonsterA;
            Frame();
            Assert.AreEqual((MouseCursorKind.Attack, false), (mouse.Kind, cell.Visible), "monstro em parede");
            _unit = PlayerId;
            Frame();
            Assert.AreEqual((MouseCursorKind.NoWalk, false), (mouse.Kind, cell.Visible), "jogador em parede");

            // FR-12: o aperto sobre o item toca o Pick, que segue depois de o ponteiro sair de cima.
            (_unit, _x, _y) = (ItemA, 150, 201);
            Click();
            (_unit, _x, _y) = (0u, 155, 200);
            Frame();
            Assert.AreEqual((MouseCursorKind.Default, (int)MouseCursorKind.Pick), (mouse.Kind, mouse.ActiveAction), "PlayOnce");

            // Morto, o cursor segue o alvo e a célula não é marcada.
            _rig.Client.Deliver(WorldSessionTests.VanishPacket(OwnId, 1));
            _unit = NpcId;
            Frame();
            Assert.AreEqual((MouseCursorKind.Talk, false), (mouse.Kind, cell.Visible), "morto");
            Object.DestroyImmediate(map);
        }

        // A tabela de precedência do PLAN-0021 4.5, linha a linha.
        [Test]
        public void OwnInput_Cursor_RotateOverUiSkillPrecedence()
        {
            const int Skill = 5, TargetAction = 10;
            var (mouse, cell, map) = Cursors();
            bool rotating = false, overUi = false;
            _input.CameraRotating = () => rotating;
            _input.Blocked = _ => overUi;
            _input.SkillUse = () => _rig.Session.SkillUse;
            _input.SkillCursor = new SkillCursor(mouse, cell, null, null, TargetAction, -1);
            EveryTarget();

            void Expect(MouseCursorKind kind, string what)
            {
                Frame();
                Assert.AreEqual((int)kind, mouse.ActiveAction, what);
            }

            // 7, 6, 5: resto (com ou sem o botão apertado), célula não andável, alvo.
            _unit = PlayerId;
            Expect(MouseCursorKind.Default, "7: jogador");
            (_unit, _over) = (0u, false);
            Expect(MouseCursorKind.Default, "7: sem célula");
            _over = true;
            Press(_mouse.leftButton);
            Expect(MouseCursorKind.Default, "7: apertado no chão não muda o cursor");
            InputSystem.Update();
            Expect(MouseCursorKind.Default, "7: segurando");
            _x = 156;
            Expect(MouseCursorKind.NoWalk, "6: segurando sobre célula não andável");
            _unit = MonsterA;
            Expect(MouseCursorKind.Attack, "5 vence 6");
            Release(_mouse.leftButton);
            InputSystem.Update();
            _x = 155;

            // 4: o PlayOnce cobre o alvo e o chão.
            (_unit, _x, _y) = (ItemA, 150, 201);
            Click();
            (_unit, _x, _y) = (MonsterA, 155, 200);
            Expect(MouseCursorKind.Pick, "4 vence 5");

            // 3: a skill armada cobre o PlayOnce.
            _rig.Session.Skills.Upsert(new OwnSkill(Skill, 1, 1, 9, 1, false));
            Assert.AreEqual(SkillUseResult.Armed, _rig.Session.SkillUse.Choose(Skill));
            Frame();
            Assert.AreEqual(TargetAction, mouse.ActiveAction, "3 vence 4 e 5");

            // 2: sobre a interface ou fora da janela, o normal, mesmo com skill armada.
            overUi = true;
            (_unit, _over) = (0u, false);
            Expect(MouseCursorKind.Default, "2: sobre a interface");
            Assert.AreEqual((true, MouseCursorKind.Default), (mouse.OverUi, mouse.Kind));
            overUi = false;
            Frame();
            Assert.AreEqual((false, TargetAction), (mouse.OverUi, mouse.ActiveAction), "saiu da interface");
            Set(_mouse.position, new Vector2(-10f, -10f));
            Expect(MouseCursorKind.Default, "2: fora da janela");
            Assert.IsTrue(mouse.OverUi);

            // 1: a rotação vence tudo, e acaba com o arrasto.
            rotating = true;
            Expect(MouseCursorKind.Rotate, "1: girando, fora da janela e com skill");
            _rig.Session.SkillUse.Cancel();
            Set(_mouse.position, new Vector2(10f, 10f));
            (_unit, _over) = (MonsterA, true);
            Expect(MouseCursorKind.Rotate, "1 vence o alvo");
            rotating = false;
            Expect(MouseCursorKind.Pick, "soltou: volta o que valia");

            // Os frames que não enviam nada também decidem o cursor.
            _input.InputEnabled = false;
            (_unit, _over, overUi) = (0u, false, true);
            Frame();
            Assert.AreEqual((true, MouseCursorKind.Default), (mouse.OverUi, mouse.Kind), "digitando, sobre a interface");
            (overUi, rotating) = (false, true);
            Frame();
            Assert.AreEqual((false, MouseCursorKind.Rotate), (mouse.OverUi, mouse.Kind), "digitando e girando");
            rotating = false;
            Frame();
            Assert.AreEqual(MouseCursorKind.Default, mouse.Kind, "a rotação não fica");
            _input.InputEnabled = true;
            _rig.Client.Deliver(WorldSessionTests.VanishPacket(OwnId, 1));
            overUi = true;
            Frame();
            Assert.AreEqual((true, MouseCursorKind.Default), (mouse.OverUi, mouse.Kind), "morto, sobre a interface");
            Object.DestroyImmediate(map);
        }

        // FR-4, FR-6: o modo da mira segue a skill armada.
        [Test]
        public void OwnInput_ModeOf_FollowsTheArmedSkill()
        {
            const int Offensive = 5, Support = 28, Ground = 18;
            const int InfAttack = 1, InfGround = 2, InfSupport = 16;
            var skills = _rig.Session.Skills;
            var use = _rig.Session.SkillUse;
            skills.Upsert(new OwnSkill(Offensive, 1, 1, 9, InfAttack, false));
            skills.Upsert(new OwnSkill(Support, 1, 1, 9, InfSupport, false));
            skills.Upsert(new OwnSkill(Ground, 1, 1, 9, InfGround, false));
            Assert.AreEqual(AimMode.Walk, OwnInput.ModeOf(use, skills), "nada armado");
            foreach (var (id, mode) in new[] { (Offensive, AimMode.Offensive), (Support, AimMode.Support), (Ground, AimMode.GroundSkill) })
            {
                Assert.AreEqual(SkillUseResult.Armed, use.Choose(id));
                Assert.AreEqual(mode, OwnInput.ModeOf(use, skills));
                use.Cancel();
            }
        }

        // ---- SPEC-0022 T4.1 (FR-36; PLAN-0022 4.11): clique direito sem arrasto em outro jogador. Escritos antes do código. ----

        // O evento ainda não existe: assinado por nome.
        List<(uint Unit, Vector2 Pointer)> PlayerMenus()
        {
            var requests = new List<(uint, Vector2)>();
            var info = typeof(OwnInput).GetEvent("PlayerContextRequested");
            Assert.IsNotNull(info, "OwnInput sem o evento PlayerContextRequested");
            info.AddEventHandler(_input, new System.Action<uint, Vector2>((unit, pointer) => requests.Add((unit, pointer))));
            return requests;
        }

        static readonly Vector2 ClickAt = new Vector2(100f, 100f);

        void Player(uint unit = PlayerId) => _rig.Client.Deliver(WorldSessionTests.Stand(unit, 155, 201, type: 0, gid: 150001, job: 0));

        void RightPress(Vector2 at)
        {
            Set(_mouse.position, at);
            Press(_mouse.rightButton);
            Frame();
        }

        void Drag(Vector2 to)
        {
            Set(_mouse.position, to);
            Frame();
        }

        void RightRelease()
        {
            Release(_mouse.rightButton);
            Frame();
        }

        void RightClick()
        {
            RightPress(ClickAt);
            RightRelease();
        }

        [Test]
        public void OwnInput_RightClickOnAPlayer_AsksForTheMenu_OnRelease()
        {
            var menus = PlayerMenus();
            Player();
            _unit = PlayerId;

            RightPress(ClickAt);
            Assert.AreEqual(0, menus.Count, "só na soltura");
            // Até 4 px ainda é clique, e o alvo é o do aperto.
            _unit = 0;
            Drag(ClickAt + new Vector2(3f, 0f));
            RightRelease();

            CollectionAssert.AreEqual(new[] { (PlayerId, ClickAt + new Vector2(3f, 0f)) }, menus);
            Assert.AreEqual(0, _rig.Client.Sent.Count, "nada é enviado");
        }

        [Test]
        public void OwnInput_RightDrag_AndGoingAndComingBack_AskForNothing()
        {
            var menus = PlayerMenus();
            Player();
            _unit = PlayerId;

            RightPress(ClickAt);
            Drag(ClickAt + new Vector2(20f, 0f));
            RightRelease();
            Assert.AreEqual(0, menus.Count, "arrasto");

            RightPress(ClickAt);
            Drag(ClickAt + new Vector2(20f, 0f));
            Drag(ClickAt);
            RightRelease();
            Assert.AreEqual(0, menus.Count, "ir e voltar: a câmera girou");

            RightClick();
            Assert.AreEqual(1, menus.Count, "o clique seguinte vale");
        }

        [Test]
        public void OwnInput_RightClick_PressedOrReleasedOverTheInterface_AsksForNothing()
        {
            var menus = PlayerMenus();
            bool overUi = false;
            _input.Blocked = _ => overUi;
            Player();
            _unit = PlayerId;

            overUi = true;
            RightPress(ClickAt);
            overUi = false;
            RightRelease();
            Assert.AreEqual(0, menus.Count, "aperto sobre a interface");

            RightPress(ClickAt);
            overUi = true;
            RightRelease();
            Assert.AreEqual(0, menus.Count, "soltura sobre a interface");
        }

        [Test]
        public void OwnInput_RightClick_WithAnArmedSkillOrWithTheInputOff_AsksForNothing()
        {
            var menus = PlayerMenus();
            Player();
            _unit = PlayerId;
            _input.SkillUse = () => _rig.Session.SkillUse;
            _rig.Session.Skills.Upsert(new OwnSkill(5, 1, 1, 9, 1, false));
            Assert.AreEqual(SkillUseResult.Armed, _rig.Session.SkillUse.Choose(5));

            RightClick();
            Assert.AreEqual(SkillUseState.Idle, _rig.Session.SkillUse.State, "o botão direito só desarma");
            Assert.AreEqual(0, menus.Count, "skill armada no aperto");

            _input.InputEnabled = false;
            RightClick();
            Assert.AreEqual(0, menus.Count, "digitando na linha de outra coisa");
        }

        [Test]
        public void OwnInput_RightClick_OnAnythingButAnotherPlayer_AsksForNothing()
        {
            var menus = PlayerMenus();
            EveryTarget();

            foreach (uint unit in new[] { OwnId, PetId, HomunculusId, NpcId, PortalId, MonsterA, ItemA, 0u })
            {
                _unit = unit;
                RightClick();
                Assert.AreEqual(0, menus.Count, "alvo " + unit);
            }

            // Apertado fora do jogador e solto sobre ele: o alvo é o do aperto.
            _unit = 0;
            RightPress(ClickAt);
            _unit = PlayerId;
            RightRelease();
            Assert.AreEqual(0, menus.Count);
        }

        [Test]
        public void OwnInput_RightClickOnAPlayer_SittingInARoomOrDead_StillAsksForTheMenu()
        {
            var menus = PlayerMenus();
            Player();
            _unit = PlayerId;

            _rig.Client.Deliver(WorldSessionTests.Act(OwnId, 2));
            RightClick();
            Assert.AreEqual(1, menus.Count, "sentado");

            _rig.Session.Own.SetLock(ActionLock.ChatRoom, true);
            RightClick();
            Assert.AreEqual(2, menus.Count, "em sala");
            _rig.Session.Own.SetLock(ActionLock.ChatRoom, false);

            _rig.Client.Deliver(WorldSessionTests.VanishPacket(OwnId, 1));
            RightClick();
            Assert.AreEqual(3, menus.Count, "morto");
        }
    }
}
