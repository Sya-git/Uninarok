using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using Uninarok.World.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-1, FR-4 a FR-7, FR-10, FR-11, FR-14, FR-35, FR-36 (plano §4.6, §4.11, §6): a janela completa do chat, a
    // conversa 1:1, o anúncio e os menus. Escritos antes do código (T4.1).
    public class ChatWindowPlayTests : ChatPlayFixture
    {
        // ---- cores (T4.3) ----

        [UnityTest]
        public IEnumerator Colors_OwnTalkIsGreen_AndAWhisperIsYellow()
        {
            yield return InGameWithChat();
            // O personagem do rig não tem nome: a própria fala começa em " : ".
            _rig.Client.Deliver(new OWN_MESSAGE(Hex(Chars(" : minha fala") + "00")));
            ReceiveWhisper("Bob", "segredo");
            yield return Frames(5);

            Color own = LineWith("minha fala").resolvedStyle.color;
            Assert.IsTrue(own.g > own.r + 0.2f && own.g > own.b + 0.2f, $"FR-7: a própria fala é verde, veio {own}");
            Color whisper = LineWith("segredo").resolvedStyle.color;
            Assert.IsTrue(whisper.r > 0.7f && whisper.g > 0.7f && whisper.b < 0.6f, $"FR-7: o sussurro é amarelo, veio {whisper}");
        }

        [UnityTest]
        public IEnumerator PlayerLines_HaveRichTextOff_ServerMarkupIsConverted_AndTheSkinIsApplied()
        {
            yield return InGameWithChat();
            ReceiveWhisper("Bob", "<b>^FF0000jogador");
            Log.Add(new ChatLine { Kind = ChatKind.Notice, Category = ChatCategory.Notice, Text = "^FF0000servidor", Markup = true });
            yield return Frames(5);

            Label player = LineWith("jogador");
            Assert.IsFalse(player.enableRichText);
            StringAssert.EndsWith("<b>^FF0000jogador", player.text);
            Label server = LineWith("servidor");
            Assert.IsTrue(server.enableRichText);
            Assert.AreEqual("<color=#FF0000>servidor</color>", server.text);

            VisualElement frame = Window.Q("chat-frame");
            Assert.AreEqual(0, frame.childCount, "FR-1: sem as peças chatwin1_*");
            Assert.Greater(frame.resolvedStyle.borderLeftWidth, 0f, "borda fina");
            Assert.Less(frame.resolvedStyle.backgroundColor.a, 1f, "translúcido");
            Assert.IsNotNull(Window.Q("chat-bar").resolvedStyle.backgroundImage.sprite, "barra do ChatSkin");
        }

        // ---- altura e visibilidade (T4.4) ----

        float WindowHeight => Window.layout.height;

        [UnityTest]
        public IEnumerator Height_F10AndTheButton_CycleTheThreeSteps()
        {
            yield return InGameWithChat();
            var seen = new float[3];
            seen[0] = WindowHeight;
            yield return Tap(_keyboard.f10Key);
            seen[1] = WindowHeight;
            yield return Click(Window.Q<Button>("chat-height"));
            seen[2] = WindowHeight;
            yield return Tap(_keyboard.f10Key);
            Assert.AreEqual(seen[0], WindowHeight, 1f, "FR-5: em ciclo");

            var sorted = seen.OrderBy(h => h).ToArray();
            Assert.AreEqual(Heights[1] - Heights[0], sorted[1] - sorted[0], 1f, "os passos do ChatSettings");
            Assert.AreEqual(Heights[2] - Heights[1], sorted[2] - sorted[1], 1f);
        }

        [UnityTest]
        public IEnumerator Height_TheTopBorderDrags_BetweenTheSmallestAndTheLargest_AndIsRemembered()
        {
            yield return InGameWithChat();
            var steps = new float[3];
            for (int i = 0; i < 3; i++)
            {
                steps[i] = WindowHeight;
                yield return Tap(_keyboard.f10Key);
            }
            float smallest = steps.Min(), largest = steps.Max();

            yield return Drag(Window.Q("chat-resize"), new Vector2(0f, 2000f));
            Assert.AreEqual(smallest, WindowHeight, 1f, "preso no menor");
            yield return Drag(Window.Q("chat-resize"), new Vector2(0f, -37f));
            Assert.AreEqual(smallest + 37f, WindowHeight, 2f, "livre entre os passos");
            yield return Drag(Window.Q("chat-resize"), new Vector2(0f, -2000f));
            Assert.AreEqual(largest, WindowHeight, 1f, "preso no maior");
            yield return Drag(Window.Q("chat-resize"), new Vector2(0f, 53f));
            float dragged = WindowHeight;

            yield return RemoveChat();
            yield return AddChat();
            Assert.AreEqual(dragged, WindowHeight, 1f, "FR-5: lembrada");
        }

        [UnityTest]
        public IEnumerator AltF10_HidesAndShowsTheWindow_AndIsRemembered()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.f10Key, _keyboard.leftAltKey);
            Assert.AreEqual(DisplayStyle.None, Window.resolvedStyle.display, "FR-5: escondida");

            yield return RemoveChat();
            yield return AddChat();
            Assert.AreEqual(DisplayStyle.None, Window.resolvedStyle.display, "lembrada");

            yield return Tap(_keyboard.f10Key, _keyboard.leftAltKey);
            Assert.AreEqual(DisplayStyle.Flex, Window.resolvedStyle.display);
        }

        // ---- menu de contexto (T4.5) ----

        static object[] NewItem(string text, Action run, bool enabled = true) => new object[] { text, run, false, enabled, false };

        void ShowMenu(Vector2 at, params object[][] items)
        {
            var itemType = UiType("UiMenuItem");
            var list = Array.CreateInstance(itemType, items.Length);
            for (int i = 0; i < items.Length; i++) list.SetValue(Activator.CreateInstance(itemType, items[i]), i);
            var show = UiType("UiContextMenu").GetMethod("Show");
            Assert.IsNotNull(show, "UiContextMenu.Show");
            show.Invoke(null, new object[] { at, list });
        }

        [UnityTest]
        public IEnumerator ContextMenu_ClosesOnChoice_OnEsc_AndOnAClickOutside_WhichStaysInTheInterface()
        {
            yield return InGameWithChat();
            var window = new UiWindow("test.chatwindow.window", "w", _root.Skin);
            _root.Windows.Add(window, new Vector2(10f, 10f));
            _root.Windows.Open(window);
            var screenCentre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Assert.IsFalse(_root.IsOverUi(screenCentre), "o centro é o mundo");
            int chosen = 0;

            ShowMenu(new Vector2(100f, 100f), NewItem("um", () => chosen++), NewItem("apagado", () => chosen += 100, false));
            yield return Frames(5);
            Assert.IsTrue(Menu.ClassListContains("ui-blocks-world"));
            Assert.IsFalse(Item("apagado").enabledSelf);
            yield return Choose("um");
            Assert.AreEqual(1, chosen);
            Assert.IsNull(Menu, "fecha ao escolher");

            ShowMenu(new Vector2(100f, 100f), NewItem("um", () => chosen++));
            yield return Frames(5);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsNull(Menu, "fecha no Esc");
            Assert.IsTrue(window.IsOpen, "o Esc só fecha o menu (prioridade antes da janela)");

            ShowMenu(new Vector2(100f, 100f), NewItem("um", () => chosen++));
            yield return Frames(5);
            Assert.IsTrue(Backdrop.ClassListContains("ui-blocks-world"));
            Assert.IsTrue(_input.Blocked(screenCentre), "com o menu aberto o clique não chega ao mundo");
            yield return Click(Backdrop);
            Assert.IsNull(Menu, "fecha com o clique fora");
            Assert.AreEqual(1, chosen);
            Assert.AreEqual(0, Sent(PacketIds.REQUEST_MOVE), "o personagem não anda");
        }

        [UnityTest]
        public IEnumerator ContextMenu_StaysInsideTheScreen()
        {
            yield return InGameWithChat();
            ShowMenu(new Vector2(100000f, 100000f), NewItem("um", () => { }));
            yield return Frames(5);
            Rect menu = Menu.worldBound, screen = _root.Overlay.worldBound;
            Assert.LessOrEqual(menu.xMax, screen.xMax + 1f);
            Assert.LessOrEqual(menu.yMax, screen.yMax + 1f);
        }

        // O menu fecha no aperto: o mundo pode ler o mesmo aperto no mesmo frame, já sem o fundo na tela. Em batch mode o
        // botão do mouse simulado não chega à ação, então o andar ganha uma tecla nesta cópia das ações.
        [UnityTest]
        public IEnumerator ContextMenu_TheClickThatClosesIt_IsNotReadByTheWorldInTheSameFrame()
        {
            yield return InGameWithChat();
            var walk = _input.Actions.FindAction("World/Walk");
            walk.actionMap.Disable();
            walk.AddBinding("<Keyboard>/p");
            walk.actionMap.Enable();
            var mouse = InputSystem.AddDevice<Mouse>();
            var camera = Track(new GameObject("Camera")).AddComponent<Camera>();
            camera.tag = "MainCamera";
            // Olha de cima uma célula vizinha do personagem, no meio da tela.
            Assert.IsTrue(_rig.World.Session.Own.TryGet(out var model, out int slot));
            camera.transform.SetPositionAndRotation(new Vector3(model[slot].CellX + 3.5f, 30f, model[slot].CellY + 0.5f),
                Quaternion.Euler(90f, 0f, 0f));
            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Set(mouse.position, centre);
            yield return Frames();

            ShowMenu(new Vector2(100f, 100f), NewItem("um", () => { }));
            yield return Frames(5);
            var backdrop = Backdrop;
            Press(_keyboard.pKey);
            yield return null;
            Assert.IsTrue(walk.WasPressedThisFrame(), "o aperto é deste frame");
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = backdrop.worldBound.center }))
            {
                down.target = backdrop;
                backdrop.SendEvent(down);
            }
            Assert.IsNull(Menu, "fecha no aperto");
            _input.SendMessage("Update"); // o OwnInput lê o aperto depois de o menu fechar, no mesmo frame
            Release(_keyboard.pKey);
            yield return Frames();
            Assert.AreEqual(0, Sent(PacketIds.REQUEST_MOVE), "o personagem não anda");

            // O mesmo aperto, sem o menu, anda: o de cima não passou por falta de câmera, de célula ou de aperto.
            Assert.IsFalse(_input.Blocked(centre), "o bloqueio vale só no frame em que fechou");
            Press(_keyboard.pKey);
            yield return null;
            Release(_keyboard.pKey);
            Assert.AreEqual(1, Sent(PacketIds.REQUEST_MOVE));
        }

        // ---- sem X e abas (T4.6) ----

        [UnityTest]
        public IEnumerator Window_HasNoCloseButton_AndEscKeepsIt()
        {
            yield return InGameWithChat();
            Assert.IsNull(Window.Q("window-close"), "FR-1: sem X");
            Assert.IsFalse(Window.Query<Button>().ToList().Any(b => b.text == "X"), "FR-1: sem X");
            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(DisplayStyle.Flex, Window.resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator Tabs_ShowOnlyWhatTheirFilterAccepts()
        {
            yield return InGameWithChat();
            AddLine("fala", ChatCategory.Talk, ChatKind.Talk);
            AddLine("ganhou exp", ChatCategory.Exp, ChatKind.Gain);
            yield return Frames();
            CollectionAssert.Contains(Lines, "fala");
            CollectionAssert.DoesNotContain(Lines, "ganhou exp", "FR-6: a aba Público não mostra EXP");

            yield return Click(TabButton("Batalha"));
            CollectionAssert.Contains(Lines, "ganhou exp");
            CollectionAssert.DoesNotContain(Lines, "fala");
            AddLine("mais exp", ChatCategory.Exp, ChatKind.Gain);
            yield return Frames();
            CollectionAssert.Contains(Lines, "mais exp", "linha nova entra na aba ativa");

            yield return Click(TabButton("Público"));
            CollectionAssert.Contains(Lines, "fala");
            CollectionAssert.DoesNotContain(Lines, "mais exp");
        }

        IEnumerator TabMenu(string tab, string option)
        {
            yield return Click(TabButton(tab), button: 1);
            yield return Choose(option);
        }

        // Criar e renomear podem pedir o nome na caixa de texto.
        IEnumerator AnswerNamePrompt(string name)
        {
            if (!_root.Dialogs.IsOpen) yield break;
            _root.ModalLayer.Q<TextField>().value = name;
            _root.Keyboard.Submit.Dispatch();
            yield return Frames(5);
        }

        [UnityTest]
        public IEnumerator Tabs_TheContextMenuCreatesRenamesDeletesAndSetsTheFilters_UpToSix()
        {
            yield return InGameWithChat();
            yield return TabMenu("Público", "Nova aba");
            yield return AnswerNamePrompt("Extra");
            Assert.AreEqual(3, Log.Tabs.Count);
            string created = Log.Tabs[2].Name;

            yield return TabMenu(created, "Renomear");
            Assert.IsTrue(_root.Dialogs.IsOpen, "renomear pede o nome");
            yield return AnswerNamePrompt("Loot");
            Assert.AreEqual("Loot", Log.Tabs[2].Name);
            TabButton("Loot");

            yield return Click(TabButton("Público"), button: 1);
            foreach (string filter in new[] { "Falas", "Sussurros", "Avisos", "Itens e zeny", "EXP", "Falhas de skill" }) Item(filter);
            Assert.IsTrue(Item("Falas").ClassListContains(CheckedItemClass), "marcado");
            Assert.IsFalse(Item("EXP").ClassListContains(CheckedItemClass), "desmarcado");
            yield return Choose("EXP");
            Assert.AreNotEqual(ChatCategory.None, Log.Tabs[0].Filter & ChatCategory.Exp);
            yield return Click(TabButton("Público"));
            AddLine("ganhou exp", ChatCategory.Exp, ChatKind.Gain);
            yield return Frames();
            CollectionAssert.Contains(Lines, "ganhou exp");

            yield return TabMenu("Loot", "Apagar");
            Assert.AreEqual(2, Log.Tabs.Count);
            Assert.IsFalse(Window.Query<Button>(className: "chat-tab").ToList().Any(b => b.text == "Loot"));

            for (int i = Log.Tabs.Count; i < ChatLog.MaxTabs; i++)
            {
                yield return TabMenu("Público", "Nova aba");
                yield return AnswerNamePrompt("t" + i);
            }
            Assert.AreEqual(ChatLog.MaxTabs, Log.Tabs.Count);
            yield return Click(TabButton("Público"), button: 1);
            Assert.IsFalse(Item("Nova aba").enabledSelf, "até 6");
        }

        [UnityTest]
        public IEnumerator Tabs_AndTheirFilters_AreRemembered()
        {
            yield return InGameWithChat();
            yield return TabMenu("Público", "Nova aba");
            yield return AnswerNamePrompt("Extra");
            yield return TabMenu(Log.Tabs[2].Name, "Renomear");
            yield return AnswerNamePrompt("Loot");
            yield return TabMenu("Público", "EXP");
            ChatCategory filter = Log.Tabs[0].Filter;

            yield return RemoveChat();
            // A sessão ainda tem as abas: voltam ao padrão para o que aparecer vir do computador.
            Log.RemoveTab(2);
            Log.Tabs[0].Filter = filter & ~ChatCategory.Exp;
            yield return AddChat();

            Assert.AreEqual(3, Log.Tabs.Count);
            Assert.AreEqual("Loot", Log.Tabs[2].Name);
            Assert.AreEqual(filter, Log.Tabs[0].Filter);
            TabButton("Loot");
        }

        // ---- rolagem (T4.7) ----

        IEnumerator FillHistory(int count)
        {
            for (int i = 0; i < count; i++) AddLine("linha " + i);
            yield return Frames(8);
        }

        float Offset => History.scrollOffset.y;
        float Bottom => History.verticalScroller.highValue;

        [UnityTest]
        public IEnumerator Scroll_AtTheBottomItFollows_AndReadingOldLinesANewOneDoesNotMoveTheList()
        {
            yield return InGameWithChat();
            yield return FillHistory(60);
            Assert.Greater(Bottom, 0f, "há o que rolar");
            Assert.AreEqual(Bottom, Offset, 1f, "FR-4: no fim, acompanha");

            History.scrollOffset = Vector2.zero;
            yield return Frames(5);
            float y = LineWith("linha 0").worldBound.y;
            AddLine("fala nova");
            yield return Frames(8);
            Assert.AreEqual(0f, Offset, 1f, "FR-4: a lista não se move");
            Assert.AreEqual(y, LineWith("linha 0").worldBound.y, 1f);

            History.scrollOffset = new Vector2(0f, Bottom);
            yield return Frames(5);
            AddLine("outra");
            yield return Frames(8);
            Assert.AreEqual(Bottom, Offset, 1f, "de volta ao fim, acompanha");
        }

        [UnityTest]
        public IEnumerator Scroll_WithTheTabFull_TheTextBeingReadStaysStill()
        {
            yield return InGameWithChat();
            yield return FillHistory(ChatLog.MaxLines);
            History.scrollOffset = new Vector2(0f, Bottom * 0.5f);
            yield return Frames(5);
            float top = History.contentViewport.worldBound.y;
            var read = LineLabels.First(l => l.worldBound.y >= top);
            string text = read.text;
            float y = read.worldBound.y;

            for (int i = 0; i < 5; i++) AddLine("nova " + i);
            yield return Frames(8);

            Assert.AreEqual(ChatLog.MaxLines, LineLabels.Count, "rótulos reusados em anel");
            Assert.AreEqual(y, LineLabels.First(l => l.text == text).worldBound.y, 1.5f, "D2: o texto lido não se move");
            Assert.AreEqual("nova 4", Lines[Lines.Count - 1]);
        }

        [UnityTest]
        public IEnumerator Scroll_PageUpAndPageDown()
        {
            yield return InGameWithChat();
            yield return FillHistory(60);
            float bottom = Offset;
            yield return Tap(_keyboard.pageUpKey);
            float up = Offset;
            Assert.Less(up, bottom, "FR-4: Page Up");
            yield return Tap(_keyboard.pageDownKey);
            Assert.Greater(Offset, up, "Page Down");
        }

        [UnityTest]
        public IEnumerator History_SurvivesAMapChange()
        {
            yield return InGameWithChat();
            AddLine("antes do warp");
            yield return Frames();

            LogAssert.Expect(LogType.Warning, new Regex("elsewhere.*no converted scene"));
            _rig.ChangeMap("elsewhere.gat", 10, 10);
            yield return _rig.WaitInGame();
            yield return Frames(8);

            CollectionAssert.Contains(Lines, "antes do warp", "FR-1");
        }

        // ---- sussurro e 1:1 (T4.8) ----

        [UnityTest]
        public IEnumerator Whisper11_TheReplyShowsInTheSameWindow_AndOpeningAgainBringsItToTheFront()
        {
            yield return InGameWithChat();
            yield return OpenWhisper("Bob");
            var window = Conversation();
            Assert.IsNotNull(window, "janela chat.whisper.1");
            Assert.IsTrue(window.IsOpen);
            StringAssert.Contains("Bob", window.Q<Label>("window-title").text);

            var field = window.Q<TextField>(className: AuxFieldClass);
            Assert.IsNotNull(field, "campo da 1:1 com " + AuxFieldClass);
            Assert.IsTrue(field.ClassListContains(ChatFieldClass));
            yield return Enter(field, "oi");
            Assert.AreEqual(1, Sent(PacketIds.WHISPER_SEND));
            Assert.AreEqual(0, Sent(PacketIds.GLOBAL_CHAT));
            Assert.AreEqual(string.Empty, field.value);
            ReceiveWhisperAck(0);
            ReceiveWhisper("Bob", "resposta");
            yield return Frames(5);
            var lines = LinesOf(window);
            CollectionAssert.Contains(lines, "( Para Bob ) : oi");
            CollectionAssert.Contains(lines, "( De Bob ) : resposta", "FR-11: na mesma janela");
            Assert.IsNull(Conversation(2));

            yield return OpenWhisper("Alice");
            Assert.AreEqual(window.parent.childCount - 1, window.parent.IndexOf(Conversation(2)), "a nova na frente");
            yield return OpenWhisper("Bob");
            Assert.AreEqual(window.parent.childCount - 1, window.parent.IndexOf(window), "já aberta, vem à frente");
            Assert.IsNull(Conversation(3));
            CollectionAssert.DoesNotContain(LinesOf(Conversation(2)), "( De Bob ) : resposta", "histórico próprio");

            // A vaga fechada é reaproveitada, com o histórico do novo nome.
            _root.Windows.Close(window);
            yield return OpenWhisper("Carol");
            Assert.IsNull(Conversation(3));
            Assert.IsTrue(Conversation().IsOpen);
            StringAssert.Contains("Carol", Conversation().Q<Label>("window-title").text);
            CollectionAssert.DoesNotContain(LinesOf(Conversation()), "( De Bob ) : resposta");
        }

        [UnityTest]
        public IEnumerator Whisper_ToAnOfflineName_ShowsTheWarning_InTheMainWindowAndInThe11()
        {
            yield return InGameWithChat();
            RecipientField.value = "Ninguem";
            yield return Enter(MessageField, "oi");
            Assert.AreEqual(1, Sent(PacketIds.WHISPER_SEND), "FR-10: só para o destinatário");
            Assert.AreEqual(0, Sent(PacketIds.GLOBAL_CHAT));
            int before = Lines.Count;
            ReceiveWhisperAck(1);
            yield return Frames(5);
            Assert.AreEqual(before + 1, Lines.Count, "o aviso de desconectado");
            Assert.IsFalse(Lines[Lines.Count - 1].Contains("( Para"));

            yield return OpenWhisper("Ninguem");
            yield return Enter(Conversation().Q<TextField>(className: AuxFieldClass), "oi de novo");
            before = LinesOf(Conversation()).Count;
            ReceiveWhisperAck(1);
            yield return Frames(5);
            Assert.AreEqual(before + 1, LinesOf(Conversation()).Count, "o aviso também na 1:1");
        }

        static void AssertAllSelected(TextField field)
        {
            var selection = field.textSelection;
            Assert.AreEqual(0, Mathf.Min(selection.cursorIndex, selection.selectIndex), "FR-10: tudo selecionado");
            Assert.AreEqual(field.value.Length, Mathf.Max(selection.cursorIndex, selection.selectIndex), "FR-10: tudo selecionado");
        }

        [UnityTest]
        public IEnumerator Tab_AlternatesBetweenRecipientAndMessage()
        {
            yield return InGameWithChat();
            var message = MessageField;
            var recipient = RecipientField;
            message.Focus();
            yield return Frames();

            message.value = "uma frase";
            recipient.value = "Alice";
            yield return Key(message, '\0', KeyCode.Tab);
            Assert.IsTrue(HasFocus(recipient), "FR-10");
            yield return Frames(3);
            AssertAllSelected(recipient);
            yield return Key(recipient, '\0', KeyCode.Tab);
            Assert.IsTrue(HasFocus(message));
            yield return Frames(3);
            AssertAllSelected(message);
        }

        [UnityTest]
        public IEnumerator RecipientsButton_ListsTheLastTargets_AndChoosingOneDoesNotOpenThe11()
        {
            yield return InGameWithChat();
            foreach (string name in new[] { "Alice", "Bob" })
            {
                RecipientField.value = name;
                yield return Enter(MessageField, "oi");
            }
            RecipientField.value = string.Empty;

            yield return Click(Window.Q<Button>("chat-recipients"));
            var texts = MenuTexts.ToList();
            Assert.Less(texts.IndexOf("Bob"), texts.IndexOf("Alice"), "o mais novo primeiro");
            Assert.GreaterOrEqual(texts.IndexOf("Bob"), 0);
            const string clear = "\u00a0";
            Assert.AreEqual(texts.Count - 1, texts.IndexOf(clear), "a opção vazia é a última");
            yield return Frames();
            var menu = _root.Overlay.Q("context-menu").worldBound;
            Assert.LessOrEqual(menu.yMax, RecipientField.worldBound.yMin + 1f, "FR-10: acima do campo");
            Assert.AreEqual(RecipientField.worldBound.xMin, menu.xMin, 1f, "alinhada ao campo");
            Assert.IsFalse(texts.Contains("Abrir janela ao receber sussurro"), "FR-11: a marca não fica no chat");
            Assert.IsTrue(Item(clear).ClassListContains("ui-context-menu__item--selected"), "sem destinatário, a vazia");
            yield return Choose("Alice");

            Assert.AreEqual("Alice", RecipientField.value);
            yield return Click(Window.Q<Button>("chat-recipients"));
            Assert.IsTrue(Item("Alice").ClassListContains("ui-context-menu__item--selected"), "o atual");
            yield return Choose(clear);
            Assert.AreEqual(string.Empty, RecipientField.value, "a vazia tira o destinatário");
            yield return Click(Window.Q<Button>("chat-recipients"));
            yield return Choose("Alice");
            Assert.IsTrue(Conversation() == null || !Conversation().IsOpen, "D12: não abre a 1:1");
        }

        // FR-33: a conversa de NPC fica com Enter, Espaço e setas, salvo com o campo de 1:1 focado.
        [UnityTest]
        public IEnumerator Whisper11_WithAnNpcDialogOpen_EnterGoesToTheFocusedField()
        {
            yield return InGameWithChat();
            var go = Track(new GameObject("Npc Dialog Binder"));
            go.SetActive(false);
            var npc = go.AddComponent<NpcDialogBinder>();
            npc.World = _rig.World;
            npc.Input = _input;
            npc.Root = _root;
            npc.Ui = _ui;
            NpcDialogViewTests.WireAssets(npc);
            go.SetActive(true);
            yield return Frames(5);
            yield return OpenWhisper("Bob");
            const uint npcId = 110000001;
            _rig.Client.Deliver(new NPC_DIALOG_TEXT(Hex(Le(npcId) + Chars("oi") + "00")));
            _rig.Client.Deliver(new NPC_DIALOG_NEXT(Hex(Le(npcId))));
            yield return Frames(5);
            var field = Conversation().Q<TextField>(className: AuxFieldClass);

            yield return Enter(field, "daqui");

            Assert.AreEqual(1, Sent(PacketIds.WHISPER_SEND));
            Assert.AreEqual(0, Sent(PacketIds.NPC_NEXT_REQUEST), "a conversa não avança");
        }

        // ---- janela da sala (T6.5) ----

        const uint RoomId = 501;

        UiWindow RoomWindow => UiTop.Q<UiWindow>("chat.room");

        // Só as mensagens: a janela também tem rótulos de ocupação e de membros.
        static System.Collections.Generic.List<string> RoomLines(UiWindow window) =>
            window.Q("chat-lines").Query<Label>().ToList().Select(l => l.text).ToList();

        static string Name24(string name) => Chars(name).PadRight(48, '0');

        // Sala "Sala" do Bob; o personagem do rig não tem nome.
        IEnumerator JoinBobsRoom()
        {
            _rig.Client.Deliver(new ROOM_ENTRY(Hex(Le(PlayerId) + Le(RoomId) + "1400" + "0100" + "01" + Chars("Sala"))));
            Assert.IsTrue(_rig.World.Session.Rooms.Join(RoomId, ""));
            _rig.Client.Deliver(new ROOM_JOINED(Hex(Le(RoomId) + Le(0) + Name24("Bob") + Le(1) + Name24(""))));
            yield return Frames(5);
        }

        void Hear(string text) => _rig.Client.Deliver(new UNIT_MESSAGE(Hex(Le(PlayerId) + Chars(text) + "00")));

        void HearOwn(string text) => _rig.Client.Deliver(new OWN_MESSAGE(Hex(Chars(text) + "00")));

        [UnityTest]
        public IEnumerator Room_SpeechStaysInsideTheRoomWindow_AndWhoIsOutsideDoesNotSeeIt()
        {
            yield return InGameWithChat();
            Hear("Bob : antes");
            yield return Frames(5);
            LineWith("Bob : antes");
            Assert.IsFalse(RoomWindow?.IsOpen ?? false, "fora da sala não há janela");

            yield return JoinBobsRoom();
            Assert.IsTrue(RoomWindow.IsOpen, "FR-26");
            Assert.AreEqual("Sala", RoomWindow.Q<Label>("window-title").text);
            Assert.AreEqual("2/20", RoomWindow.Q<Label>("room-occupancy").text);
            var members = RoomWindow.Query<Label>(className: "chat-room__member").ToList();
            CollectionAssert.AreEqual(new[] { "Bob", "" }, members.Select(m => m.text).ToArray());
            Assert.IsTrue(members[0].ClassListContains("chat-room__member--owner"), "o dono em destaque");
            Assert.IsFalse(members[1].ClassListContains("chat-room__member--owner"));

            Hear("Bob : <b>dentro");
            HearOwn(" : minha");
            Hear("Poring : grr");
            HearOwn("aviso do servidor");
            yield return Frames(5);
            int spoken = RoomLines(RoomWindow).Count;
            _rig.Client.Deliver(new ROOM_MEMBER_ENTRY(Hex("0300" + Name24("Carol"))));
            yield return Frames(5);

            var room = RoomLines(RoomWindow);
            CollectionAssert.Contains(room, "Bob : <b>dentro", "sem marcação");
            CollectionAssert.Contains(room, " : minha");
            Assert.AreEqual(spoken + 1, room.Count, "entrada avisada");
            CollectionAssert.DoesNotContain(room, "Poring : grr");
            CollectionAssert.DoesNotContain(room, "aviso do servidor");
            Assert.IsFalse(Lines.Any(l => l.Contains("dentro") || l.Contains("minha")), "as falas da sala não vão ao chat");
            LineWith("Poring : grr");
            LineWith("aviso do servidor");
            Assert.AreEqual("3/20", RoomWindow.Q<Label>("room-occupancy").text);

            var field = RoomWindow.Q<TextField>(className: AuxFieldClass);
            Assert.IsTrue(field.ClassListContains(ChatFieldClass));
            _rig.Client.ClearRecords();
            yield return Enter(field, "oi sala");
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT));
            Assert.AreEqual(string.Empty, field.value);

            int before = RoomLines(RoomWindow).Count;
            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex("0200" + Name24("Carol") + "00")));
            yield return Frames(5);
            Assert.AreEqual(before + 1, RoomLines(RoomWindow).Count, "saída avisada");

            // Expulso ou saído: a janela fecha sozinha.
            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex("0100" + Name24("") + "01")));
            yield return Frames(5);
            Assert.IsFalse(RoomWindow.IsOpen);
            Hear("Bob : depois");
            yield return Frames(5);
            LineWith("Bob : depois");
        }

        [UnityTest]
        public IEnumerator Room_WindowSurvivesANewBinder_AndANewRoomStartsEmpty()
        {
            yield return InGameWithChat();
            yield return JoinBobsRoom();
            var window = RoomWindow;

            yield return RemoveChat();
            Assert.IsFalse(window.IsOpen);
            yield return AddChat();
            Assert.AreSame(window, RoomWindow);
            Assert.IsTrue(window.IsOpen);
            Assert.AreEqual(2, window.Query<Label>(className: "chat-room__member").ToList().Count);
            Assert.AreEqual(1, window.Query<TextField>().ToList().Count, "o campo do binder anterior saiu");

            Hear("Bob : velha");
            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex("0100" + Name24("") + "00")));
            yield return Frames(5);
            yield return JoinBobsRoom();
            CollectionAssert.DoesNotContain(RoomLines(window), "Bob : velha");
        }

        // ---- dono da sala (T6.6) ----

        // Sala "Sala" do próprio (sem nome no rig), com o Bob.
        IEnumerator OwnRoomWithBob()
        {
            _rig.Client.Deliver(new ROOM_ENTRY(Hex(Le(PlayerId) + Le(RoomId) + "1400" + "0100" + "00" + Chars("Sala"))));
            Assert.IsTrue(_rig.World.Session.Rooms.Join(RoomId, ""));
            _rig.Client.Deliver(new ROOM_JOINED(Hex(Le(RoomId) + Le(0) + Name24("") + Le(1) + Name24("Bob"))));
            yield return Frames(5);
            _rig.Client.ClearRecords();
        }

        Label Member(string name) => RoomWindow.Query<Label>(className: "chat-room__member").ToList().First(m => m.text == name);

        Button EditRoom => RoomWindow.Q<Button>("room-edit");

        UiWindow RoomForm => UiTop.Q<UiWindow>("chat.room.create");

        [UnityTest]
        public IEnumerator Room_OwnerRightClicksAMember_PassesTheRoomOrKicks()
        {
            yield return InGameWithChat();
            yield return OwnRoomWithBob();

            yield return Click(Member(""), 1);
            Assert.IsNull(Menu, "sobre si mesmo não há ações");

            yield return Click(Member("Bob"), 1);
            CollectionAssert.AreEqual(new[] { "Passar liderança", "Expulsar" }, MenuTexts, "FR-27");
            yield return Choose("Expulsar");
            Assert.AreEqual(1, Sent(PacketIds.ROOM_KICK));

            yield return Click(Member("Bob"), 1);
            yield return Choose("Passar liderança");
            Assert.AreEqual(1, Sent(PacketIds.ROOM_OWNER_REQUEST));

            // Deixou de ser o dono: sem ações e sem o botão de editar.
            _rig.Client.Deliver(new ROOM_ROLE_CHANGE(Hex(Le(1) + Name24(""))));
            _rig.Client.Deliver(new ROOM_ROLE_CHANGE(Hex(Le(0) + Name24("Bob"))));
            yield return Frames(5);
            yield return Click(Member(""), 1);
            Assert.IsNull(Menu);
            Assert.AreEqual(DisplayStyle.None, EditRoom.resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator Room_OwnerEdits_TheFormReopensWithTheRoomData()
        {
            yield return InGameWithChat();
            yield return OwnRoomWithBob();

            yield return Click(EditRoom);
            Assert.IsTrue(RoomForm.IsOpen);
            Assert.AreEqual("Alterar sala de chat", RoomForm.Q<Label>("window-title").text);
            var title = RoomForm.Q<TextField>("room-title");
            Assert.AreEqual("Sala", title.value);
            Assert.AreEqual("20", RoomForm.Q<TextField>("room-limit").value);
            Assert.AreEqual("Privada", RoomForm.Q<Button>("room-type").text);

            title.value = "Outra";
            yield return Click(RoomForm.Q<Button>("room-create"));
            Assert.AreEqual(1, Sent(PacketIds.ROOM_CHANGE_REQUEST), "FR-27");
            Assert.AreEqual(0, Sent(PacketIds.ROOM_CREATE));
            Assert.IsFalse(RoomForm.IsOpen);

            // Fora da sala o formulário de alteração fecha, e o de criação volta em branco.
            yield return Click(EditRoom);
            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex("0100" + Name24("") + "00")));
            yield return Frames(5);
            Assert.IsFalse(RoomForm.IsOpen);
            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            Assert.IsTrue(RoomForm.IsOpen);
            Assert.AreEqual("Criar sala de chat", RoomForm.Q<Label>("window-title").text);
            Assert.AreEqual(string.Empty, RoomForm.Q<TextField>("room-title").value);
        }

        [UnityTest]
        public IEnumerator Room_KickedOut_ComingBackIsRefused()
        {
            yield return InGameWithChat();
            yield return JoinBobsRoom();

            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex("0100" + Name24("") + "01")));
            yield return Frames(5);
            Assert.IsFalse(RoomWindow.IsOpen);
            int lines = Lines.Count;

            _rig.Client.ClearRecords();
            Assert.IsTrue(_rig.World.Session.Rooms.Join(RoomId, ""));
            Assert.AreEqual(1, Sent(PacketIds.ROOM_JOIN));
            _rig.Client.Deliver(new ROOM_JOIN_REFUSED(Hex("02")));
            yield return Frames(5);

            Assert.IsFalse(RoomWindow.IsOpen, "FR-27: o expulso não volta");
            Assert.IsNull(_rig.World.Session.Rooms.Current);
            Assert.AreEqual(lines + 1, Lines.Count, "a recusa aparece no chat");
        }

        // ---- saída e trava (T6.7) ----

        [UnityTest]
        public IEnumerator Room_Inside_AGroundClickDoesNotWalk_AndSlashQLeaves()
        {
            yield return InGameWithChat();
            // Em batch mode o botão do mouse simulado não chega à ação: o andar ganha uma tecla nesta cópia das ações.
            var walk = _input.Actions.FindAction("World/Walk");
            walk.actionMap.Disable();
            walk.AddBinding("<Keyboard>/p");
            walk.actionMap.Enable();
            var mouse = InputSystem.AddDevice<Mouse>();
            var camera = Track(new GameObject("Camera")).AddComponent<Camera>();
            camera.tag = "MainCamera";
            // Olha de cima uma célula vizinha do personagem, no meio da tela.
            Assert.IsTrue(_rig.World.Session.Own.TryGet(out var model, out int slot));
            camera.transform.SetPositionAndRotation(new Vector3(model[slot].CellX + 3.5f, 30f, model[slot].CellY + 0.5f),
                Quaternion.Euler(90f, 0f, 0f));
            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Set(mouse.position, centre);
            yield return JoinBobsRoom();
            // A janela não pode estar sobre o ponto: o clique não andaria por outro motivo.
            RoomWindow.style.left = 0f;
            RoomWindow.style.top = 0f;
            yield return Frames(5);
            Assert.IsFalse(_input.Blocked(centre), "o centro é o mundo");
            _rig.Client.ClearRecords();

            yield return Tap(_keyboard.pKey);
            Assert.AreEqual(0, Sent(PacketIds.REQUEST_MOVE), "FR-28: não anda");
            Assert.AreEqual(AttackResult.Locked, _rig.World.Session.Combat.Attack(PlayerId, false), "FR-28: não ataca");

            yield return Enter(RoomWindow.Q<TextField>(className: AuxFieldClass), "/q");
            Assert.AreEqual(1, Sent(PacketIds.ROOM_LEAVE));
            Assert.AreEqual(0, Sent(PacketIds.GLOBAL_CHAT), "o comando não vira fala");
            Assert.IsTrue(RoomWindow.IsOpen, "a sala só acaba com a resposta");

            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex("0100" + Name24("") + "00")));
            yield return Frames(5);
            Assert.IsFalse(RoomWindow.IsOpen);
            Assert.AreEqual(1, Sent(PacketIds.ROOM_LEAVE), "fechar pela resposta não pede a saída de novo");
            // O mesmo aperto, fora da sala, anda.
            yield return Tap(_keyboard.pKey);
            Assert.AreEqual(1, Sent(PacketIds.REQUEST_MOVE));
        }

        // O servidor ignora o pedido de quem está morto, em troca ou vendendo: a janela fica até a resposta.
        [UnityTest]
        public IEnumerator Room_XAndEsc_AskToLeave_AndTheWindowStaysUntilTheServerAnswers()
        {
            yield return InGameWithChat();
            yield return JoinBobsRoom();
            _rig.Client.ClearRecords();

            yield return Click(RoomWindow.Q<Button>("window-close"));
            Assert.AreEqual(1, Sent(PacketIds.ROOM_LEAVE), "FR-28: o X sai");
            Assert.IsTrue(RoomWindow.IsOpen, "sem resposta a janela fica");

            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(2, Sent(PacketIds.ROOM_LEAVE), "FR-28: o Esc sai");
            Assert.IsTrue(RoomWindow.IsOpen);

            yield return RemoveChat();
            Assert.AreEqual(2, Sent(PacketIds.ROOM_LEAVE), "o fim do binder não é uma saída");
            Assert.IsNotNull(_rig.World.Session.Rooms.Current);
        }

        // ---- anúncio (T4.11) ----

        Label Announcement
        {
            get
            {
                var label = _root.Overlay.Q<Label>("chat-announcement");
                return label != null && label.resolvedStyle.display != DisplayStyle.None && label.resolvedStyle.visibility == Visibility.Visible
                    ? label
                    : null;
            }
        }

        void Announce(string colorRgbLittleEndian, string text) =>
            _rig.Client.Deliver(new BROADCAST_COLOR(Hex(colorRgbLittleEndian + "9001" + "0C00" + "0000" + "0000" + Chars(text) + "00")));

        [UnityTest]
        public IEnumerator Announcement_ShowsInTheChatAndOnTheScreen_WithTheColor_AndGoesAway()
        {
            yield return InGameWithChat();
            SetSetting("AnnouncementSeconds", 1f);

            Announce("0080FF00", "primeiro");
            yield return Frames(5);
            Assert.IsNotNull(Announcement, "FR-14: letras grandes no topo");
            Announce("0080FF00", "teste");
            yield return Frames(5);

            Assert.AreEqual(1, _root.Overlay.Query<Label>("chat-announcement").ToList().Count, "o novo substitui o anterior");
            Assert.AreEqual("teste", Announcement.text);
            Assert.AreEqual(PickingMode.Ignore, Announcement.pickingMode);
            Color color = Announcement.resolvedStyle.color;
            Assert.AreEqual(1f, color.r, 0.02f);
            Assert.AreEqual(0.5f, color.g, 0.02f);
            Assert.AreEqual(0f, color.b, 0.02f);
            LineWith("teste");

            float until = Time.realtimeSinceStartup + 3f;
            while (Announcement != null && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsNull(Announcement, "some depois do tempo");
            LineWith("teste");
        }

        // ---- destino das falas (T4.12) ----

        [UnityTest]
        public IEnumerator DestinationMenu_HasThreeItems_GroupAndGuildDisabled_AndAllSpeaksInPublic()
        {
            yield return InGameWithChat();
            yield return Click(Window.Q<Button>("chat-destination"));
            CollectionAssert.AreEqual(new[] { "Enviar p/ todos", "Enviar p/ grupo", "Enviar p/ Clã" }, MenuTexts, "FR-35");
            Assert.IsTrue(Item("Enviar p/ todos").enabledSelf);
            Assert.IsTrue(Item("Enviar p/ todos").ClassListContains(CheckedItemClass));
            Assert.IsFalse(Item("Enviar p/ grupo").enabledSelf);
            Assert.IsFalse(Item("Enviar p/ Clã").enabledSelf);

            yield return Choose("Enviar p/ todos");
            yield return Enter(MessageField, "oi");
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT));
            Assert.AreEqual(0, Sent(PacketIds.WHISPER_SEND));
        }

        // ---- menu do jogador (T4.14) ----

        [UnityTest]
        public IEnumerator PlayerMenu_Conversation11_OpensTheWindowWithTheName()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            ReceivePlayerName("Bob");
            yield return RequestPlayerMenu(PlayerId);
            CollectionAssert.AreEqual(new[] { "Conversa 1:1", "Bloquear" }, MenuTexts, "FR-36");

            yield return Choose("Conversa 1:1");

            Assert.IsNull(Menu);
            Assert.IsNotNull(Conversation(), "a janela 1:1");
            Assert.IsTrue(Conversation().IsOpen);
            StringAssert.Contains("Bob", Conversation().Q<Label>("window-title").text);
        }

        [UnityTest]
        public IEnumerator PlayerMenu_AClickOutsideOnlyClosesIt()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            ReceivePlayerName("Bob");
            yield return RequestPlayerMenu(PlayerId);
            _rig.Client.ClearRecords();

            yield return Click(Backdrop);

            Assert.IsNull(Menu);
            Assert.IsTrue(Conversation() == null || !Conversation().IsOpen);
            Assert.AreEqual(0, _rig.Client.Sent.Count, "nada é enviado e o personagem não anda");
        }
    }
}
