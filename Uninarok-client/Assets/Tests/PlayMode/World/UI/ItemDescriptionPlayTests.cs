using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0026 FR-9 (PLAN-0026 4.7, 6): a janela de descrição de item, pedida pela janela de inventário e pelo
    // InventoryBinder.ShowDescription (o caminho da barra), num UiRoot de verdade.
    public class ItemDescriptionPlayTests
    {
        const uint Potion = 501, Knife = 1201, PoringCard = 4001;
        const ushort PotionIndex = 2, KnifeIndex = 3;
        const byte Healing = 0, Weapon = 5;

        sealed class MemoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        GameObject _go, _binderObject;
        UiRoot _root;
        UiSettings _uiSettings;
        WorldSettings _worldSettings;
        NetworkFlow _flow;
        WorldSession _session;
        ItemTableAsset _itemTable;
        InventoryBinder _binder;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("Item Description UI");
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

            var client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _worldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            _session = new WorldSession(client, _flow, new ServerClock(clock), _worldSettings);

            _itemTable = ScriptableObject.CreateInstance<ItemTableAsset>();
            _itemTable.Records = new[]
            {
                Record(Potion, "Poção Vermelha", 0, "Recupera HP.", "Peso: &lt;7&gt;"),
                Record(Knife, "Faca", 3, "Uma faca.", "Ataque: 17", "Peso: 40"),
                Record(PoringCard, "Carta Poring", 0, "Sorte +2."),
            };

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
            yield return Frames();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_binderObject);
            Object.Destroy(_go);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            Object.Destroy(_uiSettings);
            Object.Destroy(_worldSettings);
            Object.Destroy(_itemTable);
        }

        static ItemTableAsset.Record Record(uint id, string name, int slots, params string[] description) => new ItemTableAsset.Record
        {
            Id = id, Name = name, UnidentifiedName = "?" + name, Slots = slots, Icon = -1, UnidentifiedIcon = -1,
            Description = description, UnidentifiedDescription = new[] { "Não identificado." },
            Illustration = -1, UnidentifiedIllustration = -1,
        };

        void Store(ushort index, uint id, byte type, bool identified = true, byte refine = 0, ItemCards cards = default) =>
            _session.Inventory.Store(new InventoryItem(index, id, type, 1, identified, refine: refine, cards: cards, location: 2));

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static IEnumerator RightClick(VisualElement element)
        {
            var mouse = new Event { type = EventType.MouseDown, button = 1, mousePosition = element.worldBound.center };
            using (PointerDownEvent down = PointerDownEvent.GetPooled(mouse))
            {
                down.target = element;
                element.SendEvent(down);
            }
            mouse.type = EventType.MouseUp;
            using (PointerUpEvent up = PointerUpEvent.GetPooled(mouse))
            {
                up.target = element;
                element.SendEvent(up);
            }
            yield return Frames();
        }

        static IEnumerator Hover(VisualElement element)
        {
            var mouse = new Event { type = EventType.MouseMove, mousePosition = element.worldBound.center };
            using (PointerMoveEvent move = PointerMoveEvent.GetPooled(mouse))
            {
                move.target = element;
                element.SendEvent(move);
            }
            yield return Frames();
        }

        ItemDescriptionWindow Description => _binder.Description;

        static bool Shown(VisualElement element) => element.resolvedStyle.display == DisplayStyle.Flex;

        // Um estado por encaixe: 'c' carta, 'l' livre, 'x' desabilitado.
        string CardStates()
        {
            string states = string.Empty;
            for (int i = 0; i < ItemCards.Count; i++)
            {
                VisualElement slot = Description.CardSlot(i);
                if (slot.ClassListContains("item-desc__card--filled")) states += "c";
                else if (slot.ClassListContains("item-desc__card--free")) states += "l";
                else if (slot.ClassListContains("item-desc__card--disabled")) states += "x";
            }
            return states;
        }

        // FR-9: o botão direito abre, em outro item troca o conteúdo, no mesmo fecha; fechar o inventário não a fecha.
        [UnityTest]
        public IEnumerator RightClick_Opens_Switches_AndClosesOnTheSameItem()
        {
            Store(PotionIndex, Potion, Healing);
            Store(KnifeIndex, Knife, Weapon, refine: 7);
            _binder.Toggle();
            yield return Frames();
            InventoryView view = _binder.View;

            yield return RightClick(view.SlotAt(0));
            UiWindow window = Description.Window;
            Assert.IsTrue(window.IsOpen);
            Assert.AreEqual(ItemDescriptionWindow.WindowId, window.Id);
            Assert.AreEqual("Poção Vermelha", Description.TitleText);
            Assert.AreEqual(2, Description.LineCount);
            Assert.AreEqual("Peso: <noparse><</noparse>7&gt;", Description.LineText(1), "o '<' escapado volta a aparecer");
            Assert.IsFalse(Shown(Description.CardRow), "consumível não tem encaixes");
            Assert.IsFalse(Shown(Description.Illustration), "sem ilustração");

            _binder.Model.SelectTab(InventoryTab.Equip);
            view.Refresh();
            yield return Frames();
            yield return RightClick(view.SlotAt(0));
            Assert.AreSame(window, Description.Window);
            Assert.IsTrue(window.IsOpen, "outro item troca o conteúdo");
            Assert.AreEqual("+7 Faca [3]", Description.TitleText);
            Assert.AreEqual(3, Description.LineCount);
            Assert.AreEqual("Uma faca.", Description.LineText(0));

            _binder.Toggle();
            yield return Frames();
            Assert.IsTrue(window.IsOpen, "o inventário fecha, a descrição fica");
            _binder.Toggle();
            yield return Frames();

            yield return RightClick(view.SlotAt(0));
            Assert.IsFalse(window.IsOpen, "o mesmo item fecha");
            yield return RightClick(view.SlotAt(0));
            Assert.IsTrue(window.IsOpen, "e reabre");
        }

        // FR-9: com a skin, o rodapé (borda arredondada de baixo) aparece como nas outras janelas, com a altura da imagem.
        [UnityTest]
        public IEnumerator Window_ShowsTheSkinnedFooter()
        {
            Store(KnifeIndex, Knife, Weapon);
            _binder.ShowDescription(Knife);
            yield return Frames();

            VisualElement footer = Description.Window.Footer;
            Assert.IsTrue(footer.ClassListContains("ui-window__footer--skinned"), "o skin do projeto tem o rodapé");
            Assert.AreEqual(DisplayStyle.Flex, footer.resolvedStyle.display);
            Assert.Greater(footer.layout.height, 0f);
            Assert.AreEqual(footer.layout.yMin, Description.Window.Q("window-content").layout.yMax, 0.5f, "logo abaixo do conteúdo");
            Assert.AreEqual(Description.Window.layout.height, footer.layout.yMax, 0.5f, "fecha a janela embaixo");
        }

        // FR-9: a arma com 1 carta mostra a carta (nome no tooltip), os encaixes livres e o que sobra desabilitado.
        [UnityTest]
        public IEnumerator Weapon_WithOneCard_ShowsCardAndFreeSlots()
        {
            Store(KnifeIndex, Knife, Weapon, cards: new ItemCards(PoringCard, 0, 0, 0));
            _binder.ShowDescription(Knife);
            yield return Frames();

            Assert.IsTrue(Shown(Description.CardRow));
            Assert.AreEqual("cllx", CardStates());

            yield return Hover(Description.CardSlot(0));
            Assert.IsTrue(Shown(Description.Tooltip));
            Assert.AreEqual("Carta Poring", Description.Tooltip.text);
            yield return Hover(Description.CardSlot(1));
            Assert.IsFalse(Shown(Description.Tooltip), "encaixe livre não tem nome");
        }

        // FR-9: item forjado e valores que não são item (ovo de pet) não viram carta; não identificado não mostra encaixes.
        [UnityTest]
        public IEnumerator SpecialAndUnknownValues_AreNotCards_AndUnidentifiedHasNoSlots()
        {
            Store(KnifeIndex, Knife, Weapon, cards: new ItemCards(0x00FF, PoringCard, 0, 0));
            _binder.ShowDescription(Knife);
            yield return Frames();
            Assert.AreEqual("lllx", CardStates(), "forjado");

            _binder.ShowDescription(Knife);   // fecha
            Store(KnifeIndex, Knife, Weapon, cards: new ItemCards(0, 0, 125, 1));
            _binder.ShowDescription(Knife);
            yield return Frames();
            Assert.AreEqual("lllx", CardStates(), "ovo de pet");

            _binder.ShowDescription(Knife);
            Store(KnifeIndex, Knife, Weapon, identified: false, cards: new ItemCards(PoringCard, 0, 0, 0));
            _binder.ShowDescription(Knife);
            yield return Frames();
            Assert.IsFalse(Shown(Description.CardRow));
            Assert.AreEqual("?Faca", Description.TitleText);
            Assert.AreEqual("Não identificado.", Description.LineText(0));
        }

        // FR-9, FR-20: pela barra vale a instância de menor índice; sem nenhuma, identificado e sem encaixes; o mesmo id fecha.
        [UnityTest]
        public IEnumerator ShowDescription_UsesLowestIndex_AndTogglesByItemId()
        {
            Store(5, Knife, Weapon, refine: 2);
            Store(KnifeIndex, Knife, Weapon, refine: 9, cards: new ItemCards(PoringCard, PoringCard, 0, 0));

            _binder.ShowDescription(Knife);
            yield return Frames();
            Assert.IsNull(_binder.View, "a janela de inventário nem existe");
            Assert.AreEqual("+9 Faca [3]", Description.TitleText);
            Assert.AreEqual("cclx", CardStates());

            _binder.ShowDescription(Potion);
            yield return Frames();
            Assert.IsTrue(Description.Window.IsOpen);
            Assert.AreEqual("Poção Vermelha", Description.TitleText, "sem nenhuma no inventário");
            Assert.IsFalse(Shown(Description.CardRow));

            _binder.ShowDescription(Potion);
            yield return Frames();
            Assert.IsFalse(Description.Window.IsOpen);
        }
    }
}
