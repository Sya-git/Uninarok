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
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.UI;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0027 FR-1, FR-13, FR-20 e critério de alocação (spec 5; PLAN-0027 5, 6): com Equipamentos (todos os slots cheios e o
    // personagem no centro), Atributos e Bônus de Equip abertas e paradas, o nosso código por frame (Update e LateUpdate do
    // EquipmentBinder e do StatusBinder) não aloca. O trabalho interno do painel do UI Toolkit fica fora do delegado medido.
    [Category("NeedsData")]
    public class EquipmentAllocationPlayTests : InputTestFixture
    {
        const uint FirstItem = 1201;
        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryEquipmentPrefs : IEquipmentPrefs
        {
            public int Tab { get; set; }
            public bool Collapsed { get; set; }
        }

        sealed class MemoryStatusPrefs : IStatusPrefs
        {
            public bool Collapsed { get; set; }
            public bool TalentsExpanded { get; set; }
        }

        // As chaves do WindowPositionStore do UiRoot: o que o responsável tiver guardado volta no fim.
        static readonly string[] PositionIds = { EquipmentView.WindowId, StatusView.WindowId, EquipBonusView.WindowId };

        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _objects = new List<GameObject>();   // os dos binders e o do WorldBootstrap
        GameObject _go;
        UiRoot _root;
        FakeNetworkClient _client;
        NetworkFlow _flow;
        WorldSession _session;
        ItemDatabase _items;
        Sprite _icon;
        InputActionAsset _actions;
        EquipmentPortrait _portrait;
        EquipmentBinder _equipment;
        StatusBinder _status;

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

            _go = new GameObject("Equipment Allocation UI");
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

        [UnityTearDown]
        public IEnumerator TearDownEquipmentAllocation()
        {
            // Primeiro os binders, que leem a sessão a cada frame.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return null;
            _portrait?.Dispose();
            _portrait = null;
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

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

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

        // A sessão em jogo, com o próprio personagem no modelo (retrato e guild).
        void BuildSession()
        {
            _client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _session = new WorldSession(_client, _flow, new ServerClock(clock), Make<WorldSettings>());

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

            var look = new EntityLook { Job = (short)PlayerJob.JOB_NOVICE, HairStyle = 1 };
            _session.Model.Upsert(_session.Model.OwnId, EntityKind.Player, in look, 150, 10, 10, UninarokDirection.South,
                HeadDirection.Straight, EntityState.Standing);
        }

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        // Os valores de Atributos: pontos, seis atributos e os de combate (o mesmo formato de StatusViewPlayTests).
        void DeliverStatus()
        {
            var payload = new StringBuilder(Le16(48));
            for (int i = 0; i < 6; i++) payload.Append($"{10 + i:X2}02");
            for (int i = 0; i < 12; i++) payload.Append(Le16(100 + i));
            _client.Deliver(new STATUS_INITIAL(Hex(payload.Append(Le16(500)).Append(Le16(0)).ToString())));
        }

        void DeliverOwnGuild()
        {
            var payload = new byte[104]; // id, nome, grupo, guild, cargo (24 cada) e título
            Hex(Le(_session.Model.OwnId)).CopyTo(payload, 0);
            Encoding.ASCII.GetBytes("One").CopyTo(payload, 4);
            Encoding.ASCII.GetBytes("Cavaleiros").CopyTo(payload, 52);
            _client.Deliver(new UNIT_NAME_ACK(payload));
        }

        // Um item refinado vestido em cada um dos 21 slots, das duas abas.
        void WearEverything()
        {
            for (int i = 0; i < EquipSlots.Count; i++)
            {
                uint mask = EquipSlots.Mask((EquipSlot)i);
                _session.Inventory.Store(new InventoryItem((ushort)(OwnInventory.FirstIndex + i), FirstItem + (uint)i, 4, 1,
                    refine: 7, location: mask, wornAt: mask));
            }
        }

        // Dados e ícone sintéticos: o ícone fica já no cache, sem nada carregar por Addressables.
        void BuildItems()
        {
            var texture = new Texture2D(24, 24);
            _icon = Sprite.Create(texture, new Rect(0f, 0f, 24f, 24f), Vector2.zero);
            _created.Add(_icon);
            _created.Add(texture);

            var records = new ItemTableAsset.Record[EquipSlots.Count];
            for (int i = 0; i < records.Length; i++)
                records[i] = new ItemTableAsset.Record { Id = FirstItem + (uint)i, Name = "Item " + i, Slots = 3, Icon = 0, UnidentifiedIcon = 0 };
            _items = new ItemDatabase(Make<ItemTableAsset>(t =>
            {
                t.Records = records;
                t.Icons = new[] { new AssetReferenceSprite("0123456789abcdef0123456789abcdef") };
            }));
        }

        void SeedIcon()
        {
            var cache = (ItemIconCache)typeof(EquipmentBinder)
                .GetField("_icons", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_equipment);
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

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static IEnumerator Click(VisualElement element)
        {
            Vector2 at = element.worldBound.center;
            var mouseDown = new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = at };
            using (PointerDownEvent down = PointerDownEvent.GetPooled(mouseDown))
            {
                down.target = element;
                element.SendEvent(down);
            }
            var mouseUp = new Event { type = EventType.MouseUp, button = 0, clickCount = 1, mousePosition = at };
            using (PointerUpEvent up = PointerUpEvent.GetPooled(mouseUp))
            {
                up.target = element;
                element.SendEvent(up);
            }
            yield return Frames();
        }

        // As três janelas abertas. Com a opção ligada, Talentos vem expandido das preferências; desligada, o mesmo valor é ignorado.
        IEnumerator OpenWindows(bool fourthClass)
        {
            AssetDatabaseUnitAssetSource source = AssetDatabaseUnitAssetSource.Create();
            if (source == null || source.Tables == null) Assert.Ignore("o catálogo e as tabelas de composição não estão importados");
            int layer = LayerMask.NameToLayer("UiPortrait");
            Assert.GreaterOrEqual(layer, 0, "a camada UiPortrait");
            _portrait = new EquipmentPortrait(new UnitLoader(source), null, layer);

            BuildSession();
            BuildItems();
            DeliverStatus();
            WearEverything();

            _actions = Object.Instantiate(Load<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(_actions);
            _actions.FindActionMap("World").Enable();

            _equipment = TestObject("Equipment Binder").AddComponent<EquipmentBinder>();
            _equipment.Root = _root;
            _equipment.Style = Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss");
            _equipment.Skin = Load<EquipmentSkin>("Assets/Data/UI/EquipmentSkin.asset");
            _equipment.BonusSkin = Load<EquipBonusSkin>("Assets/Data/UI/EquipBonusSkin.asset");
            _equipment.WindowTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipmentWindow.uxml");
            _equipment.BonusTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipBonusWindow.uxml");
            _equipment.UseSources(_session, _actions.FindAction("World/EquipmentWindow"), () => true,
                new MemoryEquipmentPrefs(), _items);
            _equipment.UsePortrait(_portrait);
            _equipment.gameObject.SetActive(true);

            // Um WorldBootstrap que nunca acorda, só para o StatusBinder ler Settings (FR-20).
            var world = TestObject("World").AddComponent<WorldBootstrap>();
            world.Settings = Make<WorldSettings>(s => s.FourthClassStats = fourthClass);
            _status = TestObject("Status Binder").AddComponent<StatusBinder>();
            _status.World = world;
            _status.Root = _root;
            _status.Style = Load<StyleSheet>("Assets/UI/Status/Status.uss");
            _status.Skin = Load<StatusSkin>("Assets/Data/UI/StatusSkin.asset");
            _status.WindowTree = Load<VisualTreeAsset>("Assets/UI/Status/StatusWindow.uxml");
            _status.UseSources(_session, _actions.FindAction("World/StatusWindow"), () => true,
                new MemoryStatusPrefs { TalentsExpanded = true });
            _status.gameObject.SetActive(true);
            yield return Frames();

            // O cache do binder nasceu no Start; o ícone entra antes de a janela ser criada.
            SeedIcon();
            _equipment.ToggleWindow();
            _status.ToggleWindow();
            DeliverOwnGuild();
            yield return Frames(5);
            yield return Click(_equipment.View.BonusButton);
        }

        // ---- medição ----

        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        static Action PerFrame<T>(T binder, string method) => (Action)Delegate.CreateDelegate(typeof(Action), binder,
            typeof(T).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        static void AssertOpenWithLayout(UiWindow window, string name)
        {
            Assert.IsTrue(window.IsOpen, name + " aberta");
            Assert.IsFalse(window.Collapsed, name + " sem minimizar");
            Assert.IsTrue(IsShown(window) && window.worldBound.width > 0f && window.worldBound.height > 0f, name + " com layout");
        }

        // O que está na tela é o caso completo: sem isso o zero não provaria nada.
        void AssertOpenAndFull(bool fourthClass)
        {
            EquipmentView equipment = _equipment.View;
            AssertOpenWithLayout(equipment.Window, "Equipamentos");
            AssertOpenWithLayout(_status.View.Window, "Atributos");
            UiWindow bonus = _root.HudLayer.panel.visualTree.Q<UiWindow>(className: "equipbonus-window");
            Assert.IsNotNull(bonus, "Bônus de Equip criada");
            AssertOpenWithLayout(bonus, "Bônus de Equip");

            for (int i = 0; i < EquipSlots.Count; i++)
            {
                EquipSlotView slot = equipment.SlotAt((EquipSlot)i);
                Assert.AreEqual("+7 Item " + i + " [3]", slot.NameLabel.text, "nome do slot " + (EquipSlot)i);
                Assert.AreSame(_icon, slot.Icon.resolvedStyle.backgroundImage.sprite, "ícone do slot " + (EquipSlot)i);
            }
            Assert.IsTrue(_portrait.IsOpen, "o personagem está no centro");
            Assert.IsNotNull(equipment.PortraitImage.image);

            Assert.AreEqual("48", _status.View.PointsText.text);
            Assert.AreEqual("Cavaleiros", _status.View.GuildText.text);
            Assert.AreEqual(fourthClass, _status.Model.TalentsExpanded, "Talentos expandido");
            Assert.AreEqual(fourthClass, IsShown(_status.View.Window.Q("talents-area")), "área de Talentos");
        }

        IEnumerator MeasureStillWindows(bool fourthClass)
        {
            yield return OpenWindows(fourthClass);
            AssertOpenAndFull(fourthClass);

            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            Action equipmentUpdate = PerFrame(_equipment, "Update"), equipmentLate = PerFrame(_equipment, "LateUpdate");
            Action statusUpdate = PerFrame(_status, "Update"), statusLate = PerFrame(_status, "LateUpdate");
            Action equipmentTick = () => { equipmentUpdate(); equipmentLate(); };
            Action statusTick = () => { statusUpdate(); statusLate(); };
            for (int f = 0; f < WarmUpFrames; f++) { equipmentTick(); statusTick(); yield return null; }

            // Cada janela contada à parte, para a falha dizer de onde veio.
            int equipmentAllocating = 0, statusAllocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(equipmentTick)) equipmentAllocating++;
                if (Allocates(statusTick)) statusAllocating++;
                yield return null;
            }
            Debug.Log($"[Equipment] zero-allocation (4ª classe {fourthClass}): Equipamentos {equipmentAllocating}, " +
                $"Atributos {statusAllocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, equipmentAllocating, $"frames de Equipamentos que alocam, de {MeasuredFrames} (FR-1, FR-13)");
            Assert.AreEqual(0, statusAllocating, $"frames de Atributos que alocam, de {MeasuredFrames} (FR-1, FR-20)");
            AssertOpenAndFull(fourthClass);
        }

        // ---- casos ----

        [UnityTest]
        public IEnumerator StillWindows_WithTalentsExpanded_AllocateNothingPerFrame()
        {
            yield return MeasureStillWindows(true);
        }

        [UnityTest]
        public IEnumerator StillWindows_WithTalentsDisabled_AllocateNothingPerFrame()
        {
            yield return MeasureStillWindows(false);
        }
    }
}
