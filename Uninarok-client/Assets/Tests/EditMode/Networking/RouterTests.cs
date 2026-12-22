using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Core.Framing;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Login;

namespace Uninarok.Networking.Tests
{
    // SPEC-0001 FR-4, FR-19; plan 4.6. LOGIN_SERVER_NOTICE (0x0081, 3 bytes, one field) is the probe packet.
    //
    // Plan 4.6 said the generator also runs on the test assembly; in Unity it does not: an analyzer applies to the
    // assemblies at or below its folder, so GeneratedPacketRouter exists only in Uninarok.Networking. These tests use it from there.
    public class RouterTests
    {
        private PacketDispatcher _dispatcher;
        private GeneratedPacketRouter _router;
        private readonly List<byte> _noticeCodes = new List<byte>();
        private readonly List<(ushort Id, PacketFormatException Error)> _decodeErrors = new List<(ushort, PacketFormatException)>();
        private readonly List<Exception> _handlerErrors = new List<Exception>();

        [SetUp]
        public void SetUp()
        {
            _noticeCodes.Clear();
            _decodeErrors.Clear();
            _handlerErrors.Clear();
            _dispatcher = new PacketDispatcher(e => _handlerErrors.Add(e));
            _router = new GeneratedPacketRouter(_dispatcher, (id, e) => _decodeErrors.Add((id, e)));
            _dispatcher.Subscribe<LOGIN_SERVER_NOTICE>((in LOGIN_SERVER_NOTICE p) => _noticeCodes.Add(p.ErrorCode));
        }

        [Test]
        public void ValidPacket_IsDecoded_AndDispatched()
        {
            Assert.IsTrue(_router.Route(PacketIds.LOGIN_SERVER_NOTICE, new byte[] { 8 }));
            CollectionAssert.AreEqual(new byte[] { 8 }, _noticeCodes);
            Assert.AreEqual(0, _decodeErrors.Count);
        }

        [Test]
        public void MalformedPayload_ReportsDecodeErrorOnce_DispatchesNothing_AndNextPacketIsHandled()
        {
            Assert.IsTrue(_router.Route(PacketIds.LOGIN_SERVER_NOTICE, ReadOnlySpan<byte>.Empty));   // one byte is missing
            Assert.AreEqual(1, _decodeErrors.Count);
            Assert.AreEqual(PacketIds.LOGIN_SERVER_NOTICE, _decodeErrors[0].Id);
            Assert.AreEqual(0, _noticeCodes.Count, "handlers never see a half-built struct");

            Assert.IsTrue(_router.Route(PacketIds.LOGIN_SERVER_NOTICE, new byte[] { 1 }));
            CollectionAssert.AreEqual(new byte[] { 1 }, _noticeCodes);
            Assert.AreEqual(1, _decodeErrors.Count, "still exactly one decode error");
        }

        // SPEC-0022 FR-26: lista de membros com sobra é recusada no roteador, sem exceção para fora.
        [Test]
        public void ROOM_JOINED_WithInconsistentLength_IsReportedAsDecodeError()
        {
            Assert.DoesNotThrow(() => _router.Route(PacketIds.ROOM_JOINED, new byte[4 + 28 + 1]));
            Assert.AreEqual(1, _decodeErrors.Count);
            Assert.AreEqual(PacketIds.ROOM_JOINED, _decodeErrors[0].Id);
        }

        [Test]
        public void UnhandledId_ReturnsFalse_WithoutAnyError()
        {
            Assert.IsFalse(_router.Route(0x099B, new byte[] { 1, 2, 3 }));
            Assert.AreEqual(0, _decodeErrors.Count);
            Assert.AreEqual(0, _handlerErrors.Count);
        }

        [Test]
        public void ThrowingHandler_IsIsolatedByTheDispatcher_NotReportedAsDecodeError()
        {
            _dispatcher.Subscribe<LOGIN_SERVER_NOTICE>((in LOGIN_SERVER_NOTICE p) => throw new InvalidOperationException("boom"));
            Assert.IsTrue(_router.Route(PacketIds.LOGIN_SERVER_NOTICE, new byte[] { 3 }));
            Assert.AreEqual(1, _handlerErrors.Count);
            Assert.AreEqual(0, _decodeErrors.Count);
            CollectionAssert.AreEqual(new byte[] { 3 }, _noticeCodes, "the handler before the throwing one still ran");
        }

        [Test]
        public void HandledIds_AreSortedAscending_AndContainTheProbe()
        {
            var ids = GeneratedPacketRouter.HandledIds.ToArray();
            CollectionAssert.IsOrdered(ids);
            CollectionAssert.Contains(ids, PacketIds.LOGIN_SERVER_NOTICE);
            CollectionAssert.AllItemsAreUnique(ids);
        }

