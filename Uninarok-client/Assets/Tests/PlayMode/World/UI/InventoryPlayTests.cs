using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0026 FR-3, FR-5 (PLAN-0026 4.6, 6): a janela de inventário com um UiRoot de verdade e a sessão sem servidor.
    public class InventoryPlayTests
    {
        const uint Potion = 501, Knife = 1201;
        const byte Healing = 0, Weapon = 5;

        sealed class MemoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        GameObject _go;
        UiRoot _root;
        UiSettings _uiSettings;
        WorldSettings _worldSettings;
        NetworkFlow _flow;
        WorldSession _session;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("Inventory UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _uiSettings = ScriptableObject.CreateInstance<UiSettings>();
            _root.settings = _uiSettings;
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _go.SetActive(true);

            var client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _worldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            _session = new WorldSession(client, _flow, new ServerClock(clock), _worldSettings);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_go);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            Object.Destroy(_uiSettings);
            Object.Destroy(_worldSettings);
        }

        // FR-3, FR-5: 20 poções num slot só, e a grade com o número de slots da fórmula.
        [UnityTest]
        public IEnumerator Grid_ShowsStackAmount_AndKeepsWholeRows()
        {
            OwnInventory inventory = _session.Inventory;
            inventory.Store(new InventoryItem(2, Potion, Healing, 20));
            inventory.Store(new InventoryItem(3, Knife, Weapon, 1));

            var view = new InventoryView(_root, AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset"),
                AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory.uss"), null, null);
            _root.Windows.Add(view.Window, new Vector2(10f, 10f));
            var model = new InventoryWindowModel(new MemoryPrefs());
            view.Bind(model, inventory, _session.Status);
            _root.Windows.Open(view.Window);
            yield return null;

            Assert.AreEqual(7 * 4, view.SlotCount, "grade cheia");
            Assert.AreEqual("20", view.SlotAt(0).AmountLabel.text);
            Assert.AreEqual(string.Empty, view.SlotAt(1).AmountLabel.text, "a faca é da aba Equip");
            Assert.AreEqual(4 * 32f, view.Grid.layout.height, 0.5f);
            Assert.AreEqual(7 * 32f, view.Grid.layout.width, 0.5f);
            Assert.AreEqual(view.SlotAt(0).worldBound.yMin, view.SlotAt(6).worldBound.yMin, 0.5f, "7 por linha");
            Assert.Greater(view.SlotAt(7).worldBound.yMin, view.SlotAt(0).worldBound.yMin);

            // 30 itens na aba Item com 7 colunas: 5 linhas, uma fora da vista.
            for (ushort index = 4; index < 33; index++) inventory.Store(new InventoryItem(index, Potion, Healing, 1));
            model.Resize(7, 3);
            model.SelectTab(InventoryTab.Equip);
            view.Refresh();
            Assert.AreEqual(7 * 3, view.SlotCount);
            Assert.AreEqual(string.Empty, view.SlotAt(0).AmountLabel.text, "equipamento não mostra quantidade");
            model.SelectTab(InventoryTab.Item);
            view.Refresh();
            Assert.AreEqual(5 * 7, view.SlotCount, "linhas inteiras para os itens que não cabem");
        }
    }
}
