using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio.Testing;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-16, FR-17 (plano §4.8, §6): cada consumidor de tecla de atalho obedece ao KeyBindings. A tecla padrão e a
    // remapeada agem, e a antiga deixa de agir. Um bloco por binder: este arquivo cresce com os consumidores seguintes (T5.5 a
    // T5.9). Aqui: o HotbarBinder (slots 1 a 36, F1 a F9 e o ciclo de visibilidade), com o teclado do Input System.
    public class ConsumerKeyTests : InputTestFixture
    {
        sealed class MemoryPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = 1;
            public HotbarHidden Hidden { get; set; }
        }

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        const int Bash = 5, Heal = 28;

        static readonly string[] PositionKeys =
            { "Uninarok.UI.Window." + HotbarView.BarsId, "Uninarok.UI.Window." + HotbarView.ExtrasId,
              "Uninarok.UI.Window.party", "Uninarok.UI.Window." + BasicInfoView.PositionId };

        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        readonly List<GameObject> _objects = new List<GameObject>();
        GameObject _go;
        UiRoot _root;
        UiWorldBinder _ui;
        HotbarBinder _binder;
        Keyboard _keyboard;
        KeyBindings _keys;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSession _session;
        SkillDatabase _db;

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            foreach (string key in PositionKeys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPositions[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            _keyboard = InputSystem.AddDevice<Keyboard>();

            _go = new GameObject("Consumer Key UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _root.settings = Make<UiSettings>();
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDownConsumers()
        {
            foreach (var go in _objects) UnityEngine.Object.Destroy(go);
            _objects.Clear();
            UnityEngine.Object.Destroy(_go);
            yield return null;
            _session?.Dispose();
            _flow?.Dispose();
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
            foreach (string key in PositionKeys)
            {
                if (_savedPositions.TryGetValue(key, out string value)) PlayerPrefs.SetString(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(a);
            _created.Add(a);
            return a;
        }

        SkillDatabase BuildDb()
        {
            var sp = new[] { 8, 8, 8, 8, 8, 15, 15, 15, 15, 15 };
            SkillRecord Record(int id) => new SkillRecord
            {
                Id = id, IdName = "SK_" + id, Names = new[] { "n" + id, "n" + id, "n" + id, "n" + id }, MaxLevel = 10,
                FirstSp = 0, SpCount = sp.Length,
            };
            var records = new[] { Record(Bash), Record(Heal) };
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c => { c.Skills = records; c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; c.SpAmounts = sp; }),
                Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; }),
                Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; }),
                Make<SkillEffectAsset>(s =>
                {
                    s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                    s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
                }),
                Make<SkillMessageAsset>(g => g.Messages = new SkillMessage[0]),
                Make<SkillConstantsAsset>(k => k.Constants = new SkillConstant[0]));
        }

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        static byte[] Character()
        {
            var c = new CharInfo
            {
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = 4, Hair = 5,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

        // Bash no slot 0 (tecla 1 e F1) e Heal no slot 1 (tecla 2 e F2).
        void BuildSession()
        {
            _client = new FakeNetworkClient();
            _local = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, _local, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _clock = new ServerClock(_local);
            _session = new WorldSession(_client, _flow, _clock, Make<WorldSettings>());

            _flow.StartLogin("u", "p");
            _client.RaiseConnected(ConnectionRole.Login);
            _client.Deliver(TestPackets.AcceptLogin(TestPackets.ServerEntry(new byte[] { 10, 0, 0, 1 }, 6121, "First")));
            _flow.SelectServer(0);
            _client.RaiseConnected(ConnectionRole.Character);
            _client.Deliver(TestPackets.CharacterData(Character()));
            _client.Deliver(TestPackets.PinLoginState(0));
            _flow.SelectCharacter(0);
            _client.Deliver(TestPackets.MapAccepted(140593, "prontera.gat", new byte[] { 10, 0, 0, 2 }, 6122));
            _client.RaiseConnected(ConnectionRole.Map);
            _client.Deliver(TestPackets.AuthenticationAccepted());
            _session.BeginMap(new OpenGrid());
            _flow.MapLoaded();

            _db = BuildDb();
            _session.UseSkills(Make<SkillSettings>(), _db, new FakeSoundCentre());
            var skills = new StringBuilder();
            foreach (var (id, level) in new[] { (Bash, 10), (Heal, 7) })
                skills.Append(Le16(id)).Append(Le(1u)).Append(Le16(level)).Append(Le16(15)).Append(Le16(9)).Append('0', 48).Append("00");
            _client.Deliver(new SKILL_LIST(Hex(skills.ToString())));

            var entries = new HotkeyEntry[HOTKEY_LIST.Entries];
            entries[0] = new HotkeyEntry(HotkeyEntry.TypeSkill, Bash, 10);
            entries[1] = new HotkeyEntry(HotkeyEntry.TypeSkill, Heal, 7);
            var tab = new StringBuilder("00").Append(Le16(0));
            foreach (var e in entries) tab.Append($"{e.Type:X2}").Append(Le(e.Id)).Append(Le16(e.Count));
            _client.Deliver(new HOTKEY_LIST(Hex(tab.ToString())));
        }

        GameObject TestObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _objects.Add(go);
            return go;
        }

        IEnumerator StartHotbar()
        {
            BuildSession();
            _keys = new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());

            _ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, true);

            _binder = TestObject("Hotbar Binder").AddComponent<HotbarBinder>();
            _binder.Ui = _ui;
            _binder.Root = _root;
            _binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            _binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml");
            _binder.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml");
            _binder.Skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
            _binder.UseSources(_session, _db, _clock, null, new MemoryPrefs(), _keys);
            _binder.gameObject.SetActive(true);
            yield return InputFrames();
        }

        // No InputTestFixture só há um quadro de input quando o teste pede.
        static IEnumerator InputFrames(int n = 3)
        {
            for (int i = 0; i < n; i++)
            {
                InputSystem.Update();
                yield return null;
            }
        }

        // Aperta e solta a tecla; confere a skill armada no quadro do aperto (0: nada).
        IEnumerator Tap(ButtonControl key, int expectedSkill)
        {
            _session.SkillUse.Cancel();
            Press(key);
            yield return null;
            Assert.AreEqual(expectedSkill, _session.SkillUse.ArmedSkill, key.name);
            yield return InputFrames(1);
            Release(key);
            yield return InputFrames(1);
        }

        // Aperta e solta a tecla; confere as linhas visíveis das barras.
        IEnumerator TapRows(ButtonControl key, int expectedRows)
        {
            Press(key);
            yield return null;
            yield return InputFrames(1);
            Release(key);
            yield return InputFrames(1);
            Assert.AreEqual(expectedRows, _binder.Model.Rows, key.name);
        }

        // ---- HotbarBinder: slots (FR-16) ----

        [UnityTest]
        public IEnumerator HotbarSlot_DefaultKey_UsesTheSkill()
        {
            yield return StartHotbar();

            yield return Tap(_keyboard.digit1Key, Bash);
            yield return Tap(_keyboard.digit2Key, Heal);
            yield return Tap(_keyboard.digit3Key, 0);   // slot vazio
        }

        [UnityTest]
        public IEnumerator HotbarSlot_RemappedKey_UsesTheSkill_AndTheOldOneStops()
        {
            yield return StartHotbar();
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.BarSlot(0), new KeyChord(Key.P)));

            yield return Tap(_keyboard.pKey, Bash);
            yield return Tap(_keyboard.digit1Key, 0);
            yield return Tap(_keyboard.digit2Key, Heal);   // os outros slots não mudam
        }

        [UnityTest]
        public IEnumerator HotbarSlot_AltChord_NeedsTheModifier()
        {
            yield return StartHotbar();
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.BarSlot(0), new KeyChord(Key.Semicolon, alt: true)));

            yield return Tap(_keyboard.semicolonKey, 0);   // sem Alt, a combinação não casa
            Press(_keyboard.leftAltKey);
            yield return InputFrames(1);
            yield return Tap(_keyboard.semicolonKey, Bash);
            Release(_keyboard.leftAltKey);
            yield return InputFrames(1);
        }

        // ---- HotbarBinder: F1 a F9 (FR-16) ----

        [UnityTest]
        public IEnumerator HotbarFunction_DefaultKey_UsesTheSkill()
        {
            yield return StartHotbar();

            yield return Tap(_keyboard.f1Key, Bash);
            yield return Tap(_keyboard.f2Key, Heal);
        }

        [UnityTest]
        public IEnumerator HotbarFunction_RemappedKey_UsesTheSkill_AndTheOldOneStops()
        {
            yield return StartHotbar();
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.BarFunction(1), new KeyChord(Key.Semicolon)));

            yield return Tap(_keyboard.semicolonKey, Heal);
            yield return Tap(_keyboard.f2Key, 0);
            yield return Tap(_keyboard.f1Key, Bash);
        }

        // ---- HotbarBinder: ciclo de visibilidade (FR-16) ----

        [UnityTest]
        public IEnumerator HotbarCycle_DefaultAndRemappedKey_Cycle_AndTheOldOneStops()
        {
            yield return StartHotbar();
            Assert.AreEqual(1, _binder.Model.Rows);

            yield return TapRows(_keyboard.f12Key, 2);
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.BarCycle, new KeyChord(Key.Semicolon)));

            yield return TapRows(_keyboard.f12Key, 2);   // a antiga não cicla
            yield return TapRows(_keyboard.semicolonKey, 3);
        }

        // ---- janelas: Status, Equipamentos, Inventário e Skills (FR-16) ----

        sealed class MemoryStatusPrefs : IStatusPrefs
        {
            public bool Collapsed { get; set; }
            public bool TalentsExpanded { get; set; }
        }

        sealed class MemoryEquipmentPrefs : IEquipmentPrefs
        {
            public int Tab { get; set; }
            public bool Collapsed { get; set; }
        }

        sealed class MemoryInventoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        sealed class MemoryLevelStore : ISkillLevelStore
        {
            public void Load(int characterId, Dictionary<int, int> levels) => levels.Clear();
            public void Save(int characterId, Dictionary<int, int> levels) { }
        }

        StatusBinder _status;
        EquipmentBinder _equipment;
        InventoryBinder _inventory;
        SkillWindowBinder _skills;

        T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);

        // Os quatro binders com as fontes dos testes e o mesmo KeyBindings; o teclado é o real do Input System.
        IEnumerator StartWindows()
        {
            BuildSession();
            _keys = new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());

            _ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, true);

            GameObject go = TestObject("Status Binder");
            _status = go.AddComponent<StatusBinder>();
            _status.Root = _root;
            _status.Style = Load<StyleSheet>("Assets/UI/Status/Status.uss");
            _status.Skin = Load<StatusSkin>("Assets/Data/UI/StatusSkin.asset");
            _status.WindowTree = Load<VisualTreeAsset>("Assets/UI/Status/StatusWindow.uxml");
            _status.UseSources(_session, null, () => true, new MemoryStatusPrefs(), _keys);
            go.SetActive(true);

            go = TestObject("Equipment Binder");
            _equipment = go.AddComponent<EquipmentBinder>();
            _equipment.Root = _root;
            _equipment.Style = Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss");
            _equipment.Skin = Load<EquipmentSkin>("Assets/Data/UI/EquipmentSkin.asset");
            _equipment.WindowTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipmentWindow.uxml");
            _equipment.UseSources(_session, null, () => true, new MemoryEquipmentPrefs(),
                new ItemDatabase(Make<ItemTableAsset>(t => t.Records = new ItemTableAsset.Record[0])), _keys);
            go.SetActive(true);

            go = TestObject("Inventory Binder");
            _inventory = go.AddComponent<InventoryBinder>();
            _inventory.Root = _root;
            _inventory.Style = Load<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            _inventory.WindowTree = Load<VisualTreeAsset>("Assets/UI/Inventory/InventoryWindow.uxml");
            _inventory.SlotTree = Load<VisualTreeAsset>("Assets/UI/Inventory/InventorySlot.uxml");
            _inventory.DescriptionTree = Load<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionWindow.uxml");
            _inventory.DescriptionLineTree = Load<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionLine.uxml");
            _inventory.IdentifyTree = Load<VisualTreeAsset>("Assets/UI/Inventory/IdentifyWindow.uxml");
            _inventory.IdentifyRowTree = Load<VisualTreeAsset>("Assets/UI/Inventory/IdentifyRow.uxml");
            _inventory.Skin = Load<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            _inventory.UseSources(_session, null, () => true, new MemoryInventoryPrefs(),
                new ItemDatabase(Make<ItemTableAsset>(t => t.Records = new ItemTableAsset.Record[0])), _keys);
            go.SetActive(true);

            go = TestObject("Skill Window Binder");
            _skills = go.AddComponent<SkillWindowBinder>();
            _skills.Style = Load<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            _skills.WindowTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml");
            _skills.CellTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml");
            _skills.RowTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml");
            _skills.DescriptionTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionWindow.uxml");
            _skills.DescriptionLineTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionLine.uxml");
            _skills.CastTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillCastWindow.uxml");
            _skills.CastRowTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillCastRow.uxml");
            _skills.SkillSkin = Load<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            _skills.UseSources(_session, _db, _clock, _root.Windows, _root.skin, null, () => true, new MemoryLevelStore(), _keys);
            go.SetActive(true);
            yield return InputFrames();
        }

        bool StatusOpen => _status.View != null && _status.View.Window.IsOpen;
        bool EquipmentOpen => _equipment.View != null && _equipment.View.Window.IsOpen;

        // Aperta o modificador (se há), aperta e solta a tecla, solta o modificador; devolve a janela aberta ou fechada ao fim.
        IEnumerator TapChord(ButtonControl key, ButtonControl modifier)
        {
            if (modifier != null)
            {
                Press(modifier);
                yield return InputFrames(1);
            }
            Press(key);
            yield return null;
            yield return InputFrames(1);
            Release(key);
            yield return InputFrames(1);
            if (modifier == null) yield break;
            Release(modifier);
            yield return InputFrames(1);
        }

        [UnityTest]
        public IEnumerator Status_DefaultKey_Toggles_AndRemappedReplacesIt()
        {
            yield return StartWindows();

            yield return TapChord(_keyboard.aKey, _keyboard.leftAltKey);
            Assert.IsTrue(StatusOpen, "Alt+A abre");
            yield return TapChord(_keyboard.aKey, _keyboard.leftAltKey);
            Assert.IsFalse(StatusOpen, "Alt+A fecha");

            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Status, new KeyChord(Key.Semicolon, alt: true)));
            yield return TapChord(_keyboard.aKey, _keyboard.leftAltKey);
            Assert.IsFalse(StatusOpen, "a antiga não abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(StatusOpen, "a nova abre");
        }

        [UnityTest]
        public IEnumerator Equipment_DefaultKey_Toggles_AndRemappedReplacesIt()
        {
            yield return StartWindows();

            yield return TapChord(_keyboard.qKey, _keyboard.leftAltKey);
            Assert.IsTrue(EquipmentOpen, "Alt+Q abre");
            yield return TapChord(_keyboard.qKey, _keyboard.leftAltKey);
            Assert.IsFalse(EquipmentOpen, "Alt+Q fecha");

            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Equipment, new KeyChord(Key.Semicolon, alt: true)));
            yield return TapChord(_keyboard.qKey, _keyboard.leftAltKey);
            Assert.IsFalse(EquipmentOpen, "a antiga não abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(EquipmentOpen, "a nova abre");
        }

        [UnityTest]
        public IEnumerator Inventory_BothDefaultKeys_Toggle()
        {
            yield return StartWindows();

            yield return TapChord(_keyboard.eKey, _keyboard.leftAltKey);
            Assert.IsTrue(_inventory.IsOpen, "Alt+E abre");
            yield return TapChord(_keyboard.eKey, _keyboard.leftCtrlKey);
            Assert.IsFalse(_inventory.IsOpen, "Ctrl+E fecha");
            yield return TapChord(_keyboard.eKey, _keyboard.leftCtrlKey);
            Assert.IsTrue(_inventory.IsOpen, "Ctrl+E abre");
        }

        [UnityTest]
        public IEnumerator Inventory_RemappedKeys_ReplaceEachOne_Independently()
        {
            yield return StartWindows();
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Inventory, new KeyChord(Key.Semicolon, alt: true)));

            yield return TapChord(_keyboard.eKey, _keyboard.leftAltKey);
            Assert.IsFalse(_inventory.IsOpen, "a antiga Alt+E não abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(_inventory.IsOpen, "Alt+P abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsFalse(_inventory.IsOpen);

            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.InventoryAlt, new KeyChord(Key.Semicolon, ctrl: true)));
            yield return TapChord(_keyboard.eKey, _keyboard.leftCtrlKey);
            Assert.IsFalse(_inventory.IsOpen, "a antiga Ctrl+E não abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftCtrlKey);
            Assert.IsTrue(_inventory.IsOpen, "Ctrl+P abre");
        }

        [UnityTest]
        public IEnumerator Skills_DefaultKey_Toggles_AndRemappedReplacesIt()
        {
            yield return StartWindows();

            yield return TapChord(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsTrue(_skills.IsOpen, "Alt+S abre");
            yield return TapChord(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsFalse(_skills.IsOpen, "Alt+S fecha");

            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Skills, new KeyChord(Key.Semicolon, alt: true)));
            yield return TapChord(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsFalse(_skills.IsOpen, "a antiga não abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(_skills.IsOpen, "a nova abre");
        }

        // ---- PartyBinder e BasicInfoBinder (FR-16, FR-17) ----

        sealed class MemoryBasicInfoPrefs : IBasicInfoPrefs
        {
            public bool Compact { get; set; }
            public bool MenuOpen { get; set; } = true;
        }

        WorldBootstrap _world;
        Uninarok.World.UI.Social.PartyBinder _party;
        BasicInfoBinder _basicInfo;
        FakeNetworkClient _worldClient;
        FakeClock _worldLocal;
        NetworkFlow _worldFlow;

        // O PartyBinder lê a sessão e as teclas do WorldBootstrap; uma sessão sem login basta para abrir a janela.
        IEnumerator StartParty()
        {
            _keys = new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
            _worldClient = new FakeNetworkClient();
            _worldLocal = new FakeClock { NowMs = 1_000 };
            _worldFlow = new NetworkFlow(_worldClient, _worldLocal, new NetworkSettings(),
                new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            GameObject go = TestObject("World");
            _world = go.AddComponent<WorldBootstrap>();
            _world.Settings = Make<WorldSettings>();
            _world.Connect(_worldClient, _worldFlow, _worldLocal);
            _world.Keys = _keys;
            go.SetActive(true);

            _ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, true);

            go = TestObject("Party Binder");
            _party = go.AddComponent<Uninarok.World.UI.Social.PartyBinder>();
            _party.World = _world;
            _party.Ui = _ui;
            _party.Root = _root;
            _party.WindowTree = Load<VisualTreeAsset>("Assets/UI/Social/PartyWindow.uxml");
            _party.RowTree = Load<VisualTreeAsset>("Assets/UI/Social/PartyRow.uxml");
            _party.ConfigTree = Load<VisualTreeAsset>("Assets/UI/Social/PartyConfigWindow.uxml");
            _party.Style = Load<StyleSheet>("Assets/UI/Social/Party.uss");
            _party.Skin = Load<Uninarok.World.UI.Social.PartySkin>("Assets/Data/UI/PartySkin.asset");
            go.SetActive(true);
            yield return InputFrames();
        }

        [UnityTest]
        public IEnumerator Party_DefaultKeys_OpenTheTabs_AndRemappedReplaceThem()
        {
            yield return StartParty();

            yield return TapChord(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsTrue(_party.IsOpen, "Alt+Z abre");
            yield return TapChord(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsFalse(_party.IsOpen, "Alt+Z fecha");
            yield return TapChord(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsTrue(_party.IsOpen, "Alt+H abre os amigos");
            yield return TapChord(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsFalse(_party.IsOpen, "Alt+H fecha");

            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Party, new KeyChord(Key.Semicolon, alt: true)));
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Friends, new KeyChord(Key.Semicolon, ctrl: true)));
            yield return TapChord(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsFalse(_party.IsOpen, "a antiga Alt+Z não abre");
            yield return TapChord(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsFalse(_party.IsOpen, "a antiga Alt+H não abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(_party.IsOpen, "a nova do grupo abre");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsFalse(_party.IsOpen);
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftCtrlKey);
            Assert.IsTrue(_party.IsOpen, "a nova dos amigos abre");
        }

        [UnityTest]
        public IEnumerator Party_AltGr_DoesNotOpen()
        {
            yield return StartParty();

            Press(_keyboard.leftAltKey);
            Press(_keyboard.leftCtrlKey);
            yield return InputFrames(1);
            yield return TapChord(_keyboard.zKey, null);
            Release(_keyboard.leftCtrlKey);
            Release(_keyboard.leftAltKey);
            yield return InputFrames(1);
            Assert.IsFalse(_party.IsOpen, "Alt+Ctrl+Z não casa com Alt+Z");
        }

        IEnumerator StartBasicInfo()
        {
            yield return StartParty();
            GameObject go = TestObject("BasicInfo Binder");
            _basicInfo = go.AddComponent<BasicInfoBinder>();
            _basicInfo.World = _world;
            _basicInfo.Root = _root;
            _basicInfo.Style = Load<StyleSheet>("Assets/UI/BasicInfo/BasicInfo.uss");
            _basicInfo.Skin = Load<BasicInfoSkin>("Assets/Data/UI/BasicInfoSkin.asset");
            _basicInfo.WindowTree = Load<VisualTreeAsset>("Assets/UI/BasicInfo/BasicInfo.uxml");
            _basicInfo.Party = _party;
            _basicInfo.UseSources(_world.Session, null, () => true, () => true, new MemoryBasicInfoPrefs(), null, _keys);
            go.SetActive(true);
            yield return InputFrames();
        }

        string PartyButtonTooltip => _root.HudLayer.Q<Button>("menu-party").tooltip;

        [UnityTest]
        public IEnumerator BasicInfo_DefaultKey_TogglesTheForm_AndRemappedReplacesIt()
        {
            yield return StartBasicInfo();
            Assert.IsFalse(_basicInfo.Model.Compact);

            yield return TapChord(_keyboard.vKey, _keyboard.leftAltKey);
            Assert.IsTrue(_basicInfo.Model.Compact, "Alt+V compacta");
            yield return TapChord(_keyboard.vKey, _keyboard.leftAltKey);
            Assert.IsFalse(_basicInfo.Model.Compact, "Alt+V volta");

            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.BasicInfo, new KeyChord(Key.Semicolon, alt: true)));
            yield return TapChord(_keyboard.vKey, _keyboard.leftAltKey);
            Assert.IsFalse(_basicInfo.Model.Compact, "a antiga não age");
            yield return TapChord(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(_basicInfo.Model.Compact, "a nova age");
        }

        [UnityTest]
        public IEnumerator BasicInfo_MenuButtonLabel_FollowsTheKeyBindings()
        {
            yield return StartBasicInfo();
            StringAssert.Contains("(" + _keys.Label(KeyActions.Party) + ")", PartyButtonTooltip);
            StringAssert.Contains("(Alt+Z)", PartyButtonTooltip);

            _keys.Assign(KeyActions.Party, new KeyChord(Key.Semicolon, alt: true));
            yield return InputFrames(2);
            StringAssert.Contains("(" + _keys.Label(KeyActions.Party) + ")", PartyButtonTooltip);
            StringAssert.DoesNotContain("Alt+Z", PartyButtonTooltip);
        }

        // ---- HotbarBinder: rótulo do tooltip (FR-17) ----

        [UnityTest]
        public IEnumerator HotbarLabel_FollowsTheKeyBindings_AndExtrasHaveNone()
        {
            yield return StartHotbar();
            Assert.AreEqual("1", _binder.View.KeyLabel(0));
            Assert.AreEqual("Q", _binder.View.KeyLabel(9));
            Assert.IsNull(_binder.View.KeyLabel(OwnHotkeys.FirstExtra), "os extras não têm tecla");

            _keys.Assign(KeyActions.BarSlot(0), new KeyChord(Key.Semicolon, alt: true));
            yield return InputFrames(2);
            Assert.AreEqual(new KeyChord(Key.Semicolon, alt: true).ToString(), _binder.View.KeyLabel(0));
        }
    }
}
