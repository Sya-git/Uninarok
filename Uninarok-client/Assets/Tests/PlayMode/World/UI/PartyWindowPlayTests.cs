using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 FR-1, FR-4, FR-8, FR-11, FR-14 a FR-17 (plano §4.5, §4.6, §4.8, §6; T5.2): a janela de grupo e amigos com o
    // mundo, a interface e o ChatBinder de verdade. Escritos antes do código: o PartyBinder é achado por nome, por reflexão.
    // Contrato que os testes esperam dele: os membros World, Ui, Root, Input, Chat, WindowTree e RowTree (Style e Skin, se
    // existirem) ligados antes do Start, e Toggle() sem argumento, que abre a janela na aba lembrada ou a fecha.
    public sealed class PartyWindowPlayTests : ChatPlayFixture
    {
        const string PartyName = "Grupo", BobName = "Bob", CarolName = "Carol";
        const uint OwnCharId = 140593, BobId = PlayerId, BobCharId = 150002, CarolId = 2000004, CarolCharId = 150003;
        const int Heal = 28, HealLevel = 5;

        static readonly string[] PartyIntKeys =
            { "Uninarok.party.tab", "Uninarok.party.columns", "Uninarok.party.rows", "Uninarok.party.locked" };
        const string PositionKey = "Uninarok.UI.Window.party";

        readonly List<Action> _restoreParty = new List<Action>();
        GameObject _partyObject;
        MonoBehaviour _party;
        UiRoot _partyRoot;

        public override void Setup()
        {
            base.Setup();
            _partyObject = null;
            _party = null;
            _restoreParty.Clear();
            foreach (string key in PartyIntKeys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    int value = PlayerPrefs.GetInt(key);
                    _restoreParty.Add(() => PlayerPrefs.SetInt(key, value));
                }
                PlayerPrefs.DeleteKey(key);
            }
            if (PlayerPrefs.HasKey(PositionKey))
            {
                string position = PlayerPrefs.GetString(PositionKey);
                _restoreParty.Add(() => PlayerPrefs.SetString(PositionKey, position));
            }
            PlayerPrefs.DeleteKey(PositionKey);
        }

        // Roda antes do TearDownChat da base: o binder lê a sessão a cada frame.
        [UnityTearDown]
        public IEnumerator TearDownParty()
        {
            if (_partyObject != null) Object.Destroy(_partyObject);
            yield return null;
            foreach (string key in PartyIntKeys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(PositionKey);
            foreach (Action restore in _restoreParty) restore();
        }

        // ---- título (FR-1, FR-8) ----

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator Title_PartyTab_HasTheGroupNameOnlyInAGroup()
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.AreEqual("Party", Title);

            TwoMembers();
            yield return Frames(5);
            Assert.AreEqual($"Party({PartyName})", Title);
        }

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator Title_FriendsTab_CountsOutOfForty()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            yield return ShowTab("party-tab-friends");
            Assert.AreEqual("Friend(2/40)", Title);

            _rig.Client.Deliver(new FRIEND_REMOVED(Hex(Le(CarolId) + Le(CarolCharId))));
            yield return Frames(5);
            Assert.AreEqual("Friend(1/40)", Title);
        }

        // ---- linhas (FR-4, FR-8) ----

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator PartyRows_ShowNameMapAndLeader()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            CollectionAssert.AreEqual(new[] { "One", BobName }, RowNames);
            Assert.AreEqual("geffen", Text(Row(BobName), "party-row-map"));
            Assert.IsTrue(Row("One").Q("party-row-mark").ClassListContains("party-row__mark--leader"));
            Assert.IsFalse(Row(BobName).Q("party-row-mark").ClassListContains("party-row__mark--leader"));
        }

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator PartyRows_HpBarAndNumbers_OnlyForOthersWithKnownHp()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Assert.IsFalse(Shown(Row(BobName).Q("party-row-hp")), "sem HP recebido, a barra fica escondida");

            Hp(_rig.OwnId, 40, 40);
            Hp(BobId, 30, 100);
            yield return Frames(5);

            Assert.IsFalse(Shown(Row("One").Q("party-row-hp")), "o próprio não tem barra");
            VisualElement row = Row(BobName);
            Assert.IsTrue(Shown(row.Q("party-row-hp")));
            Assert.AreEqual(0.3f, row.Q("party-row-hp-fill").layout.width / row.Q("party-row-hp-bar").layout.width, 0.05f);
            StringAssert.Contains("30", Text(row, "party-row-hp-text"));
            StringAssert.Contains("100", Text(row, "party-row-hp-text"));
        }

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator PartyRows_OfflineIsGrey_AndWhoLeavesIsRemoved()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Assert.IsFalse(Row(BobName).ClassListContains("party-row--offline"));

            TwoMembers(bobOnline: false);
            yield return Frames(5);
            Assert.IsTrue(Row(BobName).ClassListContains("party-row--offline"));

            _rig.Client.Deliver(new PARTY_MEMBER_LEFT(Hex(Le(BobId) + Name(BobName) + "00")));
            yield return Frames(5);
            CollectionAssert.AreEqual(new[] { "One" }, RowNames);
        }

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator FriendRows_HighlightWhoIsOnline_WithoutMapAndHp()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            FriendState(BobId, BobCharId, BobName, true);
            yield return ShowTab("party-tab-friends");

            CollectionAssert.AreEqual(new[] { BobName, CarolName }, RowNames);
            AssertFriend(BobName, online: true);
            AssertFriend(CarolName, online: false);
            Assert.IsFalse(Shown(Row(BobName).Q("party-row-map")));
            Assert.IsFalse(Shown(Row(BobName).Q("party-row-hp")));

            FriendState(BobId, BobCharId, BobName, false);
            yield return Frames(5);
            AssertFriend(BobName, online: false);
        }

        // ---- preferências (FR-11) ----

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator Prefs_TheTabIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.IsTrue(PartyWindow.Q("party-tab-party").ClassListContains("party-tab--selected"));
            yield return ShowTab("party-tab-friends");
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.tab"));

            yield return Reopen();
            StringAssert.StartsWith("Friend(", Title);
            Assert.IsTrue(PartyWindow.Q("party-tab-friends").ClassListContains("party-tab--selected"));
            Assert.IsFalse(PartyWindow.Q("party-tab-party").ClassListContains("party-tab--selected"));
        }

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator Prefs_TheSizeChangesByRows_HasLimits_AndIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();

            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(-2000f, -2000f));
            float smallest = ListHeight;
            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(0f, 30f));
            Assert.AreEqual(smallest + 30f, ListHeight, 1f, "um passo é uma linha");
            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(2000f, 2000f));
            float largest = ListHeight, width = PartyWindow.layout.width;
            Assert.Greater(largest, smallest + 30f);
            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(2000f, 2000f));
            Assert.AreEqual(largest, ListHeight, 1f, "preso no máximo");
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.columns"));
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.rows"));

            yield return Reopen();
            Assert.AreEqual(largest, ListHeight, 1f);
            Assert.AreEqual(width, PartyWindow.layout.width, 1f);
        }

        [UnityTest, Ignore("pending T5.3")]
        public IEnumerator Prefs_ThePositionIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();
            yield return Drag(PartyWindow.Q("window-title-bar"), new Vector2(-4000f, -4000f));
            Vector2 corner = PartyWindow.layout.position;
            yield return Drag(PartyWindow.Q("window-title-bar"), new Vector2(60f, 40f));
            Vector2 moved = PartyWindow.layout.position;
            Assert.AreNotEqual(corner, moved);

            yield return Reopen();
            Assert.AreEqual(moved.x, PartyWindow.layout.x, 1f);
            Assert.AreEqual(moved.y, PartyWindow.layout.y, 1f);
        }

        // ---- cadeado e duplo clique (FR-14, FR-15) ----

        [UnityTest, Ignore("pending T5.4")]
        public IEnumerator Lock_TheButtonToggles_AndIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.IsFalse(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));

            yield return Click(PartyWindow.Q<Button>("party-lock"));
            Assert.IsTrue(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.locked"));

            yield return Reopen();
            Assert.IsTrue(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));
            yield return Click(PartyWindow.Q<Button>("party-lock"));
            Assert.IsFalse(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));
        }

        [UnityTest, Ignore("pending T5.4")]
        public IEnumerator DoubleClick_OnAPartyMember_OpensTheConversation_AndASingleClickDoesNot()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            yield return ClickRow(BobName, 1);
            Assert.IsFalse(IsTalking, "um clique só não abre");
            yield return ClickRow(BobName, 2);
            AssertTalkingWith(BobName);
        }

        [UnityTest, Ignore("pending T5.4")]
        public IEnumerator DoubleClick_OnAFriend_OpensOnlyWhenOnline()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            FriendState(BobId, BobCharId, BobName, true);
            yield return ShowTab("party-tab-friends");

            yield return DoubleClickRow(CarolName);
            Assert.IsFalse(IsTalking, "offline");
            yield return DoubleClickRow(BobName);
            AssertTalkingWith(BobName);
        }

        [UnityTest, Ignore("pending T5.4")]
        public IEnumerator Lock_Closed_RepeatedDoubleClickOnAMember_OpensNothing()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Click(PartyWindow.Q<Button>("party-lock"));

            for (int i = 0; i < 3; i++) yield return DoubleClickRow(BobName);
            Assert.IsFalse(IsTalking);
        }

        // ---- skill armada (FR-16) ----

        [UnityTest, Ignore("pending T5.5")]
        public IEnumerator ArmedSkill_ClickOnAnOnlineMember_UsesItOnHim_EachTimeItIsArmed([Values(false, true)] bool locked)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            SpawnBob();
            LearnHeal();
            yield return Frames(5);
            if (locked) yield return Click(PartyWindow.Q<Button>("party-lock"));

            for (int use = 1; use <= 2; use++)
            {
                ArmHeal();
                _rig.Client.ClearRecords();
                yield return ClickRow(BobName, 1);

                Assert.AreEqual(1, Sent(PacketIds.USE_SKILL_TO_ID), "uso " + use);
                byte[] sent = _rig.Client.Sent.Last().Bytes;
                Assert.AreEqual(BobId, BitConverter.ToUInt32(sent, sent.Length - 4), "o alvo é o membro da linha");
                Assert.AreNotEqual(SkillUseState.Armed, Use.State, "desarma após o uso");
                Use.Cancel();
            }
        }

        [UnityTest, Ignore("pending T5.5")]
        public IEnumerator ArmedSkill_TheClickDoesNotCountForTheDoubleClick()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            SpawnBob();
            LearnHeal();
            yield return Frames(5);
            ArmHeal();

            yield return ClickRow(BobName, 1);
            yield return ClickRow(BobName, 2);
            Assert.IsFalse(IsTalking);
        }

        [UnityTest, Ignore("pending T5.5")]
        public IEnumerator ArmedSkill_OfflineOrOutOfViewMember_SendsNothing_AndStaysArmed([Values(false, true)] bool online)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers(bobOnline: online);
            LearnHeal();
            yield return Frames(5);
            ArmHeal();
            _rig.Client.ClearRecords();

            // Sem SpawnBob: a unidade dele não está no mundo.
            yield return ClickRow(BobName, 1);
            Assert.AreEqual(0, Sent(PacketIds.USE_SKILL_TO_ID));
            Assert.AreEqual(SkillUseState.Armed, Use.State);
        }

        // ---- marca de sussurro (FR-17) ----

        [UnityTest, Ignore("pending T5.6")]
        public IEnumerator WhisperMark_IsTheChatPreference_AndOpensTheConversation()
        {
            yield return InGameWithParty();
            yield return Open();
            var mark = PartyWindow.Q<Toggle>("party-whisper");
            Assert.IsFalse(mark.value);

            mark.value = true;
            yield return Frames();
            Assert.IsTrue((bool)GetMember(_chat, "OpenOnWhisper"));
            Assert.AreEqual(1, PlayerPrefs.GetInt("Uninarok.chat.openWhisper"), "a mesma preferência da SPEC-0022");

            ReceiveWhisper(CarolName, "oi");
            yield return Frames(5);
            AssertTalkingWith(CarolName);
        }

        [UnityTest, Ignore("pending T5.6")]
        public IEnumerator WhisperMark_ShowsAPreferenceAlreadySet()
        {
            yield return InGameWithParty();
            SetMember(_chat, "OpenOnWhisper", true);
            yield return Open();
            Assert.IsTrue(PartyWindow.Q<Toggle>("party-whisper").value);
        }

        // ---- atalhos (FR-1) ----

        [UnityTest, Ignore("pending T8.1")]
        public IEnumerator AltZ_OpensOnThePartyTab_AndClosesOnIt()
        {
            yield return InGameWithParty();
            yield return Tap(_keyboard.zKey);
            Assert.IsFalse(IsOpen, "sem o Alt nada abre");

            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen);
            StringAssert.StartsWith("Party", Title);

            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsFalse(IsOpen);
        }

        [UnityTest, Ignore("pending T8.1")]
        public IEnumerator AltHAndAltZ_SwitchTheTab_AndCloseOnTheSameTab()
        {
            yield return InGameWithParty();
            yield return Tap(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen);
            StringAssert.StartsWith("Friend(", Title);

            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen, "na outra aba troca, não fecha");
            StringAssert.StartsWith("Party", Title);

            yield return Tap(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen);
            StringAssert.StartsWith("Friend(", Title);

            yield return Tap(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsFalse(IsOpen);
        }

        // ---- montagem ----

        IEnumerator InGameWithParty()
        {
            yield return InGameWithChat();
            _partyRoot = _root;
            yield return AddParty();
        }

        IEnumerator AddParty()
        {
            Type type = typeof(UiWorldBinder).Assembly.GetType("Uninarok.World.UI.Social.PartyBinder");
            Assert.IsNotNull(type, "sem o tipo Uninarok.World.UI.Social.PartyBinder");
            _partyObject = new GameObject("Party Binder");
            _partyObject.SetActive(false);
            _party = (MonoBehaviour)_partyObject.AddComponent(type);
            SetMember(_party, "World", _rig.World);
            SetMember(_party, "Ui", _ui);
            SetMember(_party, "Root", _partyRoot);
            SetMember(_party, "Input", _input);
            SetMember(_party, "Chat", _chat);
            SetMember(_party, "WindowTree", Load<VisualTreeAsset>("Assets/UI/Social/PartyWindow.uxml"));
            SetMember(_party, "RowTree", Load<VisualTreeAsset>("Assets/UI/Social/PartyRow.uxml"));
            SetIfPresent("Style", Load<StyleSheet>("Assets/UI/Social/Party.uss"));
            SetIfPresent("Skin", Load<ScriptableObject>("Assets/Data/UI/PartySkin.asset"));
            _partyObject.SetActive(true);
            yield return Frames(8);
            _rig.Client.ClearRecords();
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        void SetIfPresent(string name, object value)
        {
            var field = _party.GetType().GetField(name);
            if (field != null) field.SetValue(_party, value);
        }

        // Como reabrir o jogo: outro binder num UiRoot novo (o gerenciador de janelas não aceita o mesmo id duas vezes).
        IEnumerator Reopen()
        {
            Object.Destroy(_partyObject);
            yield return Frames();

            var go = Track(new GameObject("UI Root 2"));
            go.SetActive(false);
            go.AddComponent<UIDocument>().panelSettings = Load<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _partyRoot = go.AddComponent<UiRoot>();
            _partyRoot.settings = _root.settings;
            _partyRoot.skin = _root.skin;
            _partyRoot.windowStyles = _root.windowStyles;
            _partyRoot.dialogTree = _root.dialogTree;
            _partyRoot.contextMenuTree = _root.contextMenuTree;
            go.SetActive(true);

            yield return AddParty();
            yield return Open();
        }

        // ---- janela ----

        UiWindow PartyWindow => _partyRoot.HudLayer.parent.Q<UiWindow>("party");
        bool IsOpen => PartyWindow != null && PartyWindow.IsOpen;
        string Title => PartyWindow.Q<Label>("window-title").text;
        float ListHeight => PartyWindow.Q("party-list").layout.height;

        IEnumerator Open()
        {
            if (!IsOpen) Call(_party, "Toggle");
            yield return Frames(5);
            Assert.IsTrue(IsOpen, "a janela 'party' aberta");
        }

        IEnumerator ShowTab(string button)
        {
            yield return Click(PartyWindow.Q<Button>(button));
            yield return Frames(5);
        }

        static bool Shown(VisualElement element)
        {
            for (VisualElement e = element; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        List<VisualElement> Rows => PartyWindow.Q("party-list").Query<VisualElement>("party-row").ToList().Where(Shown).ToList();

        static string Text(VisualElement row, string label) => row.Q<Label>(label).text;

        string[] RowNames => Rows.Select(r => Text(r, "party-row-name")).ToArray();

        VisualElement Row(string name)
        {
            VisualElement row = Rows.FirstOrDefault(r => Text(r, "party-row-name") == name);
            Assert.IsNotNull(row, $"sem a linha '{name}' em: {string.Join(" | ", RowNames)}");
            return row;
        }

        void AssertFriend(string name, bool online)
        {
            VisualElement row = Row(name);
            Assert.IsTrue(row.ClassListContains("party-row--friend"), name);
            Assert.AreEqual(online, row.ClassListContains("party-row--online"), name);
            VisualElement mark = row.Q("party-row-mark");
            Assert.AreEqual(online, mark.ClassListContains("party-row__mark--online"), name);
            Assert.AreEqual(!online, mark.ClassListContains("party-row__mark--offline"), name);
        }

        // O clickCount é o que o UI Toolkit dá ao segundo clique de um duplo clique, como nas outras janelas.
        IEnumerator ClickRow(string name, int clickCount)
        {
            VisualElement row = Row(name);
            var mouse = new Event
            {
                type = EventType.MouseDown, button = 0, clickCount = clickCount, mousePosition = row.worldBound.center,
            };
            using (PointerDownEvent down = PointerDownEvent.GetPooled(mouse))
            {
                down.target = row;
                row.SendEvent(down);
            }
            mouse.type = EventType.MouseUp;
            using (PointerUpEvent up = PointerUpEvent.GetPooled(mouse))
            {
                up.target = row;
                row.SendEvent(up);
            }
            yield return Frames();
        }

        IEnumerator DoubleClickRow(string name)
        {
            yield return ClickRow(name, 1);
            yield return ClickRow(name, 2);
        }

        bool IsTalking => Conversation()?.IsOpen ?? false;

        void AssertTalkingWith(string name)
        {
            Assert.IsTrue(IsTalking, "a conversa 1:1 aberta");
            StringAssert.Contains(name, Conversation().Q<Label>("window-title").text);
        }

        // ---- skill ----

        OwnSkillUse Use => _rig.World.Session.SkillUse;

        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        // Um SKILL_LIST com Heal: inf de suporte, 15 SP, alcance 9, nome vazio.
        void LearnHeal() => _rig.Client.Deliver(new SKILL_LIST(Hex(
            Le16(Heal) + Le(0x10) + Le16(HealLevel) + Le16(15) + Le16(9) + new string('0', 48) + "00")));

        void ArmHeal() => Assert.AreEqual(SkillUseResult.Armed, Use.Choose(Heal));

        // O Bob ao lado do próprio (150,200): ao alcance, o uso sai no clique.
        void SpawnBob() => _rig.World.Session.Model.Upsert(BobId, EntityKind.Player, new EntityLook(), 151, 200, 200,
            UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);

        // ---- servidor ----

        static string Name(string s, int bytes = 24) => Chars(s).PadRight(bytes * 2, '0');

        // No fio: líder 0 = sim; offline 1 = sim.
        static string Member(uint aid, uint cid, string name, string map, bool leader, bool online) =>
            Le(aid) + Le(cid) + Name(name) + Name(map, 16) + (leader ? "00" : "01") + (online ? "00" : "01") + Le16(7) + Le16(50);

        // O próprio, líder, e o Bob.
        void TwoMembers(bool bobOnline = true) => _rig.Client.Deliver(new PARTY_LIST(Hex(Name(PartyName) +
            Member(_rig.OwnId, OwnCharId, "One", "prontera.gat", true, true) +
            Member(BobId, BobCharId, BobName, "geffen.gat", false, bobOnline))));

        void Hp(uint aid, int hp, int maxHp) => _rig.Client.Deliver(new PARTY_HP(Hex(Le(aid) + Le((uint)hp) + Le((uint)maxHp))));

        void TwoFriends() => _rig.Client.Deliver(new FRIEND_LIST(Hex(
            Le(BobId) + Le(BobCharId) + Name(BobName) + Le(CarolId) + Le(CarolCharId) + Name(CarolName))));

        void FriendState(uint aid, uint cid, string name, bool online) =>
            _rig.Client.Deliver(new FRIEND_STATE(Hex(Le(aid) + Le(cid) + (online ? "00" : "01") + Name(name))));
    }
}
