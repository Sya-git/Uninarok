using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Unity.Collections;
using Uninarok.Audio.Testing;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Data;
using Uninarok.Networking.Tests;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0025 FR-7 a FR-9 (PLAN-0025 4.4 a 4.6, 6): o menu do jogo com o BasicInfoBinder e os binders de verdade das janelas
    // Atributos, Equipamentos, Inventário e Skills, sem servidor. As preferências do menu são as do PlayerPrefs, para que
    // "lembrado" valha de verdade; o que o computador tinha é devolvido no fim. InputTestFixture: o mouse real de quem roda os
    // testes não passa por cima dos botões.
    public class GameMenuPlayTests : InputTestFixture
    {
        const string PositionKey = "Uninarok.UI.Window." + BasicInfoView.PositionId;

        static readonly string[] PrefKeys = { PlayerPrefsBasicInfoPrefs.CompactKey, PlayerPrefsBasicInfoPrefs.MenuOpenKey };

        // A ordem da FR-7, linha a linha.
        static readonly string[] ButtonNames =
        {
            "status", "equipment", "inventory", "skills", "party",
            "guild", "quests", "map", "navigation", "options",
            "bank", "replay", "mail", "achievements", "tips",
            "cash-shop", "shortcuts", "attendance", "adventurer-agency", "reputation",
            "probabilities",
        };

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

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

        GameObject _go;
        UiRoot _root;
        WorldSession _session;
        NetworkFlow _flow;
        FakeNetworkClient _client;
        ServerClock _clock;
        SkillDatabase _db;
        StatusBinder _status;
        EquipmentBinder _equipment;
        InventoryBinder _inventory;
        SkillWindowBinder _skills;
        string _savedPosition;
        readonly Dictionary<string, object> _savedPrefs = new Dictionary<string, object>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _objects = new List<GameObject>();

        public override void Setup()
        {
            base.Setup();
            SaveOwnerPrefs();
            BuildUi();
            BuildSession();
        }

        [UnityTearDown]
        public IEnumerator TearDownMenu()
        {
            // Primeiro os binders, que leem a sessão a cada frame.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            RestoreOwnerPrefs();
        }

        // ---- preferências do dono ----

        // Guarda o que havia (inteiro nas preferências, texto na posição) e começa sem nada, como na primeira vez.
        void SaveOwnerPrefs()
        {
            _savedPrefs.Clear();
            foreach (string key in PrefKeys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    string text = PlayerPrefs.GetString(key);
                    _savedPrefs[key] = text.Length > 0 ? (object)text : PlayerPrefs.GetInt(key);
                }
                PlayerPrefs.DeleteKey(key);
            }
            _savedPosition = PlayerPrefs.HasKey(PositionKey) ? PlayerPrefs.GetString(PositionKey) : null;
            PlayerPrefs.DeleteKey(PositionKey);
        }

        void RestoreOwnerPrefs()
        {
            foreach (string key in PrefKeys)
            {
                PlayerPrefs.DeleteKey(key);
                if (!_savedPrefs.TryGetValue(key, out object value)) continue;
                if (value is string text) PlayerPrefs.SetString(key, text);
                else PlayerPrefs.SetInt(key, (int)value);
            }
            if (_savedPosition != null) PlayerPrefs.SetString(PositionKey, _savedPosition);
            else PlayerPrefs.DeleteKey(PositionKey);
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        void BuildUi()
        {
            _go = new GameObject("Game Menu UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = Load<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _root.settings = Make<UiSettings>();
            _root.skin = Load<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = Load<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = Load<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = Load<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);
        }

        // A sessão em jogo, com o próprio personagem num mapa e um catálogo de skills mínimo.
        void BuildSession()
        {
            _client = new FakeNetworkClient();
            var local = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, local, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _clock = new ServerClock(local);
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
            _client.ClearRecords();
        }

        static byte[] Character()
        {
            var c = new CharInfo
            {
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = 0, Hair = 5,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

        // Só o Noviço, sem skills: basta para a janela abrir.
        SkillDatabase BuildDb()
        {
            var catalog = Make<SkillCatalogAsset>();
            catalog.Skills = new SkillRecord[0];
            catalog.Jobs = new[] { new JobRecord { Job = 0, Name = "Novice", Parent = -1, Covered = true } };
            catalog.SkillIdsByJob = new int[0];
            catalog.SkillSlotsByJob = new int[0];
            catalog.Prerequisites = new SkillPrerequisite[0];
            catalog.SpAmounts = new int[0];
            var motion = Make<SkillMotionAsset>();
            motion.Rows = new SkillMotionRow[0];
            motion.Defaults = new SkillMotion[3];
            var effects = Make<EffectTableAsset>();
            effects.Entries = new EffectEntry[0];
            effects.Parts = new EffectPart[0];
            effects.Names = new EffectNameId[0];
            var skillEffects = Make<SkillEffectAsset>();
            skillEffects.Rows = new SkillEffectRow[0];
            skillEffects.Refs = new SkillEffectRef[0];
            skillEffects.GroundUnits = new GroundUnitEffect[0];
            skillEffects.CastAuraByElement = new int[10];
            skillEffects.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
            var messages = Make<SkillMessageAsset>();
            messages.Messages = new SkillMessage[0];
            var constants = Make<SkillConstantsAsset>();
            constants.Constants = new SkillConstant[0];
            return SkillDatabase.Create(catalog, motion, effects, skillEffects, messages, constants);
        }

        // Um binder desativado, para preencher os campos antes do Awake.
        T Inactive<T>() where T : MonoBehaviour
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            _objects.Add(go);
            return go.AddComponent<T>();
        }

        BasicInfoBinder StartMenu(bool skinned = true)
        {
            _status = Inactive<StatusBinder>();
            _status.Root = _root;
            _status.Style = Load<StyleSheet>("Assets/UI/Status/Status.uss");
            _status.Skin = Load<StatusSkin>("Assets/Data/UI/StatusSkin.asset");
            _status.WindowTree = Load<VisualTreeAsset>("Assets/UI/Status/StatusWindow.uxml");
            _status.UseSources(_session, null, () => true, new MemoryStatusPrefs());

            _equipment = Inactive<EquipmentBinder>();
            _equipment.Root = _root;
            _equipment.Style = Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss");
            _equipment.Skin = Load<EquipmentSkin>("Assets/Data/UI/EquipmentSkin.asset");
            _equipment.WindowTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipmentWindow.uxml");
            _equipment.UseSources(_session, null, () => true, new MemoryEquipmentPrefs(), null);

            _inventory = Inactive<InventoryBinder>();
            _inventory.Root = _root;
            _inventory.Style = Load<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            _inventory.Skin = Load<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            _inventory.WindowTree = Load<VisualTreeAsset>("Assets/UI/Inventory/InventoryWindow.uxml");
            _inventory.SlotTree = Load<VisualTreeAsset>("Assets/UI/Inventory/InventorySlot.uxml");
            _inventory.UseSources(_session, null, () => true, new MemoryInventoryPrefs(), null);

            _skills = Inactive<SkillWindowBinder>();
            _skills.Root = _root;
            _skills.Style = Load<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            _skills.SkillSkin = Load<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            _skills.WindowTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml");
            _skills.CellTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml");
            _skills.RowTree = Load<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml");
            _skills.UseSources(_session, _db, _clock, _root.Windows, _root.skin, null, () => true, new MemoryLevelStore());

            BasicInfoBinder menu = Inactive<BasicInfoBinder>();
            menu.Root = _root;
            menu.Style = Load<StyleSheet>("Assets/UI/BasicInfo/BasicInfo.uss");
            menu.Skin = skinned ? MenuSkin() : null;
            menu.WindowTree = Load<VisualTreeAsset>("Assets/UI/BasicInfo/BasicInfo.uxml");
            menu.Status = _status;
            menu.Equipment = _equipment;
            menu.Inventory = _inventory;
            menu.Skills = _skills;
            menu.UseSources(_session, null, () => true, () => true, new PlayerPrefsBasicInfoPrefs(), null);

            foreach (GameObject go in _objects) go.SetActive(true);
            return menu;
        }

        static BasicInfoSkin MenuSkin() => Load<BasicInfoSkin>("Assets/Data/UI/BasicInfoSkin.asset");

        // Como reabrir o jogo: outro UiRoot e outros binders.
        IEnumerator Restart()
        {
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return Frames();
            BuildUi();
        }

        // ---- ponteiro e consultas ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static void Pointer(VisualElement element, EventType type)
        {
            var source = new Event { type = type, button = 0, clickCount = 1, mousePosition = element.worldBound.center };
            using EventBase evt = type == EventType.MouseDown ? PointerDownEvent.GetPooled(source) : (EventBase)PointerUpEvent.GetPooled(source);
            evt.target = element;
            element.SendEvent(evt);
        }

        static IEnumerator Click(VisualElement element)
        {
            Pointer(element, EventType.MouseDown);
            Pointer(element, EventType.MouseUp);
            yield return Frames();
        }

        static void Enter(VisualElement element)
        {
            using PointerEnterEvent evt = PointerEnterEvent.GetPooled(
                new Event { type = EventType.MouseMove, mousePosition = element.worldBound.center });
            evt.target = element;
            element.SendEvent(evt);
        }

        static void Leave(VisualElement element)
        {
            using PointerLeaveEvent evt = PointerLeaveEvent.GetPooled(
                new Event { type = EventType.MouseMove, mousePosition = element.worldBound.center });
            evt.target = element;
            element.SendEvent(evt);
        }

        VisualElement Named(string name)
        {
            VisualElement element = _root.HudLayer.Q(name);
            Assert.IsNotNull(element, name);
            return element;
        }

        VisualElement Menu => Named("menu");
        Button MenuButton(string name) => (Button)Named("menu-" + name);

        static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        int OpenWindows() => _root.HudLayer.panel.visualTree.Query<UiWindow>().ToList().Count(w => w.IsOpen);

        // O botão abre a janela e, clicado de novo, fecha.
        IEnumerator AssertToggles(string name, System.Func<UiWindow> window)
        {
            yield return Click(MenuButton(name));
            Assert.IsNotNull(window(), name + ": sem janela");
            Assert.IsTrue(window().IsOpen, name + ": abre");
            Assert.AreEqual(1, OpenWindows(), name + ": só a própria janela");

            yield return Click(MenuButton(name));
            Assert.IsFalse(window().IsOpen, name + ": fecha");
        }

        // ---- FR-7 ----

        [UnityTest]
        public IEnumerator Arrow_HidesAndShowsTheMenu_OpenTheFirstTime()
        {
            StartMenu();
            yield return Frames();
            Assert.IsTrue(IsShown(Menu), "na primeira vez, aberto");

            yield return Click(Named("menu-arrow"));
            Assert.IsFalse(IsShown(Menu), "recolhido");
            Assert.IsTrue(IsShown(Named("menu-arrow")), "a seta continua");

            yield return Click(Named("menu-arrow"));
            Assert.IsTrue(IsShown(Menu), "aberto de novo");
        }

        [UnityTest]
        public IEnumerator MenuState_IsRememberedByANewBinder()
        {
            StartMenu();
            yield return Frames();
            yield return Click(Named("menu-arrow"));

            yield return Restart();
            StartMenu();
            yield return Frames();
            Assert.IsFalse(IsShown(Menu), "recolhido lembrado");

            yield return Click(Named("menu-arrow"));
            yield return Restart();
            StartMenu();
            yield return Frames();
            Assert.IsTrue(IsShown(Menu), "aberto lembrado");
        }

        [UnityTest]
        public IEnumerator Menu_HasThe21ButtonsInFiveColumns_InOrder()
        {
            StartMenu();
            yield return Frames();

            List<Button> buttons = Menu.Query<Button>().ToList();
            CollectionAssert.AreEqual(ButtonNames.Select(n => "menu-" + n).ToList(), buttons.Select(b => b.name).ToList());

            for (int i = 0; i < buttons.Count; i++)
            {
                Rect at = buttons[i].layout;
                Assert.AreEqual(buttons[i % 5].layout.x, at.x, 0.5f, ButtonNames[i] + ": coluna");
                Assert.AreEqual(buttons[i - i % 5].layout.y, at.y, 0.5f, ButtonNames[i] + ": linha");
                if (i % 5 > 0) Assert.Greater(at.x, buttons[i - 1].layout.x, ButtonNames[i] + ": à direita do anterior");
                if (i >= 5) Assert.Greater(at.y, buttons[i - 5].layout.y, ButtonNames[i] + ": abaixo do de cima");
                Assert.LessOrEqual(at.xMax, Menu.layout.width + 0.5f, ButtonNames[i] + ": dentro do menu");
                Assert.LessOrEqual(at.yMax, Menu.layout.height + 0.5f, ButtonNames[i] + ": dentro do menu");
            }
        }

        // ---- FR-8 ----

        [UnityTest]
        public IEnumerator StatusButton_OpensAndClosesTheStatusWindow()
        {
            StartMenu();
            yield return Frames();
            yield return AssertToggles("status", () => _status.View?.Window);
        }

        [UnityTest]
        public IEnumerator EquipmentButton_OpensAndClosesTheEquipmentWindow()
        {
            StartMenu();
            yield return Frames();
            yield return AssertToggles("equipment", () => _equipment.View?.Window);
        }

        [UnityTest]
        public IEnumerator InventoryButton_OpensAndClosesTheInventoryWindow()
        {
            StartMenu();
            yield return Frames();
            yield return AssertToggles("inventory", () => _inventory.View?.Window);
        }

        [UnityTest]
        public IEnumerator SkillsButton_OpensAndClosesTheSkillWindow()
        {
            StartMenu();
            yield return Frames();
            yield return AssertToggles("skills", () => _skills.View?.Window);
        }

        [UnityTest]
        public IEnumerator UnregisteredButtons_DoNothing()
        {
            StartMenu();
            yield return Frames();

            foreach (string name in ButtonNames.Skip(4))
            {
                Assert.IsTrue(MenuButton(name).enabledInHierarchy, name + ": aparece normal");
                yield return Click(MenuButton(name));
                Assert.AreEqual(0, OpenWindows(), name);
                Assert.IsTrue(IsShown(Menu), name);
            }
            LogAssert.NoUnexpectedReceived();
        }

        // Uma janela que ainda não existe liga o botão pelo Register, depois do Start.
        [UnityTest]
        public IEnumerator Register_LinksAButtonAndItsShortcut()
        {
            BasicInfoBinder menu = StartMenu();
            yield return Frames();

            int calls = 0;
            menu.Register(GameMenuButton.Options, () => calls++, "Alt+O");
            yield return Click(MenuButton("options"));

            Assert.AreEqual(1, calls);
            Enter(MenuButton("options"));
            yield return Frames();
            Assert.AreEqual("Opções (Alt+O)", menu.View.Tooltip.text);
        }

        [UnityTest]
        public IEnumerator Tooltip_ShowsTheName_AndTheShortcutWhenThereIsOne()
        {
            BasicInfoBinder menu = StartMenu();
            yield return Frames();
            Label tooltip = menu.View.Tooltip;
            Assert.AreEqual(DisplayStyle.None, tooltip.resolvedStyle.display, "sem ponteiro");

            var expected = new[]
            {
                ("status", "Status (Alt+A)"), ("equipment", "Equipamento (Alt+Q)"), ("inventory", "Inventário (Alt+E)"),
                ("skills", "Skills (Alt+S)"), ("party", "Grupo"), ("probabilities", "Probabilidades"),
            };
            foreach ((string name, string text) in expected)
            {
                Enter(MenuButton(name));
                yield return Frames();
                Assert.AreEqual(DisplayStyle.Flex, tooltip.resolvedStyle.display, name);
                Assert.AreEqual(text, tooltip.text, name);

                Leave(MenuButton(name));
                yield return Frames();
                Assert.AreEqual(DisplayStyle.None, tooltip.resolvedStyle.display, name + ": ao sair");
            }

            // Recolhido com o ponteiro num botão, o tooltip some junto.
            Enter(MenuButton("status"));
            yield return Frames();
            yield return Click(Named("menu-arrow"));
            Assert.AreEqual(DisplayStyle.None, tooltip.resolvedStyle.display, "menu recolhido");
        }

        // ---- FR-9 ----

        const string AlertClass = "menu-button--alert";
        const int SpStatusPoint = 9, SpSkillPoint = 12;   // SP_STATUSPOINT e SP_SKILLPOINT

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = System.Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        IEnumerator Points(int var, int value)
        {
            _client.Deliver(new PARAMETER_CHANGE(Hex(Le16(var) + Le((uint)value))));
            yield return Frames();
        }

        // Uma poção que chega pelo servidor; no mesmo índice, a pilha aumenta.
        IEnumerator Pickup(int index, int amount)
        {
            _client.Deliver(new ITEM_PICKUP_ACK(Hex(Le16(index) + Le16(amount) + Le(501) + "01" + "00" + new string('0', 32) + Le(0) +
                                                    "00" + "00" + new string('0', 62) + "00" + "0000" + "00" + "00")));
            yield return Frames();
        }

        // Com a skin, o aviso é a imagem "_new" no lugar da normal.
        void AssertAlertImage(GameMenuButton button, bool alert)
        {
            string name = ButtonNames[(int)button];
            BasicInfoSkin.ButtonPieces pieces = MenuSkin().Buttons[(int)button];
            Assert.IsNotNull(pieces.Alert, name + ": skin sem a imagem de aviso");
            Assert.AreSame(alert ? pieces.Alert : pieces.Normal, MenuButton(name).resolvedStyle.backgroundImage.sprite,
                name + (alert ? ": com aviso" : ": sem aviso"));
            Assert.IsFalse(MenuButton(name).ClassListContains(AlertClass), name + ": a imagem basta");
        }

        [UnityTest]
        public IEnumerator StatusAlert_StaysUntilThePointsRunOut()
        {
            StartMenu();
            yield return Frames();
            AssertAlertImage(GameMenuButton.Status, false);

            yield return Points(SpStatusPoint, 5);
            AssertAlertImage(GameMenuButton.Status, true);
            AssertAlertImage(GameMenuButton.Skills, false);

            // Abrir a janela não tira o aviso; gastar parte dos pontos também não.
            yield return Click(MenuButton("status"));
            yield return Points(SpStatusPoint, 2);
            AssertAlertImage(GameMenuButton.Status, true);

            yield return Points(SpStatusPoint, 0);
            AssertAlertImage(GameMenuButton.Status, false);
        }

        [UnityTest]
        public IEnumerator SkillsAlert_StaysWhileThereAreSkillPoints()
        {
            StartMenu();
            yield return Frames();
            AssertAlertImage(GameMenuButton.Skills, false);

            yield return Points(SpSkillPoint, 3);
            AssertAlertImage(GameMenuButton.Skills, true);
            AssertAlertImage(GameMenuButton.Status, false);

            yield return Points(SpSkillPoint, 0);
            AssertAlertImage(GameMenuButton.Skills, false);
        }

        [UnityTest]
        public IEnumerator ItemAlert_GoesAwayWhenTheInventoryOpens()
        {
            StartMenu();
            yield return Frames();
            AssertAlertImage(GameMenuButton.Inventory, false);

            yield return Pickup(2, 1);
            AssertAlertImage(GameMenuButton.Inventory, true);

            yield return Click(MenuButton("inventory"));
            AssertAlertImage(GameMenuButton.Inventory, false);
            yield return Click(MenuButton("inventory"));
            AssertAlertImage(GameMenuButton.Inventory, false);

            // A pilha que aumenta com o inventário fechado marca de novo.
            yield return Pickup(2, 1);
            AssertAlertImage(GameMenuButton.Inventory, true);
        }

        [UnityTest]
        public IEnumerator ItemArrivingWithTheInventoryOpen_DoesNotMark()
        {
            StartMenu();
            yield return Frames();
            yield return Click(MenuButton("inventory"));
            Assert.IsTrue(_inventory.IsOpen);

            yield return Pickup(2, 1);
            AssertAlertImage(GameMenuButton.Inventory, false);

            yield return Click(MenuButton("inventory"));
            Assert.IsFalse(_inventory.IsOpen);
            AssertAlertImage(GameMenuButton.Inventory, false);
        }

        // Sem skin (sem a imagem "_new"), o aviso é a classe do uss, só nos três botões.
        [UnityTest]
        public IEnumerator Alerts_WithoutTheImage_UseTheUssClass()
        {
            StartMenu(skinned: false);
            yield return Frames();

            yield return Points(SpStatusPoint, 1);
            yield return Points(SpSkillPoint, 1);
            yield return Pickup(2, 1);
            CollectionAssert.AreEqual(new[] { "menu-status", "menu-inventory", "menu-skills" },
                Menu.Query<Button>(className: AlertClass).ToList().Select(b => b.name).ToList());
            Assert.Greater(MenuButton("status").resolvedStyle.borderTopWidth, MenuButton("party").resolvedStyle.borderTopWidth,
                "a borda do aviso é mais grossa (o painel arredonda para o pixel)");

            yield return Points(SpStatusPoint, 0);
            yield return Points(SpSkillPoint, 0);
            yield return Click(MenuButton("inventory"));
            Assert.AreEqual(0, Menu.Query<Button>(className: AlertClass).ToList().Count);
        }
    }
}
