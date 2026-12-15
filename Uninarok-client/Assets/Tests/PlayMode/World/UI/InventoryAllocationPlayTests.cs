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
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0026 FR-3, FR-6 e critério de alocação (PLAN-0026 5, 6): com o inventário cheio (200 entradas), a janela aberta no
    // maior tamanho e as barras de atalhos cheias de itens, tudo parado, o nosso código por frame (Update e LateUpdate do
    // InventoryBinder e do HotbarBinder) não aloca. O trabalho interno do painel do UI Toolkit fica fora do delegado medido.
    public class InventoryAllocationPlayTests : InputTestFixture
    {
        const uint FirstItem = 501;
        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryInventoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = InventoryWindowModel.MaxColumns;
            public int Rows { get; set; } = InventoryWindowModel.MaxRows;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        sealed class MemoryHotbarPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = OwnHotkeys.Bars;
            public HotbarHidden Hidden { get; set; }
        }

        // As chaves do WindowPositionStore do UiRoot: o que o responsável tiver guardado volta no fim.
        static readonly string[] PositionIds = { InventoryView.WindowId, HotbarView.BarsId, HotbarView.ExtrasId };

        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _objects = new List<GameObject>();   // os dos binders
        GameObject _go;
        UiRoot _root;
        UiWorldBinder _ui;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSession _session;
        ItemDatabase _items;
        Sprite _icon;
        ItemIconCache _hotbarIcons;
        InputActionAsset _actions;
        InventoryBinder _inventory;
        HotbarBinder _hotbar;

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
            InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();

            _go = new GameObject("Inventory Allocation UI");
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
        public IEnumerator TearDownInventory()
        {
            // Primeiro os binders, que leem a sessão a cada frame.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return null;
            _hotbarIcons?.Dispose();
            _session?.Dispose();
            _flow?.Dispose();
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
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
            var asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            _created.Add(asset);
            return asset;
        }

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
        }

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        // Todas as 200 posições com um consumível (todos na aba Item, a que a janela mostra): o id repete a cada 38, um por slot
        // da barra, e a quantidade é diferente de 1 para o slot mostrar o número.
        void DeliverFullInventory()
        {
            var list = new StringBuilder("00");
            for (int i = 0; i < OwnInventory.Capacity; i++)
                list.Append(Le16(OwnInventory.FirstIndex + i)).Append(Le(ItemAt(i))).Append("00").Append(Le16(10))
                    .Append(Le(0)).Append('0', 32).Append(Le(0)).Append("01");

            _client.Deliver(new INVENTORY_START(Hex("0000")));
            _client.Deliver(new INVENTORY_LIST_NORMAL(Hex(list.ToString())));
            _client.Deliver(new INVENTORY_END(Hex("0000")));
            // Limite de 200, como um personagem que carrega tudo isso.
            _client.Deliver(new INVENTORY_EXPANSION_INFO(Hex(Le16(OwnInventory.Capacity - OwnInventory.BaseLimit))));
        }

        static uint ItemAt(int position) => FirstItem + (uint)(position % OwnHotkeys.PerTab);

        // Os 38 slots da versão 1 com um item cada.
        void DeliverFullHotbar()
        {
            var b = new StringBuilder("00").Append(Le16(0));
            for (int i = 0; i < HOTKEY_LIST.Entries; i++)
                b.Append($"{HotkeyEntry.TypeItem:X2}").Append(Le(ItemAt(i))).Append(Le16(0));
            _client.Deliver(new HOTKEY_LIST(Hex(b.ToString())));
        }

        // Dados e ícone sintéticos: o ícone fica já no cache, sem nada carregar por Addressables.
        void BuildItems()
        {
            var texture = new Texture2D(24, 24);
            _icon = Sprite.Create(texture, new Rect(0f, 0f, 24f, 24f), Vector2.zero);
            _created.Add(_icon);
            _created.Add(texture);

            var records = new ItemTableAsset.Record[OwnHotkeys.PerTab];
            for (int i = 0; i < records.Length; i++)
                records[i] = new ItemTableAsset.Record { Id = FirstItem + (uint)i, Name = "Item " + i, Icon = 0, UnidentifiedIcon = 0 };
            _items = new ItemDatabase(Make<ItemTableAsset>(t =>
            {
                t.Records = records;
                t.Icons = new[] { new AssetReferenceSprite("0123456789abcdef0123456789abcdef") };
            }));
        }

        void SeedIcon(ItemIconCache cache)
        {
            var icons = (Dictionary<object, Sprite>)typeof(ItemIconCache)
                .GetField("_icons", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(cache);
            icons[_items.Icon(FirstItem, true).RuntimeKey] = _icon;
        }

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
            BuildItems();
            DeliverFullInventory();
            DeliverFullHotbar();

            _ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, true);

            _actions = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(_actions);
            _actions.FindActionMap("World").Enable();

            _hotbar = TestObject("Hotbar Binder").AddComponent<HotbarBinder>();
            _hotbar.Ui = _ui;
            _hotbar.Root = _root;
            _hotbar.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            _hotbar.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml");
            _hotbar.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml");
            _hotbar.Skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
            _hotbar.UseSources(_session, null, _clock, _actions, new MemoryHotbarPrefs());
            _hotbar.gameObject.SetActive(true);

            _inventory = TestObject("Inventory Binder").AddComponent<InventoryBinder>();
            _inventory.Root = _root;
            _inventory.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            _inventory.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventoryWindow.uxml");
            _inventory.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventorySlot.uxml");
            _inventory.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionWindow.uxml");
            _inventory.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionLine.uxml");
            _inventory.IdentifyTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyWindow.uxml");
            _inventory.IdentifyRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyRow.uxml");
            _inventory.Skin = AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            _inventory.UseSources(_session, _actions.FindAction("World/InventoryWindow"), () => _ui.HotkeysAllowed,
                new MemoryInventoryPrefs(), _items);
            _inventory.gameObject.SetActive(true);
            for (int i = 0; i < 3; i++) yield return null;

            // A barra de teste não carrega dados de item: entram aqui, como no OnItemsLoaded.
            _hotbarIcons = new ItemIconCache(_items);
            SeedIcon(_hotbarIcons);
            _hotbar.View.SetData(_items, _hotbarIcons);
            // O cache da janela nasceu no Start; o ícone entra antes de a janela ser criada.
            SeedIcon((ItemIconCache)typeof(InventoryBinder)
                .GetField("_icons", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_inventory));
            _inventory.Toggle();
            for (int i = 0; i < 5; i++) yield return null;
        }

        // ---- medição ----

        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        static Action PerFrame<T>(T binder, string method) => (Action)Delegate.CreateDelegate(typeof(Action), binder,
            typeof(T).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        // O que está na tela é o inventário cheio e a barra cheia: sem isso o zero não provaria nada.
        void AssertFullAndVisible()
        {
            Assert.IsTrue(_ui.HotkeysAllowed, "os Update chegam a ler as teclas");
            Assert.IsTrue(_actions.FindAction("World/InventoryWindow").enabled, "atalho do inventário ativo");
            Assert.AreEqual(OwnInventory.Capacity, _session.Inventory.Count, "entradas no inventário");

            InventoryView view = _inventory.View;
            Assert.IsTrue(view.Window.IsOpen, "janela aberta");
            Assert.AreEqual(DisplayStyle.Flex, view.Window.resolvedStyle.display, "janela");
            Assert.IsTrue(view.Window.worldBound.width > 0f && view.Window.worldBound.height > 0f, "janela com layout");
            Assert.IsFalse(_inventory.Model.Collapsed);
            Assert.AreEqual(OwnInventory.Capacity, _inventory.Model.Count, "itens na aba");
            Assert.GreaterOrEqual(view.SlotCount, OwnInventory.Capacity, "slots");
            for (int i = 0; i < OwnInventory.Capacity; i++)
            {
                Assert.AreEqual(DisplayStyle.Flex, view.SlotAt(i).Icon.resolvedStyle.display, "ícone do slot " + i);
                Assert.AreEqual("10", view.SlotAt(i).AmountLabel.text, "quantidade do slot " + i);
            }
            Assert.AreEqual($"{OwnInventory.Capacity} / {OwnInventory.Capacity}", view.CountLabel.text);

            Assert.AreEqual(OwnHotkeys.Bars, _hotbar.Model.Rows);
            for (int b = 0; b < OwnHotkeys.Bars; b++)
            {
                VisualElement bar = _hotbar.View.FrameAt(b);
                Assert.AreEqual(DisplayStyle.Flex, bar.resolvedStyle.display, "barra " + b);
                Assert.IsTrue(bar.worldBound.width > 0f && _root.HudLayer.worldBound.Overlaps(bar.worldBound), "barra " + b + " na tela");
            }
            for (int i = 0; i < OwnHotkeys.PerTab; i++)
            {
                HotbarSlotView slot = _hotbar.View.SlotAt(i);
                Assert.AreEqual(DisplayStyle.Flex, slot.Icon.resolvedStyle.display, "ícone do atalho " + i);
                Assert.AreEqual(_session.Inventory.CountOf(ItemAt(i)).ToString(), slot.LevelLabel.text, "total do atalho " + i);
            }
        }

        // ---- casos ----

        [UnityTest]
        public IEnumerator FullInventory_WindowAndBarsStill_AllocateNothingPerFrame()
        {
            yield return StartBinders();
            AssertFullAndVisible();

            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            Action inventoryUpdate = PerFrame(_inventory, "Update"), inventoryLate = PerFrame(_inventory, "LateUpdate");
            Action hotbarUpdate = PerFrame(_hotbar, "Update"), hotbarLate = PerFrame(_hotbar, "LateUpdate");
            Action inventoryTick = () => { inventoryUpdate(); inventoryLate(); };
            Action hotbarTick = () => { hotbarUpdate(); hotbarLate(); };
            for (int f = 0; f < WarmUpFrames; f++) { inventoryTick(); hotbarTick(); yield return null; }

            // Janela e barra contadas à parte, para a falha dizer de onde veio.
            int inventoryAllocating = 0, hotbarAllocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(inventoryTick)) inventoryAllocating++;
                if (Allocates(hotbarTick)) hotbarAllocating++;
                yield return null;
            }
            Debug.Log($"[Inventory] zero-allocation: janela {inventoryAllocating}, barra {hotbarAllocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, inventoryAllocating, $"frames da janela que alocam, de {MeasuredFrames} (FR-3, FR-6)");
            Assert.AreEqual(0, hotbarAllocating, $"frames da barra que alocam, de {MeasuredFrames} (FR-6)");
        }
    }
}
