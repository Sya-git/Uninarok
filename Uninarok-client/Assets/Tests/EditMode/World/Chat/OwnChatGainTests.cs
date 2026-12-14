using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-15, FR-29 (plano §4.2, §6): as linhas de ganho e falha, o zeny do OwnStatus e a piada, com a conexão
    // simulada e sem cena. Escritos antes do código (T2.1).
    public sealed class OwnChatGainTests
    {
        const int StartZeny = 500;
        const ushort VarZeny = 20;
        const uint ItemOnGround = 9001;

        SkillRig _rig;
        OwnChatKit _chat;

        uint OwnId => _rig.Own;
        List<Uninarok.Networking.Tests.FakeNetworkClient.SentPacket> Sent => _rig.Rig.Client.Sent;

        [SetUp]
        public void SetUp()
        {
            _chat = null; // o NUnit reaproveita a instância do fixture
            _rig = new SkillRig(c => { c.Zeny = StartZeny; return c; }, Bash);
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
            _chat = null;
        }

        OwnChatKit Chat => _chat ??= new OwnChatKit(_rig.Session);

        void Deliver<T>(T packet) where T : struct => _rig.Rig.Client.Deliver(packet);

        // ---- pacotes ----

        // 0x0B41: índice, quantidade, item, identificado, dano, cartas, local, tipo, resultado e o resto zerado.
        void Pickup(uint item, int amount, int result = 0) =>
            Deliver(new ITEM_PICKUP_ACK(Hex(Le16(2) + Le16(amount) + Le(item) + "01" + "00" + new string('0', 32) + "00000000" + "00" +
                                            $"{result:X2}" + new string('0', 72))));

        void Zeny(int packet, long value)
        {
            if (packet == 0x00B0) Deliver(Parameter(VarZeny, (int)value));
            else Deliver(new LONG_PARAMETER_CHANGE(Hex(Le16(VarZeny) + ChatKit.Le64(value))));
        }

        void Exp(int variable, long amount) => Deliver(new EXP_GAIN(Hex(Le(OwnId) + ChatKit.Le64(amount) + Le16(variable) + Le16(0))));

        void Refuse(int skill, int btype, int cause) =>
            Deliver(new SKILL_REFUSED(Hex(Le16(skill) + Le((uint)btype) + Le(0u) + "00" + $"{cause:X2}")));

        // ---- zeny no OwnStatus (T2.9) ----

        List<(long, long)> ZenyChanges()
        {
            var changes = new List<(long, long)>();
            ChatKit.On(_rig.Session.Status, "ZenyChanged", new Action<long, long>((before, after) => changes.Add((before, after))));
            return changes;
        }

        long StatusZeny => Convert.ToInt64(ChatKit.Get(_rig.Session.Status, "Zeny"));

        [TestCase(0x00B0)]
        [TestCase(0x0ACB)]
        public void OwnStatus_ZenyChanged_OnlyWhenAPacketRaisesIt(int packet)
        {
            var changes = ZenyChanges();
            Assert.AreEqual(StartZeny, StatusZeny, "a carga inicial vem do personagem");

            Zeny(packet, 750);
            Zeny(packet, 750);
            Zeny(packet, 100);
            Assert.AreEqual(100L, StatusZeny);
            Zeny(packet, 130);

            CollectionAssert.AreEqual(new[] { ((long)StartZeny, 750L), (100L, 130L) }, changes);
        }

        // ---- ganhos (FR-15, T2.10) ----

        [Test]
        public void Item_ThreeOfTheSame_AreOneLineWithNameAndAmount()
        {
            var chat = Chat;

            Pickup(909, 3);

            var line = chat.Only;
            Assert.AreEqual(("Gain", "Item"), (line.Kind, line.Category));
            StringAssert.Contains("Jellopy", line.Text);
            StringAssert.Contains("3", line.Text);
        }

        [Test]
        public void Zeny_Gain_IsALineWithTheAmountGained_AndALossIsNot()
        {
            var chat = Chat;

            Zeny(0x00B0, StartZeny + 250);

            var line = chat.Only;
            Assert.AreEqual(("Gain", "Item"), (line.Kind, line.Category));
            StringAssert.Contains("250", line.Text);
            chat.Log.ClearLines();

            Zeny(0x00B0, 10);

            Assert.AreEqual(0, chat.Lines.Length);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Exp_PositiveGain_IsAnExpLine(int variable)
        {
            var chat = Chat;

            Exp(variable, 420);

            var line = chat.Only;
            Assert.AreEqual(("Gain", "Exp"), (line.Kind, line.Category));
            StringAssert.Contains("420", line.Text);
        }

        [Test]
        public void Exp_ZeroOrLoss_HasNoLine()
        {
            var chat = Chat;

            Exp(1, 0);
            Exp(2, -50);

            Assert.AreEqual(0, chat.Lines.Length);
        }

        // ---- falhas (FR-15, T2.10) ----

        [Test]
        public void PickupRefused_IsAnItemLine_WithTheTextOfTheNotice()
        {
            var chat = Chat;
            var combat = _rig.Session.Combat;
            _rig.Session.Model.AddItem(ItemOnGround, 501, true, 151, 200, 6, 6, 1);
            combat.PickUp(ItemOnGround);
            Pickup(501, 1, result: 6); // a primeira falha é repetida sem aviso
            Assert.AreEqual(0, chat.Lines.Length);
            for (int t = 0; t < 1000; t += 50)
            {
                _rig.Rig.Local.AdvanceMs(50);
                _rig.Session.Model.Advance(_rig.Now);
                combat.Tick(_rig.Now);
            }

            Pickup(501, 1, result: 4);

            var line = chat.Only;
            Assert.AreEqual(("Item", "m" + PickupMessages.MessageId(4)), (line.Category, line.Text));
        }

        [Test]
        public void SkillRefused_IsASkillFailLine_WithTheReason()
        {
            var chat = Chat;

            Refuse(Bash.Id, 0, 1);

            var line = chat.Only;
            Assert.AreEqual(("Error", "SkillFail"), (line.Kind, line.Category));
            StringAssert.Contains("Insufficient SP", line.Text);
        }

        // H4: emote (1), sentar (2) e sala (3) chegam como recusa da skill 1, com a mensagem 159 + BType.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void BasicSkillRefused_ShowsTheMessageOfTheType_AndDoesNotTouchTheCast(int btype)
        {
            var chat = Chat;
            var seen = new List<int>();
            _rig.Session.SkillEvent += (in SkillEvent e) => seen.Add(Convert.ToInt32(ChatKit.Get((object)e, "BType")));
            _rig.OwnCast(FireBolt, 2000);

            Refuse(1, btype, 0);

            var line = chat.Only;
            Assert.AreEqual(("SkillFail", "m" + (159 + btype)), (line.Category, line.Text));
            Assert.IsTrue(_rig.Session.Casts.OwnCasting(_rig.Now), "o cast em andamento continua");
            Assert.AreEqual(0, _rig.Session.SkillTimeline.Labels.Length, "sem rótulo sobre o personagem");
            CollectionAssert.AreEqual(new[] { btype }, seen);
        }

        // ---- piada (FR-29, T7.5) ----

        static SkillSpec FrostJoke => new SkillSpec(318, "BA_FROSTJOKER", 0x04, 5);
        static SkillSpec Scream => new SkillSpec(326, "DC_SCREAM", 0x04, 5);

        void Use(SkillSpec skill) => Deliver(SkillTimelineRig.NoDamage(skill, OwnId, OwnId));

        void JokeLines(IReadOnlyList<string> frost, IReadOnlyList<string> scream) => ChatKit.Call(Chat.Chat, "UseJokeLines", frost, scream);

        [TestCase(318, "gelo", Ignore = "pending T7.5")]
        [TestCase(326, "grito", Ignore = "pending T7.5")]
        public void Joke_TheOwnUse_SaysALineOfItsList(int skill, string expected)
        {
            JokeLines(new[] { "gelo" }, new[] { "grito" });

            Use(skill == FrostJoke.Id ? FrostJoke : Scream);

            Assert.AreEqual(1, Sent.Count);
            CollectionAssert.AreEqual(ChatKit.Bytes(new GLOBAL_CHAT("One", expected)), Sent[0].Bytes);

            // A fala volta do servidor como qualquer outra: linha no chat e balão no próprio.
            var spoke = new List<(uint, string)>();
            ChatKit.On(Chat.Chat, "Spoke", new Action<uint, string>((id, text) => spoke.Add((id, text))));
            Deliver(new OWN_MESSAGE(Hex(ChatKit.Chars("One : " + expected) + "00")));

            var line = Chat.Only;
            Assert.AreEqual(("OwnTalk", "One : " + expected), (line.Kind, line.Text));
            CollectionAssert.AreEqual(new[] { (OwnId, "One : " + expected) }, spoke);
        }

        [Test, Ignore("pending T7.5")]
        public void Joke_WithoutLines_SendsNothing()
        {
            JokeLines(null, new string[0]);

            Use(FrostJoke);
            Use(Scream);

            Assert.AreEqual(0, Sent.Count);
        }

        [Test, Ignore("pending T7.5")]
        public void Joke_OfAnotherUnit_OrAnotherSkill_SendsNothing()
        {
            const uint other = 2000;
            JokeLines(new[] { "gelo" }, new[] { "grito" });

            Deliver(SkillTimelineRig.NoDamage(FrostJoke, other, other));
            Deliver(SkillTimelineRig.NoDamage(Scream, other, OwnId));
            Use(Bash);

            Assert.AreEqual(0, Sent.Count);
        }

        // As listas vêm do ChatBinder: outro personagem ou login não as apaga.
        [Test, Ignore("pending T7.5")]
        public void Joke_TheLines_SurviveReset()
        {
            JokeLines(new[] { "gelo" }, new[] { "grito" });
            ChatKit.Call(Chat.Chat, "Reset");

            Use(FrostJoke);

            Assert.AreEqual(1, Sent.Count);
        }
    }
}