        [Test]
        public void EveryIncomingPacketInScope_IsRouted()
        {
            ushort[] expected =
            {
                PacketIds.LOGIN_REFUSAL, PacketIds.LOGIN_SERVER_NOTICE, PacketIds.ACCEPT_LOGIN, PacketIds.REFUSE_LOGIN_3,
                PacketIds.CHARACTER_DATA, PacketIds.MAP_ENTER_REQUEST_REFUSED, PacketIds.CHARACTER_CREATION_SUCCESS,
                PacketIds.CHARACTER_CREATION_FAILED, PacketIds.CHARACTER_SLOTS_INFO, PacketIds.PINCODE_LOGINSTATE,
                PacketIds.MAP_ENTER_REQUEST_ACCEPTED,
                PacketIds.MAP_ENTRY_REFUSAL, PacketIds.SERVER_HEARTBEAT_RESPONSE, PacketIds.MAP_ENTRY_ACCEPTANCE,
                PacketIds.AUTHENTICATION_ACCEPTED,
                // SPEC-0010
                PacketIds.UNIT_VANISH, PacketIds.UNIT_MOVE, PacketIds.PLAYER_MOVE, PacketIds.UNIT_STOP_MOVE, PacketIds.UNIT_SLIDE,
                PacketIds.UNIT_MOVE_ENTRY, PacketIds.UNIT_NEW_ENTRY, PacketIds.UNIT_STAND_ENTRY,
                PacketIds.UNIT_DIRECTION, PacketIds.UNIT_LOOK_CHANGE, PacketIds.UNIT_ACT, PacketIds.PARAMETER_CHANGE,
                PacketIds.ITEM_ENTRY, PacketIds.ITEM_FALL_ENTRY, PacketIds.ITEM_DISAPPEAR,
                PacketIds.MAP_CHANGE, PacketIds.MAP_SERVER_CHANGE,
                PacketIds.INVENTORY_LIST_NORMAL, PacketIds.INVENTORY_LIST_EQUIP, PacketIds.ITEM_PICKUP_ACK, PacketIds.DROP_ITEM_ACK,
                // SPEC-0026
                PacketIds.INVENTORY_START, PacketIds.INVENTORY_END,
                PacketIds.INVENTORY_EXPANSION_INFO, PacketIds.OVERWEIGHT_PERCENT_INFO, PacketIds.USE_ITEM_ACK, PacketIds.ITEM_DELETE,
                PacketIds.ITEM_FAVORITE_ACK, PacketIds.EQUIP_ITEM_ACK, PacketIds.UNEQUIP_ITEM_ACK, PacketIds.IDENTIFY_ACK,
                PacketIds.ITEM_SKILL, PacketIds.IDENTIFY_LIST,
                PacketIds.OWN_MESSAGE,
                // SPEC-0022
                PacketIds.UNIT_MESSAGE, PacketIds.BROADCAST, PacketIds.BROADCAST_COLOR, PacketIds.COLOR_MESSAGE,
                PacketIds.SERVICE_MESSAGE, PacketIds.EMOTION, PacketIds.USER_COUNT,
                PacketIds.WHISPER, PacketIds.WHISPER_ACK, PacketIds.WHISPER_IGNORE_ACK, PacketIds.WHISPER_IGNORE_ALL_ACK,
                PacketIds.WHISPER_IGNORE_LIST,
                PacketIds.ROOM_CREATE_ACK, PacketIds.ROOM_ENTRY, PacketIds.ROOM_REMOVE, PacketIds.ROOM_JOIN_REFUSED,
                PacketIds.ROOM_JOINED, PacketIds.ROOM_MEMBER_ENTRY, PacketIds.ROOM_MEMBER_EXIT, PacketIds.ROOM_CHANGE,
                PacketIds.ROOM_ROLE_CHANGE,
                PacketIds.TABLE_MESSAGE, PacketIds.TABLE_MESSAGE_VALUE, PacketIds.TABLE_MESSAGE_SKILL,
                PacketIds.TABLE_MESSAGE_TEXT, PacketIds.TABLE_MESSAGE_TEXT_COLOR, PacketIds.TABLE_MESSAGE_COLOR,
                // SPEC-0011
                PacketIds.DAMAGE, PacketIds.LONG_PARAMETER_CHANGE, PacketIds.EXP_GAIN,
                PacketIds.ATTACK_TOO_FAR, PacketIds.ATTACK_RANGE, PacketIds.ACTION_FAILURE, PacketIds.RESURRECTION,
                // SPEC-0015
                PacketIds.SKILL_LIST, PacketIds.SKILL_ADD, PacketIds.SKILL_UPDATE, PacketIds.SKILL_LEVEL_UP, PacketIds.SKILL_REMOVE,
                PacketIds.SKILL_CAST, PacketIds.SKILL_CAST_CANCEL, PacketIds.SKILL_DAMAGE, PacketIds.SKILL_NO_DAMAGE,
                PacketIds.SKILL_GROUND, PacketIds.SKILL_UNIT_ENTRY, PacketIds.SKILL_UNIT_REMOVE, PacketIds.SKILL_REFUSED,
                PacketIds.SKILL_COOLDOWN, PacketIds.STATUS_CHANGE, PacketIds.UNIT_SNAP, PacketIds.STATUS_CHANGE_END,
                // SPEC-0020
                PacketIds.HOTKEY_LIST,
                PacketIds.UNIT_NAME_ACK, PacketIds.UNIT_NAME_ACK_NPC,
                // SPEC-0023
                PacketIds.PINCODE_MAKESTATE, PacketIds.PINCODE_EDITSTATE, PacketIds.PINCODE_LOGINSTATE3,
                PacketIds.CHARACTER_DELETE_RESERVED, PacketIds.CHARACTER_DELETE_ACCEPTED, PacketIds.CHARACTER_DELETE_CANCELLED,
                PacketIds.REFUSE_LOGIN_R2,
                PacketIds.CHARACTER_SLOT_MOVED,
                PacketIds.CHARACTER_PAGE_DATA,
                // SPEC-0028
                PacketIds.NPC_DIALOG_TEXT, PacketIds.NPC_DIALOG_NEXT, PacketIds.NPC_DIALOG_CLOSE, PacketIds.NPC_DIALOG_MENU,
                PacketIds.NPC_DIALOG_CLEAR, PacketIds.NPC_INPUT_NUMBER, PacketIds.NPC_INPUT_TEXT, PacketIds.NPC_SHOP_SELECT,
                PacketIds.NPC_ILLUSTRATION, PacketIds.STORAGE_COUNT, PacketIds.PROGRESS_BAR, PacketIds.PROGRESS_CANCEL,
                // SPEC-0027
                PacketIds.STATUS_INITIAL, PacketIds.STATUS_UP_ACK, PacketIds.STATUS_COST, PacketIds.STATUS_VALUE,
                PacketIds.ARROW_EQUIP, PacketIds.CONFIG_NOTIFY,
                // SPEC-0031
                PacketIds.PARTY_MEMBER, PacketIds.PARTY_LIST,
                PacketIds.PARTY_CREATE_ACK, PacketIds.PARTY_EXP_OPTION, PacketIds.PARTY_MEMBER_LEFT, PacketIds.PARTY_MESSAGE,
                PacketIds.PARTY_INVITE_ACK, PacketIds.PARTY_INVITE, PacketIds.PARTY_OPTIONS, PacketIds.PARTY_LEADER,
                PacketIds.PARTY_HP, PacketIds.PARTY_MEMBER_JOB_LEVEL, PacketIds.PARTY_MEMBER_DEAD,
                PacketIds.FRIEND_LIST, PacketIds.FRIEND_STATE, PacketIds.FRIEND_REQUEST, PacketIds.FRIEND_REQUEST_RESULT,
                PacketIds.FRIEND_REMOVED,
                // SPEC-0024
                PacketIds.RESTART_ACK, PacketIds.DISCONNECT_ACK,
                // SPEC-0006
                PacketIds.NOTIFY_EFFECT,
            };
            var handled = GeneratedPacketRouter.HandledIds.ToArray();
            CollectionAssert.AreEquivalent(expected, handled);
        }

        [Test]
        public void EveryHandledId_IsKnownToTheHerculesTable()
        {
            foreach (ushort id in GeneratedPacketRouter.HandledIds.ToArray())
                Assert.AreNotEqual(-2, HerculesPacketTable.Instance.GetLength(id), $"0x{id:X4} is routed but absent from the length table");
        }

        [Test]
        public void Constructor_RejectsNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new GeneratedPacketRouter(null, (id, e) => { }));
            Assert.Throws<ArgumentNullException>(() => new GeneratedPacketRouter(_dispatcher, null));
        }

        [Test]
        public void ThroughTheFramer_AKnownButUnhandledPacketIsSkipped_AndTheNextOneIsHandled()
        {
            // 0x0066 is in the Hercules table (3 bytes) but has no decoder: FR-19.
            var framer = new PacketFramer(HerculesPacketTable.Instance, _router);
            framer.Append(Wire.Concat(Wire.Fixed(0x0066, 9), Wire.Fixed(PacketIds.LOGIN_SERVER_NOTICE, 8)));

            Assert.AreEqual(2, framer.Process(10));
            Assert.IsFalse(framer.IsFaulted);
            CollectionAssert.AreEqual(new byte[] { 8 }, _noticeCodes);
        }
    }
}
