using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 FR-2, FR-3, FR-6, FR-7, FR-9, FR-10, FR-14 (plano §4.4, §4.5, §4.6, §6; T6.1): os formulários, as caixas, os
    // menus e o destino de grupo no chat, escritos antes do código. O que os testes esperam: os formulários numa UiWindow com
    // os nomes do UXML; convidar, avisos e confirmações nas caixas do UiDialogs; os menus no UiContextMenu.
    public sealed class PartyActionsPlayTests : PartyPlayFixture
    {
        const uint InvitedPartyId = 77;
        const int InviteMessage = 94, FriendRequestMessage = 818;
        const int LeaveMessage = 357, ExpelMessage = 363, PassLeadershipMessage = 1533, RemoveFriendMessage = 356;

        const string Talk = "Conversa 1:1", Pass = "Passar liderança", Expel = "Expulsar", LeaveGroup = "Sair do grupo",
            RemoveFriend = "Remover amigo", InviteToParty = "Convidar para grupo", AddFriend = "Adicionar aos amigos";

        const string ToAll = "Enviar p/ todos", ToParty = "Enviar p/ grupo";

        // ---- botões e formulários (FR-2, FR-3, FR-6, FR-7) ----

        [UnityTest, Ignore("pending T6.2")]
        public IEnumerator Buttons_OutOfAParty_OnlyCreate()
        {
            yield return InGameWithParty();
            yield return Open();

            AssertButtons(create: true, invite: false, options: false, leave: false);
        }

        [UnityTest, Ignore("pending T6.2")]
        public IEnumerator Buttons_InAParty_DependOnTheLeadership([Values(false, true)] bool leader)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers(ownLeader: leader);
            yield return Frames(5);

            AssertButtons(create: false, invite: leader, options: leader, leave: true);
        }

        [UnityTest, Ignore("pending T6.2")]
        public IEnumerator Create_SendsNamePickupAndShare_AndClosesTheForm([Values(0, 1)] int pickup, [Values(0, 1)] int share)
        {
            yield return InGameWithParty();
            yield return Open();
            yield return Click(PartyWindow.Q<Button>("party-create"));
            yield return Frames(5);
            Assert.IsTrue(FormOpen("party-create-form"), "o formulário Criar aberto");

            Element<TextField>("party-create-name").value = PartyName;
            Element<RadioButtonGroup>("party-create-pickup").value = pickup;
            Element<RadioButtonGroup>("party-create-share").value = share;
            yield return Click(Element<Button>("party-create-confirm"));

            AssertSent(PacketIds.PARTY_CREATE, Name(PartyName) + Byte(pickup) + Byte(share));
            Assert.IsFalse(FormOpen("party-create-form"));
        }

        [UnityTest, Ignore("pending T6.2")]
        public IEnumerator Options_ShowTheCurrentRules_AndSendTheNewOnes_KeepingThePickup()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            _rig.Client.Deliver(new PARTY_OPTIONS(Hex(Le(1) + "01" + "01")));
            yield return Frames(5);
            yield return Click(PartyWindow.Q<Button>("party-options"));
            yield return Frames(5);
            Assert.IsTrue(FormOpen("party-options-form"), "o formulário Opções aberto");
            Assert.AreEqual(1, Element<RadioButtonGroup>("party-options-exp").value);
            Assert.AreEqual(1, Element<RadioButtonGroup>("party-options-share").value);

            Element<RadioButtonGroup>("party-options-exp").value = 0;
            Element<RadioButtonGroup>("party-options-share").value = 0;
            yield return Click(Element<Button>("party-options-confirm"));

            AssertSent(PacketIds.PARTY_CHANGE_OPTIONS, Le(0) + "01" + "00");
            Assert.IsFalse(FormOpen("party-options-form"));
        }

        [UnityTest, Ignore("pending T6.2")]
        public IEnumerator Invite_AsksTheName_AndSendsItOnlyOnOk([Values(false, true)] bool accept)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            yield return Click(PartyWindow.Q<Button>("party-invite"));
            yield return Frames(5);
            Assert.IsNotNull(Dialog, "a caixa que pede o nome");

            Dialog.Q<TextField>().value = CarolName;
            yield return Answer(accept);

            Assert.IsNull(Dialog);
            if (accept) AssertSent(PacketIds.PARTY_INVITE_BY_NAME, Name(CarolName));
            else Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- caixas (FR-3, FR-6, FR-10) ----

        [UnityTest, Ignore("pending T6.3")]
        public IEnumerator InviteBox_ShowsThePartyName_AndRepliesTheChoice([Values(false, true)] bool accept)
        {
            yield return InGameWithParty();
            ReceiveInvite();
            yield return Frames(5);
            StringAssert.Contains(PartyName, DialogText);
            StringAssert.Contains(TableText(InviteMessage), DialogText);
            Assert.AreEqual(0, _rig.Client.Sent.Count, "nada antes da resposta");

            yield return Answer(accept);

            AssertSent(PacketIds.PARTY_INVITE_REPLY, Le(InvitedPartyId) + Byte(accept ? 1 : 0));
            Assert.IsNull(Dialog);
        }

        [UnityTest, Ignore("pending T6.3")]
        public IEnumerator InviteBox_EscapeRefuses()
        {
            yield return InGameWithParty();
            ReceiveInvite();
            yield return Frames(5);
            Assert.IsNotNull(Dialog, "a caixa do convite");

            yield return Tap(_keyboard.escapeKey);

            AssertSent(PacketIds.PARTY_INVITE_REPLY, Le(InvitedPartyId) + Byte(0));
            Assert.IsNull(Dialog);
        }

        [UnityTest, Ignore("pending T6.3")]
        public IEnumerator FriendRequestBox_RepliesTheChoice_AndChangesNoList([Values(false, true)] bool accept)
        {
            yield return InGameWithParty();
            ReceiveFriendRequest();
            yield return Frames(5);
            StringAssert.Contains(TableText(FriendRequestMessage), DialogText);

            yield return Answer(accept);

            AssertSent(PacketIds.FRIEND_REPLY, Le(CarolId) + Le(CarolCharId) + Le(accept ? 1u : 0u));
            Assert.IsNull(Dialog);
            // A lista só muda com a resposta do servidor.
            Assert.AreEqual(0, _rig.World.Session.Friends.List.Count);
        }

        [UnityTest, Ignore("pending T6.3")]
        public IEnumerator FriendRequestBox_EscapeRefuses()
        {
            yield return InGameWithParty();
            ReceiveFriendRequest();
            yield return Frames(5);
            Assert.IsNotNull(Dialog, "a caixa do pedido");

            yield return Tap(_keyboard.escapeKey);

            AssertSent(PacketIds.FRIEND_REPLY, Le(CarolId) + Le(CarolCharId) + Le(0));
            Assert.IsNull(Dialog);
        }

        [UnityTest, Ignore("pending T6.3")]
        public IEnumerator Leave_TheButtonAsksFirst([Values(false, true)] bool accept)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            yield return Click(PartyWindow.Q<Button>("party-leave"));
            yield return Frames(5);

            yield return AssertConfirms(LeaveMessage, accept, PacketIds.PARTY_LEAVE, "");
        }

        // ---- menu da linha (FR-6, FR-14) ----

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RowMenu_Leader_OnAnotherMember()
        {
            yield return InPartyWindow();

            yield return RightClickRow(BobName);

            CollectionAssert.AreEqual(new[] { Talk, Pass, Expel }, MenuTexts);
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RowMenu_Leader_CannotPassTheLeadershipToWhoIsOffline()
        {
            yield return InPartyWindow(bobOnline: false);

            yield return RightClickRow(BobName);

            Assert.IsFalse(MenuItems.Any(i => TextOf(i) == Pass && i.enabledSelf));
            Assert.IsTrue(Item(Expel).enabledSelf);
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RowMenu_WhoIsNotTheLeader_OnlyTalks()
        {
            yield return InPartyWindow(ownLeader: false);

            yield return RightClickRow(BobName);

            CollectionAssert.AreEqual(new[] { Talk }, MenuTexts);
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RowMenu_OnTheOwnRow_Leaves([Values(false, true)] bool leader)
        {
            yield return InPartyWindow(ownLeader: leader);

            yield return RightClickRow("One");

            CollectionAssert.Contains(MenuTexts, LeaveGroup);
            CollectionAssert.DoesNotContain(MenuTexts, Pass);
            CollectionAssert.DoesNotContain(MenuTexts, Expel);
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RowMenu_Friend_TalksOrRemoves()
        {
            yield return InFriendsTab();

            yield return RightClickRow(BobName);
            CollectionAssert.AreEqual(new[] { Talk, RemoveFriend }, MenuTexts);

            yield return Choose(Talk);
            AssertTalkingWith(BobName);
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RowMenu_Member_TalksWithHim()
        {
            yield return InPartyWindow();
            yield return RightClickRow(BobName);

            yield return Choose(Talk);

            AssertTalkingWith(BobName);
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RowMenu_LockClosed_DoesNotOpen()
        {
            yield return InPartyWindow();
            yield return Click(PartyWindow.Q<Button>("party-lock"));

            yield return RightClickRow(BobName);

            Assert.IsNull(Menu);
        }

        // ---- confirmações pelo menu (FR-6) ----

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator Leave_FromTheOwnRow_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InPartyWindow();
            yield return RightClickRow("One");

            yield return Choose(LeaveGroup);
            yield return Frames(5);

            yield return AssertConfirms(LeaveMessage, accept, PacketIds.PARTY_LEAVE, "");
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator Expel_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InPartyWindow();
            yield return RightClickRow(BobName);

            yield return Choose(Expel);
            yield return Frames(5);

            yield return AssertConfirms(ExpelMessage, accept, PacketIds.PARTY_EXPEL, Le(BobId) + Name(BobName));
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator PassLeadership_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InPartyWindow();
            yield return RightClickRow(BobName);

            yield return Choose(Pass);
            yield return Frames(5);

            yield return AssertConfirms(PassLeadershipMessage, accept, PacketIds.PARTY_PASS_LEADERSHIP, Le(BobId));
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator RemoveFriend_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InFriendsTab();
            yield return RightClickRow(BobName);

            yield return Choose(RemoveFriend);
            yield return Frames(5);

            yield return AssertConfirms(RemoveFriendMessage, accept, PacketIds.FRIEND_REMOVE, Le(BobId) + Le(BobCharId));
        }

        // ---- menu do jogador (FR-3, FR-9) ----

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator PlayerMenu_HasTheFourOptions()
        {
            yield return InGameWithParty();

            yield return OpenBobMenu();

            CollectionAssert.AreEqual(new[] { Talk, "Bloquear", InviteToParty, AddFriend }, MenuTexts);
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator PlayerMenu_Invite_SendsTheName()
        {
            yield return InGameWithParty();
            yield return OpenBobMenu();

            yield return Choose(InviteToParty);

            AssertSent(PacketIds.PARTY_INVITE_BY_NAME, Name(BobName));
        }

        [UnityTest, Ignore("pending T6.4")]
        public IEnumerator PlayerMenu_AddFriend_SendsTheName()
        {
            yield return InGameWithParty();
            yield return OpenBobMenu();

            yield return Choose(AddFriend);

            AssertSent(PacketIds.FRIEND_ADD, Name(BobName));
        }

        // ---- destino das falas (FR-12) ----

        [UnityTest, Ignore("pending T6.5")]
        public IEnumerator Chat_InAParty_ToPartyCanBeChosen_AndIsKept()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(5);

            yield return OpenDestinations();
            Assert.IsTrue(Item(ToParty).enabledSelf);
            yield return Choose(ToParty);
            yield return Enter(MessageField, "oi");

            Assert.AreEqual(1, Sent(PacketIds.PARTY_SAY));
            Assert.AreEqual(0, Sent(PacketIds.GLOBAL_CHAT));
            yield return OpenDestinations();
            Assert.IsTrue(Item(ToParty).ClassListContains(CheckedItemClass));
            Assert.IsFalse(Item(ToAll).ClassListContains(CheckedItemClass));
        }

        [UnityTest, Ignore("pending T6.5")]
        public IEnumerator Chat_LeavingTheParty_GoesBackToAll_EvenAfterJoiningAgain()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(5);
            yield return OpenDestinations();
            yield return Choose(ToParty);

            _rig.Client.Deliver(new PARTY_MEMBER_LEFT(Hex(Le(_rig.OwnId) + Name("One") + "00")));
            yield return Frames(5);

            yield return OpenDestinations();
            Assert.IsFalse(Item(ToParty).enabledSelf);
            Assert.IsTrue(Item(ToAll).ClassListContains(CheckedItemClass));
            yield return Choose(ToAll);
            _rig.Client.ClearRecords();
            yield return Enter(MessageField, "oi");
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT));
            Assert.AreEqual(0, Sent(PacketIds.PARTY_SAY));

            TwoMembers();
            yield return Frames(5);
            yield return OpenDestinations();
            Assert.IsTrue(Item(ToAll).ClassListContains(CheckedItemClass), "o destino antigo não volta");
        }

        // ---- montagem ----

        IEnumerator InPartyWindow(bool ownLeader = true, bool bobOnline = true)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers(bobOnline, ownLeader);
            yield return Frames(5);
        }

        // O Bob online na lista de amigos.
        IEnumerator InFriendsTab()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            FriendState(BobId, BobCharId, BobName, true);
            yield return ShowTab("party-tab-friends");
        }

        IEnumerator RightClickRow(string name)
        {
            yield return Click(Row(name), 1);
            yield return Frames(3);
        }

        IEnumerator OpenBobMenu()
        {
            SpawnPlayer();
            ReceivePlayerName(BobName);
            yield return RequestPlayerMenu(PlayerId);
        }

        IEnumerator OpenDestinations() => Click(Window.Q<Button>("chat-destination"));

        // ---- formulários e caixas ----

        T Element<T>(string name) where T : VisualElement
        {
            T element = _partyRoot.HudLayer.parent.Q<T>(name);
            Assert.IsNotNull(element, "sem o elemento " + name);
            return element;
        }

        bool FormOpen(string name)
        {
            VisualElement form = _partyRoot.HudLayer.parent.Q(name);
            return form?.GetFirstAncestorOfType<UiWindow>()?.IsOpen ?? false;
        }

        void AssertButtons(bool create, bool invite, bool options, bool leave)
        {
            Assert.AreEqual(create, Shown(PartyWindow.Q("party-create")), "Criar");
            Assert.AreEqual(invite, Shown(PartyWindow.Q("party-invite")), "Convidar");
            Assert.AreEqual(options, Shown(PartyWindow.Q("party-options")), "Opções");
            Assert.AreEqual(leave, Shown(PartyWindow.Q("party-leave")), "Sair");
        }

        VisualElement Dialog => _partyRoot.ModalLayer.Q("dialog");

        string DialogText
        {
            get
            {
                Assert.IsNotNull(Dialog, "uma caixa aberta");
                return Dialog.Q<Label>("dialog-text").text;
            }
        }

        IEnumerator Answer(bool accept)
        {
            string text = accept ? "OK" : "Cancelar";
            Assert.IsNotNull(Dialog, "uma caixa aberta");
            yield return Click(Dialog.Query<Button>().ToList().Single(b => b.text == text));
            yield return Frames(3);
        }

        // A caixa com a mensagem; o pacote só sai no OK.
        IEnumerator AssertConfirms(int message, bool accept, ushort packet, string payload)
        {
            StringAssert.Contains(TableText(message), DialogText);
            Assert.AreEqual(0, _rig.Client.Sent.Count, "nada antes da resposta");

            yield return Answer(accept);

            Assert.IsNull(Dialog);
            if (accept) AssertSent(packet, payload);
            else Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- servidor e fio ----

        // Sem tabela no rig, o texto é o mesmo de reserva que o jogo mostraria.
        string TableText(int id) => _rig.World.Session.Chat.TableText(id);

        void ReceiveInvite() => _rig.Client.Deliver(new PARTY_INVITE(Hex(Le(InvitedPartyId) + Name(PartyName))));

        void ReceiveFriendRequest() =>
            _rig.Client.Deliver(new FRIEND_REQUEST(Hex(Le(CarolId) + Le(CarolCharId) + Name(CarolName))));

        static string Byte(int value) => $"{value:X2}";

        // Um só pacote enviado, com este id e este conteúdo depois dele.
        void AssertSent(ushort id, string payload)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "um só pacote");
            CollectionAssert.AreEqual(Hex(Le16(id) + payload), _rig.Client.Sent[0].Bytes);
        }
    }
}
