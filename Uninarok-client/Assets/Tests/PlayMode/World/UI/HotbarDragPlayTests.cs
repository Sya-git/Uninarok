using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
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
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0020 FR-4, FR-5, FR-6, FR-13 (PLAN-0020 4.5, 6): o arrasto e o botão direito com os dois binders de verdade (barra e
    // janela de skills) no mesmo UiRoot, o mouse do Input System e a sessão simulada (sem servidor). Os ícones são postos no cache
    // de cada binder: sem ícone a célula da janela não arrasta.
    public class HotbarDragPlayTests : InputTestFixture
    {
        sealed class MemoryPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = 1;
            public HotbarHidden Hidden { get; set; }
        }

        sealed class MemoryLevelStore : ISkillLevelStore
        {
            public void Load(int characterId, Dictionary<int, int> levels) => levels.Clear();
            public void Save(int characterId, Dictionary<int, int> levels) { }
        }

        sealed class MemoryInventoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        // Basic é passiva; Heal tem níveis separados; DecAgi está por aprender e pode subir.
        const int Basic = 1, Heal = 28, IncAgi = 29, DecAgi = 30, Acolyte = 4, Novice = 0;
        const int IncAgiSlot = 0, ItemSlot = 1, EmptySlot = 2, HealSlot = 3;
        const uint Potion = 501;
        const string PotionName = "Poção Vermelha", PotionIconKey = "test-potion-icon";
        static readonly HotkeyEntry Item = new HotkeyEntry(HotkeyEntry.TypeItem, Potion, 3);

        // As chaves do WindowPositionStore do UiRoot: o que o responsável tiver guardado volta no fim.
        static readonly string[] PositionIds =
        {
            HotbarView.BarsId, HotbarView.ExtrasId, SkillWindowView.WindowId,
            SkillDescriptionWindow.WindowId, SkillDescriptionWindow.CastWindowId,
        };

        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        readonly List<GameObject> _objects = new List<GameObject>();   // os dos binders
        GameObject _go;
        UiRoot _root;
        Mouse _mouse;
        Sprite _icon;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSession _session;
        SkillDatabase _db;
        HotbarBinder _hotbar;
        SkillWindowBinder _skills;

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            foreach (string id in PositionIds)
            {
                string key = "Uninarok.UI.Window." + id;
                if (PlayerPrefs.HasKey(key)) _savedPositions[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            _mouse = InputSystem.AddDevice<Mouse>();

            _go = new GameObject("Hotbar Drag UI");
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

            var texture = new Texture2D(24, 24);
            _icon = Sprite.Create(texture, new Rect(0f, 0f, 24f, 24f), Vector2.zero);
            _created.Add(_icon);
            _created.Add(texture);
        }

        [UnityTearDown]
        public IEnumerator TearDownDrag()
        {
            // Primeiro os binders, que leem a sessão a cada frame.
            foreach (var go in _objects) UnityEngine.Object.Destroy(go);
            _objects.Clear();
            UnityEngine.Object.Destroy(_go);
            yield return null;
            _session?.Dispose();
            _flow?.Dispose();
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
            foreach (string id in PositionIds)
            {
                string key = "Uninarok.UI.Window." + id;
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
            SkillRecord Record(int id, bool separate = false) => new SkillRecord
            {
                Id = id, IdName = "SK_" + id, Names = new[] { "n" + id, "n" + id, "n" + id, "n" + id }, MaxLevel = 10,
                SeparateLevels = separate,
            };
            var records = new[] { Record(Basic), Record(Heal, true), Record(IncAgi), Record(DecAgi) };
            var jobs = new[]
            {
                new JobRecord { Job = Novice, Name = "Novice", Parent = -1, FirstSkill = 0, SkillCount = 1, Covered = true },
                new JobRecord { Job = Acolyte, Name = "Acolyte", Parent = Novice, FirstSkill = 1, SkillCount = 3, Covered = true },
            };
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c =>
                {
                    c.Skills = records; c.Jobs = jobs; c.SkillIdsByJob = new[] { Basic, Heal, IncAgi, DecAgi };
                    c.SkillSlotsByJob = new[] { 0, 1, 2, 3 }; c.Prerequisites = new SkillPrerequisite[0]; c.SpAmounts = new int[0];
                }),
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

        // Target: 0 passiva, 1 numa unidade, 4 em si.
        static SKILL_LIST List(params (int Id, uint Target, int Level, bool Up)[] skills)
        {
            var b = new StringBuilder();
            foreach (var s in skills)
                b.Append(Le16(s.Id)).Append(Le(s.Target)).Append(Le16(s.Level)).Append(Le16(10)).Append(Le16(9)).Append('0', 48).Append(s.Up ? "01" : "00");
            return new SKILL_LIST(Hex(b.ToString()));
        }

        static HotkeyEntry Skill(int id, int level) => new HotkeyEntry(HotkeyEntry.TypeSkill, (uint)id, (short)level);

        static byte[] Character()
        {
            var c = new CharInfo
            {
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = Acolyte, Hair = 5, SkillPoint = 2,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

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
            _client.Deliver(List((Basic, 0u, 9, false), (Heal, 1u, 10, false), (IncAgi, 4u, 5, true), (DecAgi, 1u, 0, true)));

            var entries = new HotkeyEntry[HOTKEY_LIST.Entries];
            entries[IncAgiSlot] = Skill(IncAgi, 5);
            entries[ItemSlot] = Item;
            entries[HealSlot] = Skill(Heal, 7);
            var b = new StringBuilder("00").Append(Le16(0));
            foreach (var e in entries) b.Append($"{e.Type:X2}").Append(Le(e.Id)).Append(Le16(e.Count));
            _client.Deliver(new HOTKEY_LIST(Hex(b.ToString())));
            _client.ClearRecords();
        }

        SkillIconCache Icons()
        {
            var cache = new SkillIconCache();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            // Sem catálogo: nada se carrega por Addressables.
            typeof(SkillIconCache).GetField("_catalogRequested", flags).SetValue(cache, true);
            var icons = (Dictionary<int, Sprite>)typeof(SkillIconCache).GetField("_icons", flags).GetValue(cache);
            foreach (int id in new[] { Basic, Heal, IncAgi, DecAgi }) icons[id] = _icon;
            return cache;
        }

        // Com as fontes dos testes os binders não criam o cache: fica o que o teste puser.
        static void GiveIcons(MonoBehaviour binder, SkillIconCache icons) =>
            binder.GetType().GetField("_icons", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(binder, icons);

        GameObject TestObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _objects.Add(go);
            return go;
        }

        IEnumerator StartBinders()
        {
            BuildSession();

            var ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            ui.Root = _root;
            ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(ui, true);

            _skills = TestObject("Skill Window Binder").AddComponent<SkillWindowBinder>();
            _skills.Root = _root;
            _skills.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            _skills.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml");
            _skills.CellTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml");
            _skills.RowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml");
            _skills.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionWindow.uxml");
            _skills.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionLine.uxml");
            _skills.CastTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastWindow.uxml");
            _skills.CastRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastRow.uxml");
            _skills.SkillSkin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            _skills.Descriptions = AssetDatabase.LoadAssetAtPath<SkillDescriptionAsset>("Assets/Data/Skills/SkillDescriptions.asset");
            _skills.DefaultPositionRatio = new Vector2(0.02f, 0.02f);   // longe das barras, embaixo
            _skills.UseSources(_session, _db, _clock, _root.Windows, _root.skin, null, () => true, new MemoryLevelStore());
            GiveIcons(_skills, Icons());
            _skills.gameObject.SetActive(true);

            var actions = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(actions);

            _hotbar = TestObject("Hotbar Binder").AddComponent<HotbarBinder>();
            _hotbar.Ui = ui;
            _hotbar.Root = _root;
            _hotbar.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            _hotbar.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml");
            _hotbar.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml");
            _hotbar.Skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
            _hotbar.Skills = _skills;
            _hotbar.UseSources(_session, _db, _clock, actions, new MemoryPrefs());
            GiveIcons(_hotbar, Icons());
            _hotbar.gameObject.SetActive(true);
            yield return Frames(5);
        }

        IEnumerator OpenSkillWindow()
        {
            _skills.Toggle();
            yield return Frames(5);
            Assert.IsTrue(_skills.IsOpen);
        }

        // ---- ponteiro e quadros ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        Vector2 ToScreen(Vector2 panel)
        {
            var panelSize = _root.HudLayer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / panelSize.x, Screen.height - panel.y * Screen.height / panelSize.y);
        }

        IEnumerator MoveTo(Vector2 panel)
        {
            Move(_mouse.position, ToScreen(panel + new Vector2(-2f, 0f)));
            yield return null;
            Move(_mouse.position, ToScreen(panel));
            yield return Frames();
        }

        // Aperta na origem e leva até o destino, sem soltar.
        IEnumerator StartDrag(Vector2 from, Vector2 to)
        {
            yield return MoveTo(from);
            Press(_mouse.leftButton);
            yield return null;
            Move(_mouse.position, ToScreen(Vector2.Lerp(from, to, 0.5f)));
            yield return null;
            Move(_mouse.position, ToScreen(to));
            yield return null;
        }

        IEnumerator Drop()
        {
            Release(_mouse.leftButton);
            yield return Frames();
        }

        IEnumerator Drag(Vector2 from, Vector2 to)
        {
            yield return StartDrag(from, to);
            yield return Drop();
        }

        IEnumerator Click(ButtonControl button, VisualElement element)
        {
            yield return MoveTo(element.worldBound.center);
            Press(button);
            yield return null;
            Release(button);
            yield return Frames();
        }

        // ---- leitura ----

        HotbarSlotView Slot(int index) => _hotbar.View.SlotAt(index);
        Vector2 SlotAt(int index) => Slot(index).worldBound.center;
        // Um ponto da tela sem nenhum elemento da interface.
        Vector2 Nowhere => new Vector2(_root.HudLayer.layout.width - 40f, 40f);
        HotkeyEntry Entry(int index) => _session.Hotkeys.Get(0, index);
        int Changes => _client.SentCount(PacketIds.HOTKEY_CHANGE);
        bool GhostVisible => _root.Overlay.Q("icon-drag-ghost").resolvedStyle.display == DisplayStyle.Flex;

        static void AssertEntry(HotkeyEntry expected, HotkeyEntry actual, string what)
        {
            Assert.AreEqual(expected.Type, actual.Type, what + ": tipo");
            Assert.AreEqual(expected.Id, actual.Id, what + ": id");
            Assert.AreEqual(expected.Count, actual.Count, what + ": nível ou quantidade");
        }

        void AssertUntouched()
        {
            Assert.AreEqual(0, Changes, "nada enviado");
            AssertEntry(Skill(IncAgi, 5), Entry(IncAgiSlot), "IncAgi");
            AssertEntry(Item, Entry(ItemSlot), "item");
            AssertEntry(default, Entry(EmptySlot), "vazio");
            AssertEntry(Skill(Heal, 7), Entry(HealSlot), "Heal");
        }

        (SkillTab Tab, int Index, SkillCellView View) Cell(int skillId)
        {
            for (int t = 0; t < 3; t++)
            {
                var tab = (SkillTab)t;
                for (int i = 0; i < _skills.View.CellsIn(tab); i++)
                    if (_skills.View.CellAt(tab, i).SkillId == skillId) return (tab, i, _skills.View.CellAt(tab, i));
            }
            Assert.Fail("sem célula da skill " + skillId);
            return default;
        }

        // Mostra a aba da skill e devolve o centro do ícone dela na grade.
        IEnumerator ShowCell(int skillId, Action<Vector2> at)
        {
            var cell = Cell(skillId);
            _skills.View.ShowTab(cell.Tab);
            yield return Frames(5);
            at(cell.View.Icon.worldBound.center);
        }

        // ---- janela → slot ----

        [UnityTest]
        public IEnumerator FromGrid_ToASlot_SendsTheChosenLevel()
        {
            yield return StartBinders();
            yield return OpenSkillWindow();
            var heal = Cell(Heal);
            _skills.Model.Step(heal.Tab, heal.Index, -1);   // escolhe 9 de 10
            Vector2 from = default;
            yield return ShowCell(Heal, p => from = p);

            yield return Drag(from, SlotAt(EmptySlot));

            AssertEntry(Skill(Heal, 9), Entry(EmptySlot), "o nível escolhido (FR-5)");
            Assert.AreEqual(1, Changes);
            byte[] sent = _client.Sent[_client.Sent.Count - 1].Bytes;
            // aba 0, índice 2, skill, id 28, nível 9
            CollectionAssert.AreEqual(Hex(Le16(0) + Le16(EmptySlot) + "01" + Le(Heal) + Le16(9)),
                new ArraySegment<byte>(sent, 2, sent.Length - 2));
            Assert.AreEqual("9", Slot(EmptySlot).LevelLabel.text);
            Assert.IsFalse(GhostVisible);
        }

        [UnityTest]
        public IEnumerator FromGrid_OverAnItemOrSkill_Replaces_WithTheLearnedLevel()
        {
            yield return StartBinders();
            yield return OpenSkillWindow();
            Vector2 from = default;
            yield return ShowCell(IncAgi, p => from = p);

            yield return Drag(from, SlotAt(ItemSlot));
            yield return Drag(from, SlotAt(HealSlot));

            AssertEntry(Skill(IncAgi, 5), Entry(ItemSlot), "o item só sai com uma skill no lugar (FR-6)");
            AssertEntry(Skill(IncAgi, 5), Entry(HealSlot), "sem escolha de nível, o aprendido");
            Assert.AreEqual(2, Changes);
        }

        [UnityTest]
        public IEnumerator FromList_ToASlot_FillsIt()
        {
            yield return StartBinders();
            yield return OpenSkillWindow();
            var heal = Cell(Heal);
            _skills.View.Mode = SkillWindowMode.List;
            _skills.View.ShowTab(heal.Tab);
            yield return Frames(5);
            SkillRowView row = null;
            for (int i = 0; i < _skills.View.RowsIn(heal.Tab); i++)
                if (_skills.View.RowAt(heal.Tab, i).SkillId == Heal) row = _skills.View.RowAt(heal.Tab, i);
            Assert.IsNotNull(row);

            yield return Drag(row.Icon.worldBound.center, SlotAt(EmptySlot));

            AssertEntry(Skill(Heal, 10), Entry(EmptySlot), "da lista");
            Assert.AreEqual(1, Changes);
            Assert.AreEqual(0, _skills.Model.PendingTotal);
        }

        [UnityTest]
        public IEnumerator FromGrid_PassiveOrUnlearned_IsRefused()
        {
            yield return StartBinders();
            yield return OpenSkillWindow();
            Vector2 from = default;

            yield return ShowCell(Basic, p => from = p);
            yield return Drag(from, SlotAt(EmptySlot));
            yield return Drag(from, SlotAt(IncAgiSlot));
            yield return ShowCell(DecAgi, p => from = p);
            yield return Drag(from, SlotAt(EmptySlot));

            AssertUntouched();
            Assert.AreEqual(0, _skills.Model.PendingTotal);
        }

        [UnityTest]
        public IEnumerator FromGrid_ADragIsNotAClick_NoPendingLevel()
        {
            yield return StartBinders();
            yield return OpenSkillWindow();
            var cell = Cell(IncAgi);
            Vector2 from = default;
            yield return ShowCell(IncAgi, p => from = p);

            yield return Drag(from, SlotAt(EmptySlot));
            Assert.AreEqual(0, _skills.Model.PendingTotal, "solto num slot");

            // Volta e solta na própria célula: aperto e soltura no mesmo elemento.
            yield return StartDrag(from, SlotAt(EmptySlot));
            Move(_mouse.position, ToScreen(from));
            yield return null;
            yield return Drop();
            Assert.AreEqual(0, _skills.Model.PendingTotal, "solto na própria célula");

            yield return Click(_mouse.leftButton, cell.View.Icon);
            Assert.AreEqual(1, _skills.Model.PendingTotal, "o clique comum continua somando");
        }

        // ---- slot → slot, para fora, sobre outra janela ----

        [UnityTest]
        public IEnumerator SlotToSlot_Swaps_AndUsesNothing()
        {
            yield return StartBinders();

            yield return Drag(SlotAt(IncAgiSlot), SlotAt(HealSlot));

            AssertEntry(Skill(Heal, 7), Entry(IncAgiSlot), "trocado");
            AssertEntry(Skill(IncAgi, 5), Entry(HealSlot), "trocado");
            Assert.AreEqual(2, Changes);
            Assert.AreEqual("7", Slot(IncAgiSlot).LevelLabel.text);

            // Arrastar e voltar ao mesmo slot: nada muda e não é clique.
            yield return StartDrag(SlotAt(HealSlot), SlotAt(EmptySlot));
            Move(_mouse.position, ToScreen(SlotAt(HealSlot)));
            yield return null;
            yield return Drop();

            Assert.AreEqual(2, Changes);
            Assert.AreEqual(0, _session.SkillUse.ArmedSkill, "o arrasto não usa a skill");
        }

        [UnityTest]
        public IEnumerator SlotToItemSlot_MovesTheItem()
        {
            yield return StartBinders();

            yield return Drag(SlotAt(IncAgiSlot), SlotAt(ItemSlot));

            AssertEntry(Item, Entry(IncAgiSlot), "o item foi para o outro slot e continua no servidor");
            AssertEntry(Skill(IncAgi, 5), Entry(ItemSlot), "a skill");
            Assert.AreEqual(2, Changes);
            Assert.AreEqual("0", Slot(IncAgiSlot).LevelLabel.text, "o slot com item mostra o total: nenhum");
        }

        [UnityTest]
        public IEnumerator SlotDroppedOutside_IsEmptied()
        {
            yield return StartBinders();

            yield return Drag(SlotAt(IncAgiSlot), Nowhere);

            AssertEntry(default, Entry(IncAgiSlot), "esvaziado");
            Assert.AreEqual(1, Changes);
            Assert.AreEqual(string.Empty, Slot(IncAgiSlot).LevelLabel.text);
        }

        [UnityTest]
        public IEnumerator SlotDroppedOverAnotherWindowOrTheBarFrame_ChangesNothing()
        {
            yield return StartBinders();
            yield return OpenSkillWindow();
            VisualElement footer = _skills.View.Window.Q("window-footer");

            yield return Drag(SlotAt(IncAgiSlot), footer.worldBound.center);
            yield return Drag(SlotAt(IncAgiSlot), Cell(Heal).View.worldBound.center);
            yield return Drag(SlotAt(IncAgiSlot), _hotbar.View.Bars.worldBound.position + new Vector2(42f, 15f));

            AssertUntouched();
        }

        [UnityTest]
        public IEnumerator EmptySlot_DoesNotDrag()
        {
            yield return StartBinders();

            yield return StartDrag(SlotAt(EmptySlot), SlotAt(IncAgiSlot));
            Assert.IsFalse(GhostVisible, "sem fantasma");
            yield return Drop();

            AssertUntouched();
        }

        // SPEC-0026 FR-18: o slot de item se troca e se esvazia como o de skill. Eventos direto no elemento: em batch o mouse
        // do Input System não chega ao UI Toolkit.
        [UnityTest]
        public IEnumerator ItemSlot_SwapsAndIsEmptied()
        {
            yield return StartBinders();

            yield return SendDrag(Slot(ItemSlot), SlotAt(EmptySlot));

            AssertEntry(Item, Entry(EmptySlot), "o item foi para o slot vazio");
            AssertEntry(default, Entry(ItemSlot), "a origem ficou vazia");

            yield return SendDrag(Slot(EmptySlot), SlotAt(HealSlot));

            AssertEntry(Item, Entry(HealSlot), "trocado com a skill");
            AssertEntry(Skill(Heal, 7), Entry(EmptySlot), "a skill");
            Assert.AreEqual(4, Changes);

            yield return SendDrag(Slot(HealSlot), Nowhere);

            AssertEntry(default, Entry(HealSlot), "solto fora: esvaziado");
            Assert.AreEqual(5, Changes);
        }

        // Aperta na origem, passa do limiar e solta no ponto do painel; no arrasto quem recebe o ponteiro é o fantasma.
        IEnumerator SendDrag(VisualElement source, Vector2 to)
        {
            Vector2 from = source.worldBound.center;
            using (PointerDownEvent down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = from }))
            {
                down.target = source;
                source.SendEvent(down);
            }
            using (PointerMoveEvent move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = to }))
            {
                move.target = source;
                source.SendEvent(move);
            }
            yield return Frames();
            VisualElement receiver = GhostVisible ? _root.Overlay.Q("icon-drag-ghost") : source;
            using (PointerUpEvent up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = to }))
            {
                up.target = receiver;
                receiver.SendEvent(up);
            }
            yield return Frames();
        }

        [UnityTest]
        public IEnumerator StartingADrag_HidesTheTooltip_UntilItEnds()
        {
            yield return StartBinders();
            yield return MoveTo(SlotAt(IncAgiSlot));
            Assert.AreEqual(DisplayStyle.Flex, _hotbar.View.Tooltip.resolvedStyle.display);

            yield return StartDrag(SlotAt(IncAgiSlot), SlotAt(HealSlot));
            yield return Frames();

            Assert.IsTrue(GhostVisible);
            Assert.AreEqual(DisplayStyle.None, _hotbar.View.Tooltip.resolvedStyle.display);
            yield return Drop();
        }

        // ---- item no slot: quantidade, cinza, tooltip e descrição (SPEC-0026 FR-19, FR-20) ----

        ItemDatabase Items() => new ItemDatabase(Make<ItemTableAsset>(t =>
        {
            t.Records = new[]
            {
                new ItemTableAsset.Record
                {
                    Id = Potion, Name = PotionName, Icon = 0, UnidentifiedIcon = -1, Illustration = -1,
                    UnidentifiedIllustration = -1,
                },
            };
            t.Icons = new[] { new AssetReferenceSprite(PotionIconKey) };
        }));

        // Os dados de item na barra, com o ícone já no cache: nada se carrega por Addressables.
        void GiveItems(ItemDatabase items)
        {
            var cache = new ItemIconCache(items);
            var icons = (Dictionary<object, Sprite>)typeof(ItemIconCache)
                .GetField("_icons", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(cache);
            icons[PotionIconKey] = _icon;
            _hotbar.View.SetData(items, cache);
        }

        void Pickup(int index, int amount) =>
            _client.Deliver(new ITEM_PICKUP_ACK(Hex(Le16(index) + Le16(amount) + Le(Potion) + "01" + "00" + new string('0', 32) + Le(0) +
                                                    "00" + "00" + new string('0', 62) + "00" + "0000" + "00" + "00")));

        void Delete(int index, int amount) => _client.Deliver(new ITEM_DELETE(Hex(Le16(0) + Le16(index) + Le16(amount))));

        void AssertItemSlot(string quantity, bool grey)
        {
            HotbarSlotView slot = Slot(ItemSlot);
            Assert.AreEqual(quantity, slot.LevelLabel.text, "quantidade");
            Assert.AreEqual(DisplayStyle.Flex, slot.Icon.resolvedStyle.display, "o ícone continua à vista");
            Assert.AreEqual(grey, slot.Icon.ClassListContains("hotbar-slot__icon--unlearned"), "cinza");
            Assert.AreEqual(DisplayStyle.None, slot.DelayVeil.resolvedStyle.display, "sem véu de delay");
            Assert.AreEqual(DisplayStyle.None, slot.CooldownVeil.resolvedStyle.display, "sem véu de cooldown");
        }

        [UnityTest]
        public IEnumerator ItemSlot_IsGreyWithZero_AndComesBackWithAnotherPotion()
        {
            yield return StartBinders();
            GiveItems(Items());
            yield return Frames();
            AssertItemSlot("0", true);

            Pickup(2, 2);
            yield return Frames();
            AssertItemSlot("2", false);

            Delete(2, 2);
            yield return Frames();
            AssertItemSlot("0", true);

            Pickup(5, 1);
            yield return Frames();
            AssertItemSlot("1", false);
        }

        // Evento direto no elemento, como em SendDrag: em batch o mouse do Input System não chega ao UI Toolkit.
        static void SendEnter(VisualElement target)
        {
            using PointerEnterEvent enter = PointerEnterEvent.GetPooled(
                new Event { type = EventType.MouseMove, mousePosition = target.worldBound.center });
            enter.target = target;
            target.SendEvent(enter);
        }

        [UnityTest]
        public IEnumerator ItemSlot_Tooltip_ShowsKeyNameAndQuantity_InLines()
        {
            yield return StartBinders();
            GiveItems(Items());
            Pickup(2, 20);
            yield return Frames();

            SendEnter(Slot(ItemSlot));
            yield return Frames();

            Assert.AreEqual(DisplayStyle.Flex, _hotbar.View.Tooltip.resolvedStyle.display);
            Assert.AreEqual("2\n" + PotionName + "\nQuantidade: 20", _hotbar.View.Tooltip.text);

            Delete(2, 20);
            yield return Frames();
            SendEnter(Slot(ItemSlot));
            yield return Frames();

            Assert.AreEqual("2\n" + PotionName + "\nQuantidade: 0", _hotbar.View.Tooltip.text, "sem nenhuma");
        }

        static void SendRightPress(VisualElement target)
        {
            Vector2 at = target.worldBound.center;
            using (PointerDownEvent down = PointerDownEvent.GetPooled(
                new Event { type = EventType.MouseDown, button = 1, mousePosition = at }))
            {
                down.target = target;
                target.SendEvent(down);
            }
            using PointerUpEvent up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 1, mousePosition = at });
            up.target = target;
            target.SendEvent(up);
        }

        [UnityTest]
        public IEnumerator ItemSlot_RightClick_OpensTheItemDescription_WithTheInventoryClosed()
        {
            yield return StartBinders();
            ItemDatabase items = Items();
            var inventory = TestObject("Inventory Binder").AddComponent<InventoryBinder>();
            inventory.Root = _root;
            inventory.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            inventory.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventoryWindow.uxml");
            inventory.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventorySlot.uxml");
            inventory.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionWindow.uxml");
            inventory.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionLine.uxml");
            inventory.IdentifyTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyWindow.uxml");
            inventory.IdentifyRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyRow.uxml");
            inventory.Skin = AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            inventory.UseSources(_session, null, () => true, new MemoryInventoryPrefs(), items);
            inventory.gameObject.SetActive(true);
            _hotbar.Inventory = inventory;
            GiveItems(items);
            Pickup(2, 3);
            yield return Frames();

            SendRightPress(Slot(ItemSlot));
            yield return Frames();

            Assert.IsTrue(inventory.Description != null && inventory.Description.Window.IsOpen);
            Assert.AreEqual(PotionName, inventory.Description.TitleText);
            Assert.IsNull(inventory.View, "a janela de inventário continua fechada");
            Assert.IsNull(_skills.DescriptionWindow, "não é uma skill");
            AssertUntouched();
        }

        // ---- botão direito (FR-13) ----

        [UnityTest]
        public IEnumerator RightClick_OpensTheDescription_AndKeepsTheSlot()
        {
            yield return StartBinders();

            yield return Click(_mouse.rightButton, Slot(EmptySlot));
            yield return Click(_mouse.rightButton, Slot(ItemSlot));
            Assert.IsNull(_skills.DescriptionWindow, "slot vazio ou com item: nenhuma descrição de skill");

            yield return Click(_mouse.rightButton, Slot(HealSlot));

            Assert.IsTrue(_skills.DescriptionWindow.IsOpen);
            Assert.AreEqual("n" + Heal, _skills.DescriptionWindow.TitleText);
            AssertUntouched();
            Assert.AreEqual(0, _session.SkillUse.ArmedSkill, "o botão direito não usa a skill");

            // Dono nulo: abrir e fechar a janela de skills não a fecha.
            yield return OpenSkillWindow();
            _skills.Toggle();
            yield return Frames();
            Assert.IsTrue(_skills.DescriptionWindow.IsOpen);
        }
    }
}
