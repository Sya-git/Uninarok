using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.Units;
using Uninarok.UI;
using Uninarok.World.Chat;
using Uninarok.World.UI;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022, fase 4 (plano §4.6, §4.11, §6; T4.1): o mundo, a interface e o ChatBinder de verdade, com a conexão simulada.
    // Os testes foram escritos antes do código: o que ainda não existe é achado por nome, por reflexão. As teclas de atalho vão
    // pelo Input System; cliques e o que o UI Toolkit lê no campo vão direto ao elemento (em batch mode o mouse simulado não
    // chega ao painel).
    public abstract class ChatPlayFixture : InputTestFixture
    {
        protected const string ChatFieldClass = "ui-chat-field";
        protected const string AuxFieldClass = "ui-chat-field--aux";
        protected const string MenuItemClass = "ui-context-menu__item";
        protected const string CheckedItemClass = "ui-context-menu__item--checked";

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        const BindingFlags Any =BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // O que o responsável tiver guardado volta no fim.
        static readonly string[] IntKeys = { "Uninarok.chat.alwaysFocus", "Uninarok.chat.hidden", "Uninarok.chat.openWhisperStranger", "Uninarok.chat.openWhisperContact", "Uninarok.chat.notifyWhisper", "Uninarok.chat.locked" };
        static readonly string[] FloatKeys = { "Uninarok.chat.height" };
        static readonly string[] TextKeys =
        {
            "Uninarok.chat.tabs", "Uninarok.UI.Window.chat", "Uninarok.UI.Window.chat.whisper.1", "Uninarok.UI.Window.chat.whisper.2",
            "Uninarok.UI.Window.chat.room",
        };

        readonly Dictionary<string, Action> _restore = new Dictionary<string, Action>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _binders = new List<GameObject>();

        internal WorldBootstrapPlayTests.Rig _rig;
        protected Keyboard _keyboard;
        protected UiRoot _root;
        protected OwnInput _input;
        protected UiWorldBinder _ui;
        protected MonoBehaviour _chat;
        protected FakeSoundCentre _sounds;
        protected SoundCue _click;
        /// <summary>O <c>ChatSettings</c> de teste; null enquanto o tipo não existe.</summary>
        protected ScriptableObject _settings;

        /// <summary>As três alturas do <c>ChatSettings</c> de teste.</summary>
        protected static readonly float[] Heights = { 100f, 180f, 260f };

        public override void Setup()
        {
            base.Setup();
            _restore.Clear();
            foreach (string key in IntKeys) Keep(key, k => { int v = PlayerPrefs.GetInt(k); return () => PlayerPrefs.SetInt(k, v); });
            foreach (string key in FloatKeys) Keep(key, k => { float v = PlayerPrefs.GetFloat(k); return () => PlayerPrefs.SetFloat(k, v); });
            foreach (string key in TextKeys) Keep(key, k => { string v = PlayerPrefs.GetString(k); return () => PlayerPrefs.SetString(k, v); });

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _rig = new WorldBootstrapPlayTests.Rig();
            // SPEC-0024 FR-16: as teclas do chat vêm do KeyBindings do mundo; sem o GameOptionsBinder o teste põe as dele.
            _rig.World.Keys = new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
            _chat = null;
            _sounds = new FakeSoundCentre();
            _click = Make<SoundCue>();
            _settings = BuildSettings();

            var go = Track(new GameObject("UI Root"));
            go.SetActive(false);
            go.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = go.AddComponent<UiRoot>();
            _root.settings = Make<UiSettings>();
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            go.SetActive(true);

            var input = Track(new GameObject("Input"));
            input.SetActive(false);
            _input = input.AddComponent<OwnInput>();
            _input.World = _rig.World;
            _input.Actions = Track(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions")));
            input.SetActive(true);
        }

        void Keep(string key, Func<string, Action> read)
        {
            if (PlayerPrefs.HasKey(key)) _restore[key] = read(key);
            PlayerPrefs.DeleteKey(key);
        }

        [UnityTearDown]
        public IEnumerator TearDownChat()
        {
            // Primeiro os binders, que leem a sessão e a interface a cada frame.
            foreach (var go in _binders) Object.Destroy(go);
            _binders.Clear();
            yield return null;
            for (int i = _created.Count - 1; i >= 0; i--)
                if (_created[i] is GameObject go && go != null) Object.Destroy(go);
            _rig.Dispose();
            yield return null;
            foreach (var asset in _created)
                if (asset != null) Object.Destroy(asset);
            _created.Clear();

            foreach (string key in IntKeys.Concat(FloatKeys).Concat(TextKeys))
            {
                PlayerPrefs.DeleteKey(key);
                if (_restore.TryGetValue(key, out Action restore)) restore();
            }
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        protected T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        protected T Make<T>() where T : ScriptableObject => Track(ScriptableObject.CreateInstance<T>());

        protected static Type WorldUiType(string name) => typeof(UiWorldBinder).Assembly.GetType("Uninarok.World.UI.Chat." + name);

        protected static Type UiType(string name)
        {
            var type = typeof(UiRoot).Assembly.GetType("Uninarok.UI." + name);
            Assert.IsNotNull(type, "sem o tipo Uninarok.UI." + name);
            return type;
        }

        ScriptableObject BuildSettings()
        {
            var type = WorldUiType("ChatSettings");
            if (type == null) return null;
            var settings = Track(ScriptableObject.CreateInstance(type));
            var heights = type.GetField("Heights", Any);
            if (heights != null)
            {
                var values = Array.CreateInstance(heights.FieldType.GetElementType(), Heights.Length);
                for (int i = 0; i < Heights.Length; i++) values.SetValue(Convert.ChangeType(Heights[i], heights.FieldType.GetElementType()), i);
                heights.SetValue(settings, values);
            }
            type.GetField("ButtonSound", Any)?.SetValue(settings, _click);
            return settings;
        }

        protected void SetSetting(string name, object value)
        {
            Assert.IsNotNull(_settings, "sem o tipo Uninarok.World.UI.Chat.ChatSettings");
            var field = _settings.GetType().GetField(name, Any);
            Assert.IsNotNull(field, "ChatSettings sem o campo " + name);
            field.SetValue(_settings, value == null ? null : field.FieldType.IsInstanceOfType(value) ? value : Convert.ChangeType(value, field.FieldType));
        }

        GameObject BinderObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _binders.Add(go);
            return go;
        }

        protected IEnumerator InGame()
        {
            var go = BinderObject("Ui Binder");
            _ui = go.AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.Input = _input;
            _ui.World = _rig.World;
            go.SetActive(true);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            _rig.World.Session.BeginMap(new OwnInputArmedPlayTests.OpenGrid());
            _input.OnMapChanged(FlatMap());
            yield return Frames(5);
            Assert.IsTrue(_ui.InGame);
        }

        MapData FlatMap()
        {
            const int n = 400;
            var map = Make<MapData>();
            var flags = new byte[n * n];
            for (int i = 0; i < flags.Length; i++) flags[i] = (byte)MapCellFlags.Walkable;
            map.Assign("flat", n, n, 1f, Vector2.zero, 1f, false, new float[n * n * 4], new byte[n * n], flags, new byte[n * n]);
            return map;
        }

        // O ChatBinder com os campos que a cena liga; Settings, Skin e o centro de som entram quando existirem.
        protected IEnumerator AddChat()
        {
            var type = WorldUiType("ChatBinder");
            var go = BinderObject("Chat Binder");
            _chat = (MonoBehaviour)go.AddComponent(type);
            SetMember(_chat, "World", _rig.World);
            SetMember(_chat, "Input", _input);
            SetMember(_chat, "Root", _root);
            SetMember(_chat, "Ui", _ui);
            SetMember(_chat, "Style", AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Chat/Chat.uss"));
            SetMember(_chat, "WindowTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/ChatWindow.uxml"));
            SetMember(_chat, "WhisperTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/WhisperWindow.uxml"));
            SetMember(_chat, "RoomTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/RoomWindow.uxml"));
            SetMember(_chat, "RoomCreateTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/RoomCreateWindow.uxml"));
            SetMember(_chat, "MacroTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/MacroWindow.uxml"));
            SetMember(_chat, "EmoteListTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/EmoteListWindow.uxml"));
            SetMember(_chat, "AnnouncementTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/Announcement.uxml"));
            SetMember(_chat, "BalloonTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/Balloon.uxml"));
            SetMember(_chat, "RoomPlateTree", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/RoomPlate.uxml"));
            var skin = type.GetField("Skin", Any);
            if (skin != null) skin.SetValue(_chat, AssetDatabase.LoadAssetAtPath("Assets/Data/UI/ChatSkin.asset", skin.FieldType));
            if (_settings != null) type.GetField("Settings", Any)?.SetValue(_chat, _settings);
            type.GetProperty("Sounds", Any)?.SetValue(_chat, _sounds);
            ConfigureChat();
            go.SetActive(true);
            yield return Frames(8);
            _rig.Client.ClearRecords();
        }

        /// <summary>O que um teste troca no <c>ChatBinder</c> antes do <c>Start</c> dele.</summary>
        protected virtual void ConfigureChat() { }

        protected IEnumerator InGameWithChat()
        {
            yield return InGame();
            yield return AddChat();
        }

        protected IEnumerator RemoveChat()
        {
            Object.Destroy(_chat.gameObject);
            _binders.Remove(_chat.gameObject);
            _chat = null;
            yield return Frames();
        }

        protected static void SetMember(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, Any);
            if (field != null) { field.SetValue(target, value); return; }
            var property = target.GetType().GetProperty(name, Any);
            Assert.IsNotNull(property, $"{target.GetType().Name} sem o membro {name}");
            property.SetValue(target, value);
        }

        /// <summary>Campo ou propriedade.</summary>
        protected static object GetMember(object target, string name)
        {
            var field = target.GetType().GetField(name, Any);
            if (field != null) return field.GetValue(target);
            var property = target.GetType().GetProperty(name, Any);
            Assert.IsNotNull(property, $"{target.GetType().Name} sem o membro {name}");
            return property.GetValue(target);
        }

        protected static object Call(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethods(Any).SingleOrDefault(m => m.Name == name && m.GetParameters().Length == args.Length);
            Assert.IsNotNull(method, $"{target.GetType().Name} sem o método {name} de {args.Length} parâmetro(s)");
            return method.Invoke(target, args);
        }

        // ---- teclado ----

        // No InputTestFixture só há um quadro de input quando o teste pede.
        protected static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++)
            {
                InputSystem.Update();
                yield return null;
            }
        }

        protected IEnumerator Tap(ButtonControl key, params ButtonControl[] modifiers)
        {
            foreach (var modifier in modifiers)
            {
                Press(modifier);
                yield return Frames(1);
            }
            Press(key);
            yield return null;
            yield return Frames(1);
            Release(key);
            yield return Frames(1);
            foreach (var modifier in modifiers)
            {
                Release(modifier);
                yield return Frames(1);
            }
            yield return Frames(2);
        }

        protected static bool HasFocus(VisualElement field)
        {
            var focused = field.panel?.focusController.focusedElement as VisualElement;
            return focused != null && (focused == field || field.Contains(focused));
        }

        // Uma tecla que o campo lê pelo UI Toolkit.
        protected static IEnumerator Key(VisualElement field, char character, KeyCode code)
        {
            Assert.IsTrue(HasFocus(field), "o campo tem o foco");
            var focused = (VisualElement)field.panel.focusController.focusedElement;
            using (KeyDownEvent down = KeyDownEvent.GetPooled(character, code, EventModifiers.None))
            {
                down.target = focused.Q<TextElement>() ?? focused;
                focused.SendEvent(down);
            }
            yield return Frames(2);
        }

        // Escreve no campo, foca e aperta Enter.
        protected IEnumerator Enter(TextField field, string text)
        {
            field.Focus();
            yield return Frames();
            field.value = text;
            yield return Tap(_keyboard.enterKey);
        }

        // ---- ponteiro, direto no elemento ----

        static void Pointer(VisualElement element, EventType type, Vector2 at, int button)
        {
            var mouse = new Event { type = type, button = button, clickCount = 1, mousePosition = at };
            if (type == EventType.MouseDown)
            {
                using var down = PointerDownEvent.GetPooled(mouse);
                down.target = element;
                element.SendEvent(down);
            }
            else if (type == EventType.MouseDrag)
            {
                using var move = PointerMoveEvent.GetPooled(mouse);
                move.target = element;
                element.SendEvent(move);
            }
            else
            {
                using var up = PointerUpEvent.GetPooled(mouse);
                up.target = element;
                element.SendEvent(up);
            }
        }

        protected static IEnumerator Click(VisualElement element, int button = 0)
        {
            Assert.IsNotNull(element, "sem o elemento para clicar");
            if (button == 0 && element is Button)
            {
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = element;
                element.SendEvent(submit);
            }
            else
            {
                Vector2 at = element.worldBound.center;
                Pointer(element, EventType.MouseDown, at, button);
                Pointer(element, EventType.MouseUp, at, button);
            }
            yield return Frames();
        }

        protected static IEnumerator Drag(VisualElement element, Vector2 delta)
        {
            Assert.IsNotNull(element, "sem o elemento para arrastar");
            Vector2 from = element.worldBound.center;
            Pointer(element, EventType.MouseDown, from, 0);
            Pointer(element, EventType.MouseDrag, from + delta, 0);
            Pointer(element, EventType.MouseUp, from + delta, 0);
            yield return Frames();
        }

        // ---- menu de contexto (UiContextMenu) ----

        protected VisualElement Menu
        {
            get
            {
                var menu = _root.Overlay.Q("context-menu");
                return menu != null && menu.resolvedStyle.display != DisplayStyle.None ? menu : null;
            }
        }

        protected VisualElement Backdrop => _root.Overlay.Q("context-menu-backdrop");

        protected List<VisualElement> MenuItems
        {
            get
            {
                Assert.IsNotNull(Menu, "menu de contexto aberto");
                return Menu.Query(className: MenuItemClass).ToList();
            }
        }

        protected static string TextOf(VisualElement item) => (item as TextElement ?? item.Q<TextElement>())?.text;

        protected string[] MenuTexts => MenuItems.Select(TextOf).ToArray();

        protected VisualElement Item(string text)
        {
            var item = MenuItems.FirstOrDefault(i => TextOf(i) == text);
            Assert.IsNotNull(item, $"sem a opção '{text}' em: {string.Join(" | ", MenuTexts)}");
            return item;
        }

        protected IEnumerator Choose(string text) => Click(Item(text));

        // ---- janela ----

        protected VisualElement Window => _root.HudLayer.Q("chat-window");

        protected ScrollView History
        {
            get
            {
                var scroll = Window.Q<ScrollView>();
                Assert.IsNotNull(scroll, "o histórico é um ScrollView");
                return scroll;
            }
        }

        protected List<Label> LineLabels => Window.Q("chat-lines").Query<Label>().ToList();

        protected List<string> Lines => LineLabels.Select(l => l.text).ToList();

        protected Label LineWith(string text)
        {
            var label = LineLabels.FirstOrDefault(l => l.text.Contains(text));
            Assert.IsNotNull(label, $"sem a linha '{text}' em: {string.Join(" | ", Lines)}");
            return label;
        }

        TextField MainField(int maxLength, string what)
        {
            var fields = _root.HudLayer.Query<TextField>(className: ChatFieldClass).ToList().Where(f => f.maxLength == maxLength).ToList();
            Assert.AreEqual(1, fields.Count, what);
            return fields[0];
        }

        protected TextField MessageField => MainField(100, "campo de mensagem");
        protected TextField RecipientField => MainField(23, "campo de destinatário");

        protected Button TabButton(string name)
        {
            var button = Window.Query<Button>(className: "chat-tab").ToList().FirstOrDefault(b => b.text == name);
            Assert.IsNotNull(button, "sem a aba " + name);
            return button;
        }

        // ---- 1:1 ----

        protected VisualElement UiTop => _root.HudLayer.parent;

        protected UiWindow Conversation(int slot = 1) => UiTop.Q<UiWindow>("chat.whisper." + slot);

        protected static List<string> LinesOf(UiWindow window) => window.Content.Query<Label>().ToList()
            .Where(l => l.GetFirstAncestorOfType<TextField>() == null).Select(l => l.text).ToList();

        protected IEnumerator OpenWhisper(string name)
        {
            Call(_chat, "OpenWhisper", name);
            yield return Frames(5);
        }

        // ---- servidor ----

        protected static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        protected static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";

        // Windows-1252: os caracteres usados nos testes têm o mesmo valor do code point.
        protected static string Chars(string s) => string.Concat(s.Select(c => ((int)c).ToString("X2")));

        protected void ReceiveWhisper(string name, string text) =>
            _rig.Client.Deliver(new WHISPER(Hex(Le(150001) + Chars(name).PadRight(48, '0') + "00" + Chars(text) + "00")));

        protected void ReceiveWhisperAck(byte result) =>
            _rig.Client.Deliver(new WHISPER_ACK(Hex($"{result:X2}" + Le(_rig.OwnId))));

        protected ChatLog Log => _rig.World.Session.Chat.Log;

        protected void AddLine(string text, ChatCategory category = ChatCategory.Notice, ChatKind kind = ChatKind.Notice) =>
            Log.Add(new ChatLine { Kind = kind, Category = category, Text = text });

        protected int Sent(ushort id) => _rig.Client.SentCount(id);

        // ---- jogador no mapa ----

        protected const uint PlayerId = 2000003;

        protected void SpawnPlayer() => _rig.World.Session.Model.Upsert(PlayerId, EntityKind.Player, new EntityLook(), 150, 151, 200,
            UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);

        protected void ReceivePlayerName(string name)
        {
            var payload = new byte[UNIT_NAME_ACK.Size - 2];
            BitConverter.GetBytes(PlayerId).CopyTo(payload, 0);
            TestPackets.Text(name, 24).CopyTo(payload, 4);
            _rig.Client.Deliver(new UNIT_NAME_ACK(payload));
        }

        // O evento do OwnInput (clique direito sem arrasto, plano §4.11): quem o detecta é provado no OwnInputTests.
        protected IEnumerator RequestPlayerMenu(uint unit)
        {
            var field = typeof(OwnInput).GetField("PlayerContextRequested", Any);
            Assert.IsNotNull(field, "OwnInput sem o evento PlayerContextRequested");
            var handler = (Action<uint, Vector2>)field.GetValue(_input);
            Assert.IsNotNull(handler, "o ChatBinder assina PlayerContextRequested");
            handler(unit, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return Frames(5);
        }
    }
}
