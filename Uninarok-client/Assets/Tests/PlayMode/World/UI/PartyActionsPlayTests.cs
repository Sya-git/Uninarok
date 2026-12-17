using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.ClientData;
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

        const string Talk = "Conversa 1:1", OpenChat = "Abrir Chat particular", Pass = "Transferir a liderança",
            Expel = "Excluir do grupo", AddMini = "Adicionar mini-janela de grupo",
            RemoveMini = "Remover mini-janela de grupo", LeaveGroup = "Deixar grupo", RemoveFriend = "Deletar", InviteToParty = "Convidar para grupo", AddFriend = "Adicionar aos amigos";

        const string ToAll = "Enviar p/ todos", ToParty = "Enviar p/ grupo";

        // ---- botões e formulários (FR-2, FR-3, FR-6, FR-7) ----

        // FR-2: sem grupo, a aba de grupo mostra o formulário de criação no lugar da lista.
        [UnityTest]
        public IEnumerator Create_WithoutAParty_TheTabShowsTheForm_AndAPartyShowsTheList()
        {
            yield return InGameWithParty();
            yield return Open();

            Assert.IsTrue(Shown(Element<VisualElement>("party-create-form")), "o formulário sem grupo");
            Assert.IsFalse(Shown(PartyWindow.Q("party-list")), "a lista escondida");

            TwoMembers();
            yield return Frames(5);

            Assert.IsFalse(Shown(Element<VisualElement>("party-create-form")), "o formulário some com o grupo");
            Assert.IsTrue(Shown(PartyWindow.Q("party-list")), "a lista volta");
        }

        [UnityTest]
        public IEnumerator Create_SendsNamePickupAndShare_FromTheTab([Values(0, 1)] int pickup, [Values(0, 1)] int share)
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.IsTrue(Shown(Element<VisualElement>("party-create-form")), "o formulário Criar na aba");

            Element<TextField>("party-create-name").value = PartyName;
            Element<RadioButtonGroup>("party-create-pickup").value = pickup;
            Element<RadioButtonGroup>("party-create-share").value = share;
            yield return Click(Element<Button>("party-create-confirm"));

            AssertSent(PacketIds.PARTY_CREATE, Name(PartyName) + Byte(pickup) + Byte(share));
        }

        [UnityTest]
        public IEnumerator Create_WithoutAName_SendsNothing()
        {
            yield return InGameWithParty();
            yield return Open();

            yield return Click(Element<Button>("party-create-confirm"));

            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // FR-2: o servidor recusa o nome em uso (resultado 1) e a recusa aparece no chat.
        [UnityTest]
        public IEnumerator Create_NameInUse_ShowsALineInTheChat()
        {
            yield return InGameWithParty();
            yield return Open();
            Element<TextField>("party-create-name").value = PartyName;
            yield return Click(Element<Button>("party-create-confirm"));

            _rig.Client.Deliver(new PARTY_CREATE_ACK(Hex(Byte(1))));
            yield return Frames(5);

            string refused = TableText(78);
            Assert.IsFalse(string.IsNullOrEmpty(refused), "a mensagem 78 na tabela");
            LineWith(refused);
            Assert.IsTrue(Shown(Element<VisualElement>("party-create-form")), "o formulário continua, sem grupo");
        }

        [UnityTest]
        public IEnumerator Invite_AsksTheName_AndSendsItOnlyOnOk([Values(false, true)] bool accept)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            yield return Click(PartyWindow.Q<Button>("party-btn-invite"));
            yield return Frames(5);
            Assert.IsNotNull(Dialog, "a caixa que pede o nome");

            Dialog.Q<TextField>().value = CarolName;
            yield return Answer(accept);

            Assert.IsNull(Dialog);
            if (accept) AssertSent(PacketIds.PARTY_INVITE_BY_NAME, Name(CarolName));
            else Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- caixas (FR-3, FR-6, FR-10) ----

        [UnityTest]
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

        [UnityTest]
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

        [UnityTest]
        public IEnumerator FriendRequestBox_RepliesTheChoice_AndChangesNoList([Values(false, true)] bool accept)
        {
            yield return InGameWithParty();
            ReceiveFriendRequest();
            yield return Frames(5);
            StringAssert.Contains(ClientText.Format(TableText(FriendRequestMessage), CarolName), DialogText);

            yield return Answer(accept);

            AssertSent(PacketIds.FRIEND_REPLY, Le(CarolId) + Le(CarolCharId) + Le(accept ? 1u : 0u));
            Assert.IsNull(Dialog);
            // A lista só muda com a resposta do servidor.
            Assert.AreEqual(0, _rig.World.Session.Friends.List.Count);
        }

        [UnityTest]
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

        [UnityTest]
        public IEnumerator Leave_TheButtonAsksFirst([Values(false, true)] bool accept)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            yield return Click(PartyWindow.Q<Button>("party-btn-leave"));
            yield return Frames(5);

            yield return AssertConfirms(LeaveMessage, accept, PacketIds.PARTY_LEAVE, "");
        }

        // ---- barra de amigos (FR-22) ----

        [UnityTest]
        public IEnumerator FriendsBar_Delete_WithoutSelection_DoesNothing()
        {
            yield return InFriendsTab();

            yield return Click(PartyWindow.Q<Button>("party-btn-delete"));
            yield return Frames(3);

            Assert.IsNull(Dialog);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [UnityTest]
        public IEnumerator FriendsBar_Delete_AsksFirst_ForTheSelectedFriend([Values(false, true)] bool accept)
        {
            yield return InFriendsTab();
            yield return Click(Row(BobName));

            yield return Click(PartyWindow.Q<Button>("party-btn-delete"));
            yield return Frames(5);

            yield return AssertConfirms(RemoveFriendMessage, accept, PacketIds.FRIEND_REMOVE, Le(BobId) + Le(BobCharId));
        }

        [UnityTest]
        public IEnumerator FriendsBar_PrivateChat_OpensTheConversationOfTheSelected()
        {
            yield return InFriendsTab();
            yield return Click(Row(BobName));

            yield return Click(PartyWindow.Q<Button>("party-btn-chat"));
            yield return Frames(3);

            AssertTalkingWith(BobName);
        }

        // ---- menu da linha (FR-6, FR-14) ----

        [UnityTest]
        public IEnumerator RowMenu_Leader_OnAnotherMember()
        {
            yield return InPartyWindow();

            yield return RightClickRow(BobName);

            CollectionAssert.AreEqual(new[] { OpenChat, Expel, Pass, AddMini, RemoveMini }, MenuTexts);
        }

        [UnityTest]
        public IEnumerator RowMenu_Leader_CannotPassTheLeadershipToWhoIsOffline()
        {
            yield return InPartyWindow(bobOnline: false);

            yield return RightClickRow(BobName);

            Assert.IsFalse(MenuItems.Any(i => TextOf(i) == Pass && i.enabledSelf));
            Assert.IsTrue(Item(Expel).enabledSelf);
        }

        [UnityTest]
        public IEnumerator RowMenu_WhoIsNotTheLeader_OnlyTalks()
        {
            yield return InPartyWindow(ownLeader: false);

            yield return RightClickRow(BobName);

            CollectionAssert.DoesNotContain(MenuTexts, Expel);
            CollectionAssert.DoesNotContain(MenuTexts, Pass);

            CollectionAssert.AreEqual(new[] { OpenChat, AddMini, RemoveMini }, MenuTexts);
        }

        [UnityTest]
        public IEnumerator RowMenu_OnTheOwnRow_Leaves([Values(false, true)] bool leader)
        {
            yield return InPartyWindow(ownLeader: leader);

            yield return RightClickRow("One");

            CollectionAssert.Contains(MenuTexts, LeaveGroup);
            CollectionAssert.DoesNotContain(MenuTexts, Pass);
            CollectionAssert.DoesNotContain(MenuTexts, Expel);
        }

        [UnityTest]
        public IEnumerator RowMenu_Friend_TalksOrRemoves()
        {
            yield return InFriendsTab();

            yield return RightClickRow(BobName);
            CollectionAssert.AreEqual(new[] { OpenChat, RemoveFriend }, MenuTexts);

            yield return Choose(OpenChat);
            AssertTalkingWith(BobName);
        }

        [UnityTest]
        public IEnumerator RowMenu_Member_TalksWithHim()
        {
            yield return InPartyWindow();
            yield return RightClickRow(BobName);

            yield return Choose(OpenChat);

            AssertTalkingWith(BobName);
        }

        [UnityTest]
        public IEnumerator RowMenu_LockClosed_DoesNotOpen()
        {
            yield return InPartyWindow();
            yield return Click(PartyWindow.Q<Button>("party-lock"));

            yield return RightClickRow(BobName);

            Assert.IsNull(Menu);
        }

        [UnityTest]
        public IEnumerator RowMenu_LockClosed_DoesNotOpenOnTheFriendsTab_EitherLockButton()
        {
            yield return InFriendsTab();
            yield return Click(PartyWindow.Q<Button>("party-lock-friends"));

            yield return RightClickRow(BobName);

            Assert.IsNull(Menu, "FR-15: o cadeado fechado tranca o menu na aba de amigos");
        }

        [UnityTest]
        public IEnumerator RowMenu_LockOpenAgain_OpensTheMenu()
        {
            yield return InPartyWindow();
            yield return Click(PartyWindow.Q<Button>("party-lock"));
            yield return Click(PartyWindow.Q<Button>("party-lock"));

            yield return RightClickRow(BobName);

            Assert.IsNotNull(Menu);
        }

        // ---- confirmações pelo menu (FR-6) ----

        [UnityTest]
        public IEnumerator Leave_FromTheOwnRow_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InPartyWindow();
            yield return RightClickRow("One");

            yield return Choose(LeaveGroup);
            yield return Frames(5);

            yield return AssertConfirms(LeaveMessage, accept, PacketIds.PARTY_LEAVE, "");
        }

        [UnityTest]
        public IEnumerator Expel_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InPartyWindow();
            yield return RightClickRow(BobName);

            yield return Choose(Expel);
            yield return Frames(5);

            yield return AssertConfirms(ExpelMessage, accept, PacketIds.PARTY_EXPEL, Le(BobId) + Name(BobName));
        }

        [UnityTest]
        public IEnumerator PassLeadership_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InPartyWindow();
            yield return RightClickRow(BobName);

            yield return Choose(Pass);
            yield return Frames(5);

            yield return AssertConfirms(PassLeadershipMessage, accept, PacketIds.PARTY_PASS_LEADERSHIP, Le(BobId));
        }

        [UnityTest]
        public IEnumerator RemoveFriend_AsksFirst([Values(false, true)] bool accept)
        {
            yield return InFriendsTab();
            yield return RightClickRow(BobName);

            yield return Choose(RemoveFriend);
            yield return Frames(5);

            yield return AssertConfirms(RemoveFriendMessage, accept, PacketIds.FRIEND_REMOVE, Le(BobId) + Le(BobCharId));
        }

        // ---- menu do jogador (FR-3, FR-9) ----

        [UnityTest]
        public IEnumerator PlayerMenu_HasTheFourOptions()
        {
            yield return InGameWithParty();

            yield return OpenBobMenu();

            CollectionAssert.AreEqual(new[] { Talk, "Bloquear", InviteToParty, AddFriend }, MenuTexts);
        }

        [UnityTest]
        public IEnumerator PlayerMenu_Invite_SendsTheName()
        {
            yield return InGameWithParty();
            yield return OpenBobMenu();

            yield return Choose(InviteToParty);

            AssertSent(PacketIds.PARTY_INVITE_BY_NAME, Name(BobName));
        }

        [UnityTest]
        public IEnumerator PlayerMenu_AddFriend_SendsTheName()
        {
            yield return InGameWithParty();
            yield return OpenBobMenu();

            yield return Choose(AddFriend);

            AssertSent(PacketIds.FRIEND_ADD, Name(BobName));
        }

        // ---- destino das falas (FR-12) ----

        [UnityTest]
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

        [UnityTest]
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

        // O modelo da tabela de mensagens do cliente, sem os argumentos preenchidos.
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
