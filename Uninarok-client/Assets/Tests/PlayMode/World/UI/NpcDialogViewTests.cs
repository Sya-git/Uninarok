using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using Uninarok.World.UI;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0028 FR-1 a FR-7, FR-10, FR-12 (PLAN-0028 4.5, 4.6 e 6): as vistas e o binder da conversa com NPCs, em um painel
    // real e sem servidor.
    public class NpcDialogViewTests : InputTestFixture
    {
        sealed class Positions : IWindowPositionStore
        {
            public bool TryLoad(string id, out Vector2 position)
            {
                position = default;
                return false;
            }

            public void Save(string id, Vector2 position) { }
        }

        GameObject _go;
        VisualElement _layer;
        StyleSheet _styles;
        VisualTreeAsset _textTree, _menuTree, _menuRowTree, _inputTree;

        public override void Setup()
        {
            base.Setup(); // dispositivos simulados, para as teclas
            _go = new GameObject("Npc Dialog Views");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _go.SetActive(true);
            _layer = new VisualElement { pickingMode = PickingMode.Ignore };
            _layer.style.position = Position.Absolute;
            _layer.style.left = _layer.style.top = _layer.style.right = _layer.style.bottom = 0f;
            document.rootVisualElement.Add(_layer);
            _styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Npc/NpcDialog.uss");
            _textTree = Tree("NpcTextBox");
            _menuTree = Tree("NpcMenu");
            _menuRowTree = Tree("NpcMenuRow");
            _inputTree = Tree("NpcInput");
        }

        // Os .uxml das caixas da conversa (Assets/UI/Npc/).
        internal static VisualTreeAsset Tree(string name) =>
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Npc/" + name + ".uxml");

        // O que o NpcDialogBinder precisa da pasta Assets/UI/Npc/, como na cena Bootstrap.
        internal static void WireAssets(NpcDialogBinder binder)
        {
            binder.Styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Npc/NpcDialog.uss");
            binder.TextBoxTree = Tree("NpcTextBox");
            binder.MenuTree = Tree("NpcMenu");
            binder.MenuRowTree = Tree("NpcMenuRow");
            binder.InputTree = Tree("NpcInput");
            binder.IllustrationTree = Tree("NpcIllustration");
        }

        [UnityTearDown]
        public IEnumerator TearDownViews()
        {
            Object.Destroy(_go);
            yield return null;
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Cliques do botão esquerdo no meio do elemento; o segundo de um duplo clique vem com clickCount 2. Os eventos vão
        // direto ao painel: em batch mode, sem a Game View em foco, o mouse do Input System não chega ao UI Toolkit.
        static IEnumerator Click(VisualElement element, int times = 1)
        {
            for (int i = 1; i <= times; i++)
            {
                var mouse = new Event
                {
                    type = EventType.MouseDown, button = 0, clickCount = i, mousePosition = element.worldBound.center,
                };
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
            }
            yield return Frames();
        }

        // A tecla vai ao elemento focado, como na digitação.
        static IEnumerator Type(VisualElement box, string text)
        {
            foreach (char c in text)
            {
                var focused = (VisualElement)box.focusController.focusedElement;
                using (KeyDownEvent down = KeyDownEvent.GetPooled(c, KeyCode.None, EventModifiers.None))
                {
                    down.target = focused.Q<TextElement>() ?? focused;
                    focused.SendEvent(down);
                }
                yield return null;
            }
            yield return Frames();
        }

        static bool HasFocus(TextField field)
        {
            var focused = field.panel.focusController.focusedElement as VisualElement;
            return focused != null && (focused == field || field.Contains(focused));
        }

        static UiKeyboard Keyboard() => new UiKeyboard(() => Time.frameCount, () => false);

        static List<string> Options(int count)
        {
            var options = new List<string>();
            for (int i = 0; i < count; i++) options.Add("Option " + i);
            return options;
        }

        static void AssertVisible(NpcMenuView menu)
        {
            Rect row = menu.Rows[menu.SelectedIndex].worldBound, view = menu.Scroll.contentViewport.worldBound;
            Assert.GreaterOrEqual(row.yMin, view.yMin - 1f, "linha " + menu.SelectedIndex + " acima da área visível");
            Assert.LessOrEqual(row.yMax, view.yMax + 1f, "linha " + menu.SelectedIndex + " abaixo da área visível");
        }

        [UnityTest]
        public IEnumerator Menu_ClickSelects_DoubleClickAndOkChoose_CancelAsks()
        {
            var menu = new NpcMenuView(_layer, new Positions(), null, _styles, _menuTree, _menuRowTree);
            var chosen = new List<int>();
            int cancelled = 0;
            menu.Chosen += chosen.Add;
            menu.CancelClicked += () => cancelled++;
            menu.Refresh(NpcPrompt.Menu, Options(3));
            yield return Frames();
            Assert.AreEqual(0, menu.SelectedIndex, "a primeira vem selecionada");

            yield return Click(menu.Rows[2]);
            Assert.AreEqual(2, menu.SelectedIndex, "um clique seleciona");
            Assert.IsEmpty(chosen, "um clique não escolhe");

            menu.Refresh(NpcPrompt.Menu, Options(3));
            Assert.AreEqual(2, menu.SelectedIndex, "as mesmas opções mantêm a seleção");

            yield return Click(menu.Rows[1], times: 2);
            CollectionAssert.AreEqual(new[] { 1 }, chosen, "duplo clique escolhe a linha");

            yield return Click(menu.OkButton);
            CollectionAssert.AreEqual(new[] { 1, 1 }, chosen, "OK escolhe a selecionada");

            yield return Click(menu.CancelButton);
            Assert.AreEqual(1, cancelled);

            menu.Refresh(NpcPrompt.None, null);
            Assert.AreEqual(-1, menu.SelectedIndex);
            menu.Confirm();
            Assert.AreEqual(2, chosen.Count, "escondido, não escolhe");
        }

        [UnityTest]
        public IEnumerator Menu_ArrowsMoveWithoutWrapping_AndKeepTheSelectionVisible()
        {
            var menu = new NpcMenuView(_layer, new Positions(), null, _styles, _menuTree, _menuRowTree);
            menu.Refresh(NpcPrompt.Menu, Options(30));
            yield return Frames();

            menu.MoveSelection(-1);
            Assert.AreEqual(0, menu.SelectedIndex, "não dá a volta para o fim");

            for (int i = 1; i < 30; i++)
            {
                menu.MoveSelection(1);
                yield return Frames(1);
                Assert.AreEqual(i, menu.SelectedIndex);
                AssertVisible(menu);
            }
            Assert.Greater(menu.Scroll.scrollOffset.y, 0f, "a lista rolou");

            menu.MoveSelection(1);
            Assert.AreEqual(29, menu.SelectedIndex, "não dá a volta para o começo");

            for (int i = 28; i >= 0; i--)
            {
                menu.MoveSelection(-1);
                yield return Frames(1);
                Assert.AreEqual(i, menu.SelectedIndex);
                AssertVisible(menu);
            }
        }

        [UnityTest]
        public IEnumerator Illustration_FollowsThePosition_StaysAtTheBack_And255OrNoSpriteHides()
        {
            var texture = new Texture2D(40, 60);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 40f, 60f), Vector2.zero);
            var other = new VisualElement();
            _layer.Add(other);
            var view = new NpcIllustrationView(_layer, Tree("NpcIllustration"));
            VisualElement image = view.Image;
            yield return Frames();
            Assert.AreEqual(0, _layer.IndexOf(image), "no fundo da camada");
            Assert.AreEqual(PickingMode.Ignore, image.pickingMode);
            Assert.AreEqual(DisplayStyle.None, image.resolvedStyle.display, "sem imagem, escondida");

            // Canto superior esquerdo esperado, como fração do espaço que sobra na camada.
            var expected = new[]
            {
                new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            };
            // De trás para a frente também, para uma posição não herdar os lados da anterior.
            foreach (int position in new[] { 0, 1, 2, 3, 4, 2, 1, 0 })
            {
                view.Refresh(sprite, (byte)position);
                yield return Frames();
                Rect area = _layer.worldBound, bound = image.worldBound;
                Assert.AreEqual(DisplayStyle.Flex, image.resolvedStyle.display);
                Assert.AreEqual(40f, bound.width, 1f);
                Assert.AreEqual(60f, bound.height, 1f);
                Assert.AreEqual(area.x + (area.width - 40f) * expected[position].x, bound.x, 1f, "x da posição " + position);
                Assert.AreEqual(area.y + (area.height - 60f) * expected[position].y, bound.y, 1f, "y da posição " + position);
            }

            view.Refresh(sprite, 255);
            yield return Frames();
            Assert.AreEqual(DisplayStyle.None, image.resolvedStyle.display, "255 esconde");

            view.Refresh(sprite, 2);
            view.Refresh(null, 2);
            yield return Frames();
            Assert.AreEqual(DisplayStyle.None, image.resolvedStyle.display, "sem sprite, esconde");

            Object.Destroy(sprite);
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator Input_Number_TakesOnlyDigits_UpToTen_ClampedToInt_EmptyNotSent()
        {
            var input = new NpcInputView(_layer, new Positions(), Keyboard(), null, _styles, _inputTree);
            var numbers = new List<int>();
            var texts = new List<string>();
            input.NumberEntered += numbers.Add;
            input.TextEntered += texts.Add;
            input.Refresh(NpcPrompt.Number);
            yield return Frames();

            input.Confirm();
            Assert.IsEmpty(numbers, "vazio não envia");

            yield return Type(input.Box, "a1-0 b0.");
            Assert.AreEqual("100", input.Field.value, "digitado, só entram os dígitos");

            input.Refresh(NpcPrompt.Number);
            Assert.AreEqual("100", input.Field.value, "o mesmo pedido mantém o digitado");

            yield return Click(input.OkButton);
            CollectionAssert.AreEqual(new[] { 100 }, numbers);

            // Respondido, o pedido fecha; o seguinte abre a caixa de novo, focada.
            input.Refresh(NpcPrompt.None);
            input.Refresh(NpcPrompt.Number);
            yield return Frames();
            input.Field.value = "1x2y3";
            yield return Frames();
            Assert.AreEqual("123", input.Field.value, "colado, só ficam os dígitos");

            input.Field.value = "";
            yield return Frames();
            yield return Type(input.Box, "999999999999");
            Assert.AreEqual("9999999999", input.Field.value, "até 10 dígitos");
            input.Confirm();
            CollectionAssert.AreEqual(new[] { 100, int.MaxValue }, numbers);

            input.Field.value = "abc";
            yield return Frames();
            input.Confirm();
            Assert.AreEqual(2, numbers.Count, "só letras fica vazio e não envia");
            Assert.IsEmpty(texts);
        }

        [UnityTest]
        public IEnumerator Input_Text_AcceptsAnyCharacter_UpToSeventy_EmptyNotSent()
        {
            var input = new NpcInputView(_layer, new Positions(), Keyboard(), null, _styles, _inputTree);
            var texts = new List<string>();
            input.TextEntered += texts.Add;
            input.Refresh(NpcPrompt.Text);
            yield return Frames();

            input.Confirm();
            Assert.IsEmpty(texts, "vazio não envia");

            yield return Type(input.Box, "Olá 1!");
            input.Confirm();
            CollectionAssert.AreEqual(new[] { "Olá 1!" }, texts);

            yield return Type(input.Box, new string('a', 80));
            Assert.AreEqual(70, input.Field.value.Length);
        }

        [UnityTest]
        public IEnumerator Input_HoldsTheKeyboardAndFocusWhileOpen_AndReleasesAtTheEnd()
        {
            UiKeyboard keyboard = Keyboard();
            var input = new NpcInputView(_layer, new Positions(), keyboard, null, _styles, _inputTree);
            yield return Frames();
            Assert.IsFalse(keyboard.Captured, "fechada, não captura");
            Assert.AreEqual(DisplayStyle.None, input.Box.resolvedStyle.display);

            input.Refresh(NpcPrompt.Number);
            yield return Frames();
            Assert.IsTrue(keyboard.Captured);
            Assert.IsTrue(HasFocus(input.Field), "o campo abre focado");

            yield return Type(input.Box, "5");
            input.Refresh(NpcPrompt.None);
            yield return Frames();
            Assert.IsFalse(keyboard.Captured, "o fim da conversa solta o teclado");
            Assert.IsFalse(HasFocus(input.Field));
            Assert.AreEqual(DisplayStyle.None, input.Box.resolvedStyle.display);

            input.Refresh(NpcPrompt.Text);
            yield return Frames();
            Assert.IsTrue(keyboard.Captured);
            Assert.IsTrue(HasFocus(input.Field), "reaberta, volta focada");
            Assert.IsEmpty(input.Field.value, "reaberta, vem vazia");

            // Uma captura só, mesmo passando de um pedido ao outro sem fechar.
            input.Refresh(NpcPrompt.Number);
            input.Refresh(NpcPrompt.Close);
            yield return Frames();
            Assert.IsFalse(keyboard.Captured);
        }

        // Arrasta com o botão esquerdo, a partir de um ponto do próprio elemento (o fundo ou a borda). Como no Click, os
        // eventos vão direto ao painel.
        static IEnumerator Drag(VisualElement element, Vector2 from, Vector2 delta)
        {
            var mouse = new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = from };
            using (PointerDownEvent down = PointerDownEvent.GetPooled(mouse))
            {
                down.target = element;
                element.SendEvent(down);
            }

            mouse.type = EventType.MouseDrag;
            mouse.mousePosition = from + delta;
            using (PointerMoveEvent move = PointerMoveEvent.GetPooled(mouse))
            {
                move.target = element;
                element.SendEvent(move);
            }

            mouse.type = EventType.MouseUp;
            using (PointerUpEvent up = PointerUpEvent.GetPooled(mouse))
            {
                up.target = element;
                element.SendEvent(up);
            }
            yield return Frames();
        }

        // FR-10: as três caixas arrastam pelo fundo e voltam onde ficaram, pelo PlayerPrefs.
        [UnityTest]
        public IEnumerator Boxes_AreDragged_AndRememberThePositionInPlayerPrefs()
        {
            var ids = new[] { NpcTextBoxView.PositionId, NpcMenuView.PositionId, NpcInputView.PositionId };
            var previous = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                string key = "Uninarok.UI.Window." + ids[i];
                previous[i] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
                PlayerPrefs.DeleteKey(key);
            }

            try
            {
                VisualElement[] Open()
                {
                    var positions = new WindowPositionStore();
                    var text = new NpcTextBoxView(_layer, positions, null, _styles, _textTree);
                    var menu = new NpcMenuView(_layer, positions, null, _styles, _menuTree, _menuRowTree);
                    var input = new NpcInputView(_layer, positions, Keyboard(), null, _styles, _inputTree);
                    return new[] { text.Box, menu.Box, input.Box };
                }

                VisualElement[] boxes = Open();
                var saved = new Vector2[ids.Length];
                for (int i = 0; i < ids.Length; i++)
                {
                    // Uma de cada vez à vista, para uma não cobrir o ponto de arrasto da outra.
                    foreach (VisualElement box in boxes) box.style.display = DisplayStyle.None;
                    boxes[i].style.display = DisplayStyle.Flex;
                    yield return Frames();

                    Vector2 start = boxes[i].layout.position, grip = boxes[i].worldBound.min + new Vector2(3f, 3f);
                    Assert.AreSame(boxes[i], boxes[i].panel.Pick(grip), "o fundo pega o ponteiro em " + ids[i]);
                    yield return Drag(boxes[i], grip, new Vector2(60f + 10f * i, 50f));

                    saved[i] = boxes[i].layout.position;
                    Assert.AreEqual(start.x + 60f + 10f * i, saved[i].x, 1.5f, "x arrastado de " + ids[i]);
                    Assert.AreEqual(start.y + 50f, saved[i].y, 1.5f, "y arrastado de " + ids[i]);
                    Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.UI.Window." + ids[i]), "salvo em " + ids[i]);
                }

                _layer.Clear();
                boxes = Open();
                for (int i = 0; i < ids.Length; i++)
                {
                    boxes[i].style.display = DisplayStyle.Flex;
                    yield return Frames();
                    Assert.AreEqual(saved[i].x, boxes[i].layout.x, 1.5f, "x lembrado de " + ids[i]);
                    Assert.AreEqual(saved[i].y, boxes[i].layout.y, 1.5f, "y lembrado de " + ids[i]);
                }
            }
            finally
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    string key = "Uninarok.UI.Window." + ids[i];
                    if (previous[i] == null) PlayerPrefs.DeleteKey(key);
                    else PlayerPrefs.SetString(key, previous[i]);
                }
                PlayerPrefs.Save();
            }
        }

        // FR-3 (cliente original): texto curto começa no topo da caixa; texto longo continua rolando até o fim.
        [UnityTest]
        public IEnumerator TextBox_ShortTextStartsAtTheTop_LongTextScrollsToTheEnd()
        {
            var view = new NpcTextBoxView(_layer, new Positions(), null, _styles, _textTree);
            view.Refresh(true, "[Kafra]\nBem-vinda.\nPosso ajudar?", NpcPrompt.Next);
            yield return Frames(10);

            Assert.GreaterOrEqual(view.Scroll.scrollOffset.y, 0f, "sem deslocamento negativo");
            Assert.AreEqual(view.Scroll.contentViewport.worldBound.yMin, view.Text.worldBound.yMin, 0.5f, "o texto curto começa no topo");

            string longText = string.Join("\n", Enumerable.Range(1, 30).Select(i => "Linha " + i));
            view.Refresh(true, longText, NpcPrompt.Next);
            yield return Frames(10);

            Assert.Greater(view.Scroll.verticalScroller.highValue, 0f);
            Assert.AreEqual(view.Scroll.verticalScroller.highValue, view.Scroll.scrollOffset.y, 0.5f, "o texto longo rola até o fim");

            view.Refresh(true, "Curto", NpcPrompt.Next);
            yield return Frames(10);
            Assert.AreEqual(0f, view.Scroll.scrollOffset.y, 0.5f, "voltando a um texto curto, volta ao topo");
        }

        // FR-3 (PLAN-0028 9): o TextCore não interpreta o '<' do servidor. Medido contra o mesmo texto sem rich text.
        [UnityTest]
        public IEnumerator TextBox_ServerTags_AreDrawnLiterally()
        {
            var view = new NpcTextBoxView(_layer, new Positions(), null, _styles, _textTree);
            view.Refresh(true, "", NpcPrompt.None);
            var literal = new Label { enableRichText = false };
            literal.AddToClassList("npc-text-box__text");
            view.Scroll.Add(literal);
            yield return Frames();

            Vector2 Measure(Label label, string text) => label.MeasureTextSize(
                text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);

            foreach (string server in new[]
            {
                "<b>bold</b>", "<color=#FF0000>red</color>", "<size=40>big", "</noparse><size=40>big",
                "<noparse><b>x", "a < b <<br>c",
            })
            {
                Vector2 expected = Measure(literal, server);
                Assert.Greater(expected.x, 0f, "o texto foi medido");
                // Controle: sem o escape a marca é interpretada, e a medida muda.
                Assert.AreNotEqual(expected, Measure(view.Text, server), "a medida não distingue " + server);

                Vector2 drawn = Measure(view.Text, RoColorText.ToRichText(server));
                Assert.AreEqual(expected.x, drawn.x, 1f, "largura de " + server);
                Assert.AreEqual(expected.y, drawn.y, 1f, "altura de " + server);
            }
        }

        // Cada carga pedida, para ver qual foi liberada e entregar o resultado depois.
        sealed class Loads : INpcIllustrationSource
        {
            public sealed class Load : IDisposable
            {
                public string Address;
                public Action<Sprite, string> Done;
                public int Released;

                public void Dispose() => Released++;
            }

            public readonly List<Load> All = new List<Load>();

            IDisposable INpcIllustrationSource.Load(string address, Action<Sprite, string> done)
            {
                var load = new Load { Address = address, Done = done };
                All.Add(load);
                return load;
            }
        }

        // FR-7 (PLAN-0028 4.7): um handle só, liberado na troca.
        [Test]
        public void IllustrationCache_ReleasesTheHandleWhenTheImageChanges()
        {
            var texture = new Texture2D(4, 4);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), Vector2.zero);
            var loads = new Loads();
            var cache = new NpcIllustrationCache(loads);

            cache.Show("Kafra.bmp");
            loads.All[0].Done(sprite, null);
            cache.Show("kafra");
            Assert.AreEqual(1, loads.All.Count, "o mesmo nome não recarrega");
            Assert.AreEqual(0, loads.All[0].Released);

            cache.Show("guide");
            Assert.AreEqual(1, loads.All[0].Released, "a troca libera a anterior");
            Assert.IsNull(cache.Sprite);

            // Troca antes de a carga terminar: a imagem atrasada não vale.
            cache.Show("sage");
            Assert.AreEqual(1, loads.All[1].Released);
            loads.All[1].Done(sprite, null);
            Assert.IsNull(cache.Sprite, "resultado de um nome que já não vale");

            cache.Show(null);
            Assert.AreEqual(1, loads.All[2].Released);
            cache.Release();
            foreach (Loads.Load load in loads.All) Assert.AreEqual(1, load.Released, load.Address + " liberada uma vez");

            Object.Destroy(sprite);
            Object.Destroy(texture);
        }

        const uint NpcId = 0x06000123;

        sealed class Illustrations : INpcIllustrationSource, IDisposable
        {
            public Sprite Sprite;
            public string Address;
            public int Released;

            public IDisposable Load(string address, Action<Sprite, string> done)
            {
                Address = address;
                done(Sprite, null);
                return this;
            }

            public void Dispose() => Released++;
        }

        static byte[] Payload(uint npc, string text = null)
        {
            var bytes = new List<byte>(BitConverter.GetBytes(npc));
            if (text != null)
            {
                bytes.AddRange(Encoding.ASCII.GetBytes(text));
                bytes.Add(0);
            }
            return bytes.ToArray();
        }

        // O clique no NPC é do OwnInput (coberto por OwnInputTests): aqui só o evento dele é levantado.
        static void PressNpc(OwnInput input, uint npc)
        {
            FieldInfo pressed = typeof(OwnInput).GetField("NpcPressed", BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action<uint>)pressed.GetValue(input))?.Invoke(npc);
        }

        static bool Shown(VisualElement element) => element.resolvedStyle.display == DisplayStyle.Flex;

        [UnityTest]
        public IEnumerator Binder_ClickOnNpcOpensTheBox_AndTheViewsAnswerTheModel()
        {
            var rig = new WorldBootstrapPlayTests.Rig();
            var uiObject = new GameObject("UI Root");
            var binderObject = new GameObject("Npc Dialog Binder");
            var settings = ScriptableObject.CreateInstance<UiSettings>();
            var texture = new Texture2D(40, 60);
            var illustrations = new Illustrations
            {
                Sprite = Sprite.Create(texture, new Rect(0f, 0f, 40f, 60f), Vector2.zero),
            };
            try
            {
                uiObject.SetActive(false);
                uiObject.AddComponent<UIDocument>().panelSettings =
                    AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
                var root = uiObject.AddComponent<UiRoot>();
                root.settings = settings;
                root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
                root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
                uiObject.SetActive(true);

                LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
                rig.Enter("nowhere.gat");
                yield return rig.WaitInGame();

                binderObject.SetActive(false);
                var input = binderObject.AddComponent<OwnInput>();
                var binder = binderObject.AddComponent<NpcDialogBinder>();
                binder.World = rig.World;
                binder.Input = input;
                binder.Root = root;
                WireAssets(binder);
                binder.UseIllustrations(new NpcIllustrationCache(illustrations));
                binderObject.SetActive(true);
                yield return Frames();
                Assert.IsFalse(Shown(binder.TextBox.Box), "sem conversa, escondida");

                rig.Client.ClearRecords();
                byte[] LastSent() => rig.Client.Sent[rig.Client.Sent.Count - 1].Bytes;
                void AssertSent(int id, string what)
                {
                    Assert.IsNotEmpty(rig.Client.Sent, what);
                    Assert.AreEqual(id, BitConverter.ToUInt16(LastSent(), 0), what);
                    rig.Client.ClearRecords();
                }

                // FR-1 a FR-3: o clique fala com o NPC, e a resposta abre a caixa já formatada.
                PressNpc(input, NpcId);
                AssertSent(0x0090, "clique no NPC");
                rig.Client.Deliver(new NPC_DIALOG_TEXT(
                    Payload(NpcId, "^FF0000Go to <NAVI>Prontera<INFO>1,2</INFO></NAVI> <b>")));
                rig.Client.Deliver(new NPC_DIALOG_NEXT(Payload(NpcId)));
                yield return Frames();
                Assert.IsTrue(Shown(binder.TextBox.Box), "a caixa abre");
                Assert.AreEqual("<color=#FF0000>Go to Prontera <noparse><</noparse>b></color>", binder.TextBox.Text.text);

                yield return Click(binder.TextBox.NextButton);
                AssertSent(0x00B9, "Avançar");
                Assert.IsEmpty(binder.TextBox.Text.text);

                // FR-5: as opções também passam pela formatação.
                rig.Client.Deliver(new NPC_DIALOG_MENU(Payload(NpcId, "^0000FFYes::<URL>No<INFO>x</INFO></URL>")));
                yield return Frames();
                Assert.IsTrue(Shown(binder.Menu.Box));
                Assert.AreEqual(2, binder.Menu.Rows.Count);
                Assert.AreEqual("<color=#0000FF>Yes</color>", binder.Menu.Rows[0].text);
                Assert.AreEqual("No", binder.Menu.Rows[1].text);
                yield return Click(binder.Menu.OkButton);
                AssertSent(0x00B8, "OK do menu");
                Assert.IsFalse(Shown(binder.Menu.Box));

                // FR-6
                rig.Client.Deliver(new NPC_INPUT_NUMBER(Payload(NpcId)));
                yield return Frames();
                Assert.IsTrue(Shown(binder.InputBox.Box));
                Assert.IsTrue(root.Keyboard.Captured);
                binder.InputBox.Field.value = "12";
                yield return Click(binder.InputBox.OkButton);
                AssertSent(0x0143, "número");
                Assert.IsFalse(Shown(binder.InputBox.Box));

                rig.Client.Deliver(new NPC_INPUT_TEXT(Payload(NpcId)));
                yield return Frames();
                binder.InputBox.Field.value = "abc";
                yield return Click(binder.InputBox.OkButton);
                AssertSent(0x01D5, "texto");

                // FR-7
                var image = new byte[65];
                Encoding.ASCII.GetBytes("Kafra.bmp").CopyTo(image, 0);
                image[64] = 2;
                rig.Client.Deliver(new NPC_ILLUSTRATION(image));
                yield return Frames();
                Assert.AreEqual("npc-illust/kafra", illustrations.Address);
                Assert.IsTrue(Shown(binder.IllustrationView.Image));

                rig.Client.Deliver(new NPC_DIALOG_CLOSE(Payload(NpcId)));
                yield return Frames();
                yield return Click(binder.TextBox.CloseButton);
                AssertSent(0x0146, "Fechar");
                Assert.IsFalse(Shown(binder.TextBox.Box));
                Assert.IsFalse(Shown(binder.IllustrationView.Image), "o fim da conversa tira a ilustração");
                Assert.AreEqual(1, illustrations.Released);

                rig.Client.Deliver(new NPC_DIALOG_MENU(Payload(NpcId, "A")));
                yield return Frames();
                yield return Click(binder.Menu.CancelButton);
                AssertSent(0x00B8, "Cancelar");
                Assert.IsFalse(Shown(binder.Menu.Box));

                // FR-12: o binder chama o Tick.
                rig.Client.Deliver(new PROGRESS_BAR(new byte[8]));
                yield return Frames();
                AssertSent(0x02F1, "barra de progresso");

                // Destruído com a entrada aberta, o binder solta o teclado.
                rig.Client.Deliver(new NPC_INPUT_TEXT(Payload(NpcId)));
                yield return Frames();
                Object.Destroy(binderObject);
                yield return Frames();
                Assert.IsFalse(root.Keyboard.Captured);
            }
            finally
            {
                Object.Destroy(binderObject);
                Object.Destroy(uiObject);
                rig.Dispose();
                Object.Destroy(illustrations.Sprite);
                Object.Destroy(texture);
                Object.Destroy(settings);
            }
        }

        // Aperta e solta a tecla, com quadros entre um evento e outro.
        IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return Frames();
        }

        // O Enter como o UI Toolkit o entrega ao campo focado.
        static IEnumerator ReturnOnFocused(VisualElement box)
        {
            var focused = (VisualElement)box.focusController.focusedElement;
            using (KeyDownEvent down = KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None))
            {
                down.target = focused.Q<TextElement>() ?? focused;
                focused.SendEvent(down);
            }
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = focused;
                focused.SendEvent(submit);
            }
            yield return Frames();
        }

        // FR-4 a FR-6 (PLAN-0028 4.6): as teclas, com o UiRoot, o UiWorldBinder e o OwnInput de verdade.
        [UnityTest]
        public IEnumerator Binder_Keys_EnterSpaceArrowsAndEscape()
        {
            Keyboard keys = InputSystem.AddDevice<Keyboard>();
            var rig = new WorldBootstrapPlayTests.Rig();
            var uiObject = new GameObject("UI Root");
            var inputObject = new GameObject("Own Input");
            var uiBinderObject = new GameObject("Ui World Binder");
            var binderObject = new GameObject("Npc Dialog Binder");
            var settings = ScriptableObject.CreateInstance<UiSettings>();
            InputActionAsset actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/Scripts/World/View/WorldInputActions.inputactions"));
            try
            {
                uiObject.SetActive(false);
                uiObject.AddComponent<UIDocument>().panelSettings =
                    AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
                var root = uiObject.AddComponent<UiRoot>();
                root.settings = settings;
                root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
                root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
                uiObject.SetActive(true);

                inputObject.SetActive(false);
                var input = inputObject.AddComponent<OwnInput>();
                input.Actions = actions;
                inputObject.SetActive(true);

                uiBinderObject.SetActive(false);
                var ui = uiBinderObject.AddComponent<UiWorldBinder>();
                ui.Root = root;
                ui.Input = input;
                ui.World = rig.World;
                uiBinderObject.SetActive(true);

                LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
                rig.Enter("nowhere.gat");
                yield return rig.WaitInGame();

                binderObject.SetActive(false);
                var binder = binderObject.AddComponent<NpcDialogBinder>();
                binder.World = rig.World;
                binder.Input = input;
                binder.Root = root;
                binder.Ui = ui;
                WireAssets(binder);
                binder.UseIllustrations(new NpcIllustrationCache(new Illustrations()));
                binderObject.SetActive(true);
                yield return Frames();

                // Quem vem depois do NPC na pilha (o chat) só recebe o Enter que a conversa não consome.
                int passed = 0;
                root.Keyboard.Submit.Register(20, () =>
                {
                    passed++;
                    return true;
                });
                var window = new UiWindow("test.npcdialog.window", "w", root.Skin);
                root.Windows.Add(window, new Vector2(10f, 10f));

                void Sent(int id, string what)
                {
                    Assert.AreEqual(1, rig.Client.Sent.Count, what);
                    Assert.AreEqual(id, BitConverter.ToUInt16(rig.Client.Sent[0].Bytes, 0), what);
                    rig.Client.ClearRecords();
                }
                void NothingSent(string what) => Assert.IsEmpty(rig.Client.Sent, what);
                rig.Client.ClearRecords();

                yield return Tap(keys.enterKey);
                Assert.AreEqual(1, passed, "sem conversa o Enter passa");

                // Três falas só com o Enter e o Espaço.
                rig.Client.Deliver(new NPC_DIALOG_TEXT(Payload(NpcId, "a")));
                rig.Client.Deliver(new NPC_DIALOG_NEXT(Payload(NpcId)));
                yield return Frames();
                root.Windows.Open(window);
                yield return Tap(keys.escapeKey);
                NothingSent("o Esc não avança");
                Assert.IsFalse(window.IsOpen, "sem Fechar nem menu, o Esc passa à janela");

                yield return Tap(keys.enterKey);
                Sent(0x00B9, "Enter avança");
                yield return Tap(keys.enterKey);
                NothingSent("à espera do servidor");
                Assert.AreEqual(1, passed, "o Enter é consumido à espera do servidor");

                rig.Client.Deliver(new NPC_DIALOG_NEXT(Payload(NpcId)));
                yield return Frames();
                yield return Tap(keys.spaceKey);
                Sent(0x00B9, "Espaço avança");

                // Diálogo modal e entrada do jogo desligada: as teclas não são da conversa.
                rig.Client.Deliver(new NPC_DIALOG_NEXT(Payload(NpcId)));
                yield return Frames();
                root.Dialogs.Message("aviso");
                yield return Frames();
                yield return Tap(keys.spaceKey);
                yield return Tap(keys.enterKey);
                Assert.IsFalse(root.Dialogs.IsOpen, "o Enter foi do diálogo");
                NothingSent("com diálogo modal");
                input.InputEnabled = false;
                yield return Tap(keys.spaceKey);
                yield return Tap(keys.enterKey);
                NothingSent("com a entrada desligada");
                Assert.AreEqual(2, passed);
                input.InputEnabled = true;
                yield return Tap(keys.numpadEnterKey);
                Sent(0x00B9, "Enter do teclado numérico");

                // Menu: setas sem dar a volta, Espaço não escolhe, Enter escolhe, Esc cancela.
                rig.Client.Deliver(new NPC_DIALOG_MENU(Payload(NpcId, "A:B:C")));
                yield return Frames();
                yield return Tap(keys.upArrowKey);
                Assert.AreEqual(0, binder.Menu.SelectedIndex, "não dá a volta");
                for (int i = 0; i < 3; i++) yield return Tap(keys.downArrowKey);
                Assert.AreEqual(2, binder.Menu.SelectedIndex, "não dá a volta");
                yield return Tap(keys.upArrowKey);
                Assert.AreEqual(1, binder.Menu.SelectedIndex);
                yield return Tap(keys.spaceKey);
                NothingSent("Espaço não escolhe");
                yield return Tap(keys.enterKey);
                Assert.AreEqual(2, rig.Client.Sent[0].Bytes[6], "a segunda opção");
                Sent(0x00B8, "Enter do menu");

                rig.Client.Deliver(new NPC_DIALOG_MENU(Payload(NpcId, "A")));
                yield return Frames();
                root.Windows.Open(window);
                yield return Tap(keys.escapeKey);
                Assert.AreEqual(255, rig.Client.Sent[0].Bytes[6]);
                Sent(0x00B8, "Esc cancela o menu");
                Assert.IsTrue(window.IsOpen, "o Esc foi da conversa");

                // Entrada de texto focada: o Enter chega mesmo assim, e o Espaço é só texto.
                rig.Client.Deliver(new NPC_INPUT_TEXT(Payload(NpcId)));
                yield return Frames();
                Assert.IsTrue(HasFocus(binder.InputBox.Field));
                yield return Tap(keys.enterKey);
                yield return ReturnOnFocused(binder.InputBox.Box);
                NothingSent("vazio não envia");
                yield return Type(binder.InputBox.Box, "a");
                Assert.AreEqual("a", binder.InputBox.Field.value, "o Enter de antes não travou a digitação");
                yield return Tap(keys.spaceKey);
                Assert.AreEqual("a", binder.InputBox.Field.value, "a tecla Espaço não mexe no campo");
                NothingSent("Espaço não age na entrada");
                yield return Type(binder.InputBox.Box, " b");
                Assert.AreEqual("a b", binder.InputBox.Field.value, "nada do que se digita é interceptado");
                NothingSent("Espaço não age na entrada");
                // O mesmo Enter chega também ao campo, pelo UI Toolkit: o valor não muda antes do envio.
                yield return ReturnOnFocused(binder.InputBox.Box);
                Assert.AreEqual("a b", binder.InputBox.Field.value);
                NothingSent("só o Submit confirma");
                yield return Tap(keys.enterKey);
                Assert.AreEqual("a b", Encoding.ASCII.GetString(rig.Client.Sent[0].Bytes, 8, 3));
                Sent(0x01D5, "Enter confirma o texto");

                // Entrada de número.
                rig.Client.Deliver(new NPC_INPUT_NUMBER(Payload(NpcId)));
                yield return Frames();
                yield return Type(binder.InputBox.Box, "100");
                yield return Tap(keys.enterKey);
                Assert.AreEqual(100, BitConverter.ToInt32(rig.Client.Sent[0].Bytes, 6));
                Sent(0x0143, "Enter confirma o número");

                // Fechar: Esc, Enter e Espaço.
                foreach (ButtonControl key in new ButtonControl[] { keys.escapeKey, keys.enterKey, keys.spaceKey })
                {
                    rig.Client.Deliver(new NPC_DIALOG_TEXT(Payload(NpcId, "bye")));
                    rig.Client.Deliver(new NPC_DIALOG_CLOSE(Payload(NpcId)));
                    yield return Frames();
                    yield return Tap(key);
                    Sent(0x0146, "Fechar com " + key.name);
                    Assert.IsTrue(window.IsOpen);
                }

                yield return Tap(keys.escapeKey);
                Assert.IsFalse(window.IsOpen, "sem conversa, o Esc é da janela");

                // As pilhas não têm remoção: destruído, o binder deixa passar.
                Object.Destroy(binderObject);
                yield return Frames();
                int before = passed;
                yield return Tap(keys.enterKey);
                Assert.AreEqual(before + 1, passed);
            }
            finally
            {
                Object.Destroy(binderObject);
                Object.Destroy(uiBinderObject);
                Object.Destroy(inputObject);
                Object.Destroy(uiObject);
                rig.Dispose();
                Object.Destroy(actions);
                Object.Destroy(settings);
                PlayerPrefs.DeleteKey("Uninarok.UI.Window.test.npcdialog.window");
            }
        }
    }
}
