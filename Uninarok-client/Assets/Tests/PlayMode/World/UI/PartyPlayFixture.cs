using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 (plano §6; T5.2, T6.1): o que os testes da janela de grupo e amigos têm em comum. O PartyBinder é achado por
    // nome, por reflexão, e montado com os membros World, Ui, Root, Input, Chat, WindowTree, RowTree,
    // ConfigTree, ContactsTree, Style e Skin.
    public abstract class PartyPlayFixture : ChatPlayFixture
    {
        protected const string PartyName = "Grupo", BobName = "Bob", CarolName = "Carol";
        protected const uint OwnCharId = 140593, BobId = PlayerId, BobCharId = 150002, CarolId = 2000004, CarolCharId = 150003;

        static readonly string[] PartyIntKeys =
            { "Uninarok.party.tab", "Uninarok.party.columns", "Uninarok.party.rows", "Uninarok.party.locked" };
        protected const string PositionKey = "Uninarok.UI.Window.party";
        // SPEC-0031 FR-25: o registro das mini-janelas do personagem do teste.
        protected static string MiniKey => "Uninarok.party.mini." + OwnCharId;

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        readonly List<Action> _restoreParty = new List<Action>();
        protected GameObject _partyObject;
        protected MonoBehaviour _party;
        protected UiRoot _partyRoot;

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
            if (PlayerPrefs.HasKey(MiniKey))
            {
                string mini = PlayerPrefs.GetString(MiniKey);
                _restoreParty.Add(() => PlayerPrefs.SetString(MiniKey, mini));
            }
            PlayerPrefs.DeleteKey(MiniKey);
        }

        // Roda antes do TearDownChat da base: o binder lê a sessão a cada frame.
        [UnityTearDown]
        public IEnumerator TearDownParty()
        {
            if (_partyObject != null) Object.Destroy(_partyObject);
            yield return null;
            foreach (string key in PartyIntKeys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(PositionKey);
            PlayerPrefs.DeleteKey(MiniKey);
            foreach (Action restore in _restoreParty) restore();
        }

        // ---- montagem ----

        protected IEnumerator InGameWithParty()
        {
            // O nome que o TwoMembers e a saída do grupo dão ao próprio personagem.
            _rig.CharacterName = "One";
            yield return InGameWithChat();
            _partyRoot = _root;
            yield return AddParty();
        }

        protected IEnumerator AddParty()
        {
            Type type = typeof(UiWorldBinder).Assembly.GetType("Uninarok.World.UI.Social.PartyBinder");
            Assert.IsNotNull(type, "sem o tipo Uninarok.World.UI.Social.PartyBinder");
            // SPEC-0024 FR-16: as teclas vêm do KeyBindings do mundo; sem o GameOptionsBinder na cena, o teste põe as dele.
            if (_rig.World.Keys == null) _rig.World.Keys = new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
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
            SetMember(_party, "ConfigTree", Load<VisualTreeAsset>("Assets/UI/Social/PartyConfigWindow.uxml"));
            SetIfPresent("ContactsTree", Load<VisualTreeAsset>("Assets/UI/Social/PartyContactsWindow.uxml"));
            SetIfPresent("MiniTree", Load<VisualTreeAsset>("Assets/UI/Social/PartyMini.uxml"));
            SetIfPresent("Style", Load<StyleSheet>("Assets/UI/Social/Party.uss"));
            SetIfPresent("Skin", Load<ScriptableObject>("Assets/Data/UI/PartySkin.asset"));
            _partyObject.SetActive(true);
            yield return Frames(8);
            _rig.Client.ClearRecords();
        }

        protected static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        protected void SetIfPresent(string name, object value)
        {
            var field = _party.GetType().GetField(name);
            if (field != null) field.SetValue(_party, value);
        }

        // ---- janela ----

        protected UiWindow PartyWindow => _partyRoot.HudLayer.parent.Q<UiWindow>("party");
        protected bool IsOpen => PartyWindow != null && PartyWindow.IsOpen;
        protected string Title => PartyWindow.Q<Label>("window-title").text;
        protected float ListHeight => PartyWindow.Q("party-list").layout.height;

        protected IEnumerator Open()
        {
            if (!IsOpen) Call(_party, "Toggle");
            yield return Frames(5);
            Assert.IsTrue(IsOpen, "a janela 'party' aberta");
        }

        protected IEnumerator ShowTab(string button)
        {
            yield return Click(PartyWindow.Q<Button>(button));
            yield return Frames(5);
        }

        protected static bool Shown(VisualElement element)
        {
            for (VisualElement e = element; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        protected List<VisualElement> Rows => PartyWindow.Q("party-list").Query<VisualElement>("party-row").ToList().Where(Shown).ToList();

        protected static string Text(VisualElement row, string label) => row.Q<Label>(label).text;

        protected string[] RowNames => Rows.Select(r => Text(r, "party-row-name")).ToArray();

        protected VisualElement Row(string name)
        {
            VisualElement row = Rows.FirstOrDefault(r => Text(r, "party-row-name") == name);
            Assert.IsNotNull(row, $"sem a linha '{name}' em: {string.Join(" | ", RowNames)}");
            return row;
        }

        // O clickCount é o que o UI Toolkit dá ao segundo clique de um duplo clique, como nas outras janelas.
        protected IEnumerator ClickRow(string name, int clickCount)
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

        protected IEnumerator DoubleClickRow(string name)
        {
            yield return ClickRow(name, 1);
            yield return ClickRow(name, 2);
        }

        protected bool IsTalking => Conversation()?.IsOpen ?? false;

        protected void AssertTalkingWith(string name)
        {
            Assert.IsTrue(IsTalking, "a conversa 1:1 aberta");
            StringAssert.Contains(name, Conversation().Q<Label>("window-title").text);
        }

        // ---- servidor ----

        protected static string Name(string s, int bytes = 24) => Chars(s).PadRight(bytes * 2, '0');

        protected static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        // No fio: líder 0 = sim; offline 1 = sim.
        protected static string Member(uint aid, uint cid, string name, string map, bool leader, bool online) =>
            Le(aid) + Le(cid) + Name(name) + Name(map, 16) + (leader ? "00" : "01") + (online ? "00" : "01") + Le16(7) + Le16(50);

        // O próprio e o Bob; um dos dois é o líder.
        protected void TwoMembers(bool bobOnline = true, bool ownLeader = true) => _rig.Client.Deliver(new PARTY_LIST(Hex(Name(PartyName) +
            Member(_rig.OwnId, OwnCharId, "One", "prontera.gat", ownLeader, true) +
            Member(BobId, BobCharId, BobName, "geffen.gat", !ownLeader, bobOnline))));

        protected void Hp(uint aid, int hp, int maxHp) => _rig.Client.Deliver(new PARTY_HP(Hex(Le(aid) + Le((uint)hp) + Le((uint)maxHp))));

        protected void TwoFriends() => _rig.Client.Deliver(new FRIEND_LIST(Hex(
            Le(BobId) + Le(BobCharId) + Name(BobName) + Le(CarolId) + Le(CarolCharId) + Name(CarolName))));

        protected void FriendState(uint aid, uint cid, string name, bool online) =>
            _rig.Client.Deliver(new FRIEND_STATE(Hex(Le(aid) + Le(cid) + (online ? "00" : "01") + Name(name))));
    }
}
