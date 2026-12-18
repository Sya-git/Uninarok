using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Unity.Collections;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0029 spec §5, FR-1, FR-2 (PLAN-0029 §4.6, §6; T5.6): as quatro janelas da loja (lista e carrinho da compra, lista e
    // venda da venda) abertas e paradas não alocam por frame. Mede o nosso código por frame (ShopBinder.Update e LateUpdate,
    // que chamam o Refresh das vistas abertas); o trabalho interno do painel do UI Toolkit fica fora do delegado medido.
    // Mesma medição dos outros testes de alocação: GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity, então
    // conta o marcador "GC.Alloc".
    public class ShopAllocationPlayTests : InputTestFixture
    {
        const uint NpcId = 0x06000123;
        const uint Potion = 501, Knife = 1201;
        const byte Healing = 0, Weapon = 5;
        const int Identified = 1;
        const uint Hand = 0x0002;
        const ushort PotionIndex = 2, KnifeIndex = 5;
        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryShopPrefs : IShopPrefs
        {
            public readonly System.Collections.Generic.Dictionary<string, int> Rows = new System.Collections.Generic.Dictionary<string, int>();
            public int GetRows(string windowId) => Rows.TryGetValue(windowId, out int rows) ? rows : ShopWindowModel.DefaultRows;
            public void SetRows(string windowId, int rows) => Rows[windowId] = rows;
            public bool SellWholeStack { get; set; }
        }

        GameObject _go, _uiObject, _binderObject;
        UiRoot _root;
        UiSettings _uiSettings;
        WorldSettings _worldSettings;
        NetworkFlow _flow;
        WorldSession _session;
        FakeNetworkClient _client;
        ItemTableAsset _itemTable;
        ShopBinder _shopBinder;

        public override void Setup()
        {
            base.Setup();
            _go = new GameObject("Shop Alloc UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _uiSettings = ScriptableObject.CreateInstance<UiSettings>();
            _root.settings = _uiSettings;
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);

            EnterWorld();
            _session.Status.Zeny = 1000;

            _itemTable = ScriptableObject.CreateInstance<ItemTableAsset>();
            _itemTable.Records = new[]
            {
                new ItemTableAsset.Record { Id = Potion, Name = "Poção Vermelha", Icon = -1, UnidentifiedIcon = -1, Illustration = -1, UnidentifiedIllustration = -1 },
                new ItemTableAsset.Record { Id = Knife, Name = "Faca", Icon = -1, UnidentifiedIcon = -1, Illustration = -1, UnidentifiedIllustration = -1 },
            };
        }

        [UnityTearDown]
        public IEnumerator TearDownShop()
        {
            Object.Destroy(_go);
            if (_uiObject != null) Object.Destroy(_uiObject);
            if (_binderObject != null) Object.Destroy(_binderObject);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            Object.Destroy(_uiSettings);
            Object.Destroy(_worldSettings);
            Object.Destroy(_itemTable);
        }

        void EnterWorld()
        {
            _client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _worldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            _session = new WorldSession(_client, _flow, new ServerClock(clock), _worldSettings);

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
            _client.ClearRecords();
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

        // ---- pacotes (a carga, sem o id nem o tamanho) ----

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";
        static string Cards() => Le(0) + Le(0) + Le(0) + Le(0);

        static string Normal(int index, uint id, byte type, int amount) =>
            Le16(index) + Le(id) + $"{type:X2}" + Le16(amount) + Le(0) + Cards() + Le(0) + $"{Identified:X2}";

        static string Equip(int index, uint id, byte type, uint location) =>
            Le16(index) + Le(id) + $"{type:X2}" + Le(location) + Le(0) + Cards() + new string('0', 68) + "00" + "00" + $"{Identified:X2}";

        static string BuyItem(uint id, uint price, uint final, byte type) =>
            Le(id) + Le(price) + Le(final) + $"{type:X2}" + "0000" + Le(0);

        static string SellItem(int index, uint price, uint final) => Le16(index) + Le(price) + Le(final);

        void Select() => _client.Deliver(new NPC_SHOP_SELECT(Hex(Le(NpcId))));

        // ---- cena ----

        ShopBinder StartBinder()
        {
            _uiObject = new GameObject("Ui World Binder");
            _uiObject.SetActive(false);
            var ui = _uiObject.AddComponent<UiWorldBinder>();
            ui.Root = _root;
            _uiObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(ui, true);

            _binderObject = new GameObject("Shop Binder");
            _binderObject.SetActive(false);
            var binder = _binderObject.AddComponent<ShopBinder>();
            binder.Ui = ui;
            binder.Root = _root;
            binder.Skin = AssetDatabase.LoadAssetAtPath<ShopSkin>("Assets/Data/UI/ShopSkin.asset");
            binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Shop/Shop.uss");
            binder.ChoiceTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopChoice.uxml");
            binder.ListTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopListWindow.uxml");
            binder.DealTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopDealWindow.uxml");
            binder.RowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopRow.uxml");
            binder.UseSources(_session, new ItemDatabase(_itemTable), new MemoryShopPrefs());
            _binderObject.SetActive(true);
            _shopBinder = binder;
            return binder;
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        static Action PerFrame(object target, string method)
            => (Action)Delegate.CreateDelegate(typeof(Action), target,
                target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public));

        // Aquece e mede o Update e o LateUpdate do binder, parado; devolve quantos frames alocaram.
        IEnumerator Measure(string label)
        {
            Action update = PerFrame(_shopBinder, "Update"), late = PerFrame(_shopBinder, "LateUpdate");
            Action tick = () => { update(); late(); };
            for (int f = 0; f < WarmUpFrames; f++) { tick(); yield return null; }

            int allocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(tick)) allocating++;
                yield return null;
            }
            Debug.Log($"[Shop] zero-allocation ({label}): {allocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, allocating, $"frames da loja ({label}) que alocam, de {MeasuredFrames} (spec §5)");
        }

        // Spec §5: compra e venda abertas e paradas; o Update e o LateUpdate do binder não alocam em nenhum frame medido.
        [UnityTest]
        public IEnumerator FourWindows_OpenAndIdle_AllocateNothingPerFrame()
        {
            StartBinder();
            yield return Frames();
            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");

            // Compra: lista da loja e carrinho, com uma linha no carrinho.
            Select();
            _client.Deliver(new NPC_BUY_LIST(Hex(BuyItem(Potion, 50, 46, Healing) + BuyItem(Knife, 100, 100, Weapon))));
            yield return Frames();
            Assert.IsTrue(_session.Shop.Add(1, 1), "a faca vai ao carrinho");
            yield return Frames();
            Assert.AreEqual(ShopStage.Buying, _session.Shop.Stage);
            Assert.IsTrue(_shopBinder.BuyList.Window.IsOpen, "lista da loja");
            Assert.IsTrue(_shopBinder.BuyDeal.Window.IsOpen, "carrinho");
            Assert.AreEqual(2, _shopBinder.BuyList.ActiveRows, "linhas na tela");
            yield return Measure("compra");

            // Venda: lista dos itens e janela de venda, com uma linha na venda.
            _session.Shop.Cancel();
            yield return Frames();
            _client.Deliver(new INVENTORY_START(Hex("0000")));
            _client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" + Normal(PotionIndex, Potion, Healing, 20))));
            _client.Deliver(new INVENTORY_LIST_EQUIP(Hex("00" + Equip(KnifeIndex, Knife, Weapon, Hand))));
            _client.Deliver(new INVENTORY_END(Hex("0000")));
            _client.ClearRecords();
            Select();
            _client.Deliver(new NPC_SELL_LIST(Hex(SellItem(PotionIndex, 25, 25) + SellItem(KnifeIndex, 50, 50))));
            yield return Frames();
            Assert.IsTrue(_session.Shop.Add(0, 3), "três poções vão à venda");
            yield return Frames();
            Assert.AreEqual(ShopStage.Selling, _session.Shop.Stage);
            Assert.IsTrue(_shopBinder.SellList.Window.IsOpen, "lista de venda");
            Assert.IsTrue(_shopBinder.SellDeal.Window.IsOpen, "janela de venda");
            Assert.Greater(_shopBinder.SellList.ActiveRows, 0, "linhas na tela");
            yield return Measure("venda");
        }
    }
}
