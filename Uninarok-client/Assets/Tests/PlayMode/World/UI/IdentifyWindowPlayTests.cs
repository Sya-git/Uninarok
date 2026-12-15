using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Unity.Collections;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0026 FR-16 (PLAN-0026 4.11, 6): a janela de identificação aberta pelo InventoryBinder, com um UiRoot de verdade e a
    // sessão em jogo pela conexão simulada, sem servidor.
    public class IdentifyWindowPlayTests
    {
        const uint Knife = 1201, Sword = 1101;
        const ushort KnifeIndex = 2, SwordIndex = 3;
        const byte Weapon = 5;

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        GameObject _go, _binderObject, _uiObject;
        UiRoot _root;
        UiSettings _uiSettings;
        WorldSettings _worldSettings;
        NetworkFlow _flow;
        WorldSession _session;
        FakeNetworkClient _client;
        ItemTableAsset _itemTable;
        InventoryBinder _binder;
        UiWorldBinder _ui;

        [UnitySetUp]
        public IEnumerator SetUpIdentify()
        {
            _go = new GameObject("Identify UI");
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

            _itemTable = ScriptableObject.CreateInstance<ItemTableAsset>();
            _itemTable.Records = new[]
            {
                new ItemTableAsset.Record { Id = Sword, Name = "Espada", UnidentifiedName = "Sabre", Icon = -1, UnidentifiedIcon = -1 },
                new ItemTableAsset.Record { Id = Knife, Name = "Faca", UnidentifiedName = "Adaga", Icon = -1, UnidentifiedIcon = -1 },
            };
            _session.Inventory.Store(new InventoryItem(KnifeIndex, Knife, Weapon, 1, identified: false, location: 2));
            _session.Inventory.Store(new InventoryItem(SwordIndex, Sword, Weapon, 1, identified: false, location: 2));

            _binderObject = new GameObject("Inventory Binder");
            _binderObject.SetActive(false);
            _binder = _binderObject.AddComponent<InventoryBinder>();
            _binder.Root = _root;
            _binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            _binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventoryWindow.uxml");
            _binder.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventorySlot.uxml");
            _binder.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionWindow.uxml");
            _binder.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionLine.uxml");
            _binder.IdentifyTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyWindow.uxml");
            _binder.IdentifyRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyRow.uxml");
            _binder.Skin = AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            _binder.UseSources(_session, null, () => true, new MemoryPrefs(), new ItemDatabase(_itemTable));
            _binderObject.SetActive(true);

            // O UiWorldBinder de verdade sem World, pelo Esc.
            _uiObject = new GameObject("Ui World Binder");
            _uiObject.SetActive(false);
            _ui = _uiObject.AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _uiObject.SetActive(true);
            yield return Frames();
        }

        [UnityTearDown]
        public IEnumerator TearDownIdentify()
        {
            Object.Destroy(_binderObject);
            Object.Destroy(_uiObject);
            Object.Destroy(_go);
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

        // ---- pacotes ----

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        void IdentifyList(params int[] indices)
        {
            string payload = "";
            foreach (int i in indices) payload += Le16(i);
            _client.Deliver(new IDENTIFY_LIST(Hex(payload)));
        }

        void IdentifyAck(int index) => _client.Deliver(new IDENTIFY_ACK(Hex(Le16(index) + "00")));
        void Delete(int index) => _client.Deliver(new ITEM_DELETE(Hex(Le16(0) + Le16(index) + Le16(1))));

        void AssertSent(params int[] selections)
        {
            Assert.AreEqual(selections.Length, _client.Sent.Count, "pacotes enviados");
            for (int i = 0; i < selections.Length; i++)
                CollectionAssert.AreEqual(Hex("7801" + Le16(selections[i])), _client.Sent[i].Bytes);
            _client.ClearRecords();
        }

        // ---- interface ----

        IdentifyWindow Window => _binder.Identify;
        bool IsOpen => Window != null && Window.Window.IsOpen;

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static IEnumerator Click(VisualElement element)
        {
            Vector2 at = element.worldBound.center;
            var down = new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = at };
            using (PointerDownEvent evt = PointerDownEvent.GetPooled(down))
            {
                evt.target = element;
                element.SendEvent(evt);
            }
            var up = new Event { type = EventType.MouseUp, button = 0, clickCount = 1, mousePosition = at };
            using (PointerUpEvent evt = PointerUpEvent.GetPooled(up))
            {
                evt.target = element;
                element.SendEvent(evt);
            }
            yield return Frames();
        }

        [UnityTest]
        public IEnumerator TwoWeapons_AreListed_WithTheInventoryClosed()
        {
            IdentifyList(KnifeIndex, SwordIndex);
            yield return Frames();

            Assert.IsTrue(IsOpen);
            Assert.IsNull(_binder.View, "o inventário nunca foi aberto");
            Assert.AreEqual(2, Window.RowCount);
            Assert.AreEqual(("Adaga", "Sabre"), (Window.RowText(0), Window.RowText(1)));
            Assert.AreEqual(KnifeIndex, Window.SelectedIndex);
            Assert.IsFalse(_root.Keyboard.Captured, "não captura o teclado");
            AssertSent();
        }

        [UnityTest]
        public IEnumerator Ok_IdentifiesTheSelectedItem_AndCloses()
        {
            IdentifyList(KnifeIndex, SwordIndex);
            yield return Frames();

            yield return Click(Window.RowAt(1));
            Assert.AreEqual(SwordIndex, Window.SelectedIndex);
            yield return Click(Window.OkButton);

            AssertSent(SwordIndex);
            Assert.IsFalse(IsOpen);

            IdentifyAck(SwordIndex);
            yield return Frames();
            Assert.IsTrue(_session.Inventory.TryGet(SwordIndex, out var item) && item.Identified);
            AssertSent();
        }

        // Cancelar, X, Esc e CloseAll avisam o servidor uma vez cada; a janela é a mesma entre as listas.
        [UnityTest]
        public IEnumerator Cancel_Close_Escape_AndCloseAll_CancelOnce()
        {
            var closers = new List<(string name, Func<IEnumerator> close)>
            {
                ("Cancelar", () => Click(Window.CancelButton)),
                ("X", () => Click(Window.Window.Q<Button>("window-close"))),
                ("Esc", () => Escape()),
                ("CloseAll", () => CloseAll()),
            };

            IdentifyWindow first = null;
            foreach ((string name, Func<IEnumerator> close) in closers)
            {
                IdentifyList(KnifeIndex);
                yield return Frames();
                Assert.IsTrue(IsOpen, name);
                first ??= Window;
                Assert.AreSame(first, Window);

                yield return close();

                Assert.IsFalse(IsOpen, name);
                Assert.IsNull(_session.Inventory.IdentifyList, name);
                AssertSent(-1);
            }
        }

        IEnumerator Escape()
        {
            Assert.IsTrue(_ui.Escape.Dispatch());
            yield return Frames();
        }

        IEnumerator CloseAll()
        {
            _root.Windows.CloseAll();
            yield return Frames();
        }

        // D15: a troca de mapa fecha sem envio; a lista que chega durante o carregamento abre a janela e fica.
        [UnityTest]
        public IEnumerator MapChange_ClosesWithoutSending()
        {
            IdentifyList(KnifeIndex);
            yield return Frames();

            _client.Deliver(new MAP_CHANGE(new byte[20]));
            yield return Frames();
            Assert.IsFalse(IsOpen);
            Assert.IsNull(_session.Inventory.IdentifyList);
            AssertSent();

            IdentifyList(SwordIndex);
            _session.BeginMap(new OpenGrid());
            yield return Frames();
            Assert.IsTrue(IsOpen);
            Assert.AreEqual(1, Window.RowCount);
        }

        // Um item que sai ou é identificado não dispara IdentifyChanged: a linha some pela versão do inventário.
        [UnityTest]
        public IEnumerator Rows_Vanish_AndWithoutRowsTheListIsCancelled()
        {
            IdentifyList(KnifeIndex, SwordIndex);
            yield return Frames();

            Delete(KnifeIndex);
            yield return Frames();
            Assert.IsTrue(IsOpen);
            Assert.AreEqual(1, Window.RowCount);
            Assert.AreEqual("Sabre", Window.RowText(0));
            Assert.AreEqual(SwordIndex, Window.SelectedIndex);
            AssertSent();

            IdentifyAck(SwordIndex);
            yield return Frames();
            Assert.IsFalse(IsOpen);
            Assert.IsNull(_session.Inventory.IdentifyList);
            AssertSent(-1);
        }

        // Lista do servidor não é confiável: índice repetido, vazio ou fora da faixa não vira linha; sem nenhuma, cancela.
        [UnityTest]
        public IEnumerator HostileList_ShowsOneRowPerItem_AndAnUselessOneIsCancelled()
        {
            var many = new int[2000];
            for (int i = 0; i < many.Length; i++) many[i] = i % 2 == 0 ? KnifeIndex : 0xFFFF;
            IdentifyList(many);
            yield return Frames();
            Assert.AreEqual(1, Window.RowCount);
            AssertSent();

            IdentifyList(0, 1, 50, 0xFFFF);
            yield return Frames();
            Assert.IsFalse(IsOpen);
            AssertSent(-1);

            IdentifyList();
            yield return Frames();
            Assert.IsFalse(IsOpen);
            AssertSent(-1);
        }
    }
}
