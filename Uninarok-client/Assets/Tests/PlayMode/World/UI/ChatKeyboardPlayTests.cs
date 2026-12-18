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
using Uninarok.Audio.Testing;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.World.UI;
using Uninarok.World.Dev;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-2, FR-3, FR-31 a FR-34 (plano §4.5, §6): o teclado nos dois modos do campo de mensagem, com o mundo, a
    // interface e os binders de verdade e a conexão simulada. Escritos antes do código (T3.1): o que ainda não existe é achado
    // por nome, por reflexão.
    // As teclas de atalho e o Enter vão pelo Input System; o que o UI Toolkit lê no campo (letras, setas) vai direto ao
    // elemento focado, porque em batch mode o dispositivo simulado não chega lá.
    public class ChatKeyboardPlayTests : InputTestFixture
    {
        sealed class MemoryPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = 1;
            public HotbarHidden Hidden { get; set; }
        }

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        const int Bash = 5, Heal = 28;
        const uint NpcId = 0x06000123;
        const string ChatFieldClass = "ui-chat-field";

        // O que o responsável tiver guardado volta no fim.
        static readonly string[] IntKeys = { "Uninarok.chat.alwaysFocus", "Uninarok.chat.hidden", "Uninarok.chat.locked" };
        static readonly string[] FloatKeys = { "Uninarok.chat.height" };
        static readonly string[] TextKeys = { "Uninarok.UI.Window.chat", "Uninarok.UI.Window.chat.emotes",
            "Uninarok.UI.Window.chat.macros", "Uninarok.UI.Window.chat.room.create", "Uninarok.chat.macros" };

        readonly Dictionary<string, Action> _restore = new Dictionary<string, Action>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _binders = new List<GameObject>();
        WorldBootstrapPlayTests.Rig _rig;
        Keyboard _keyboard;
        UiRoot _root;
        OwnInput _input;
        UiWorldBinder _ui;
        HotbarBinder _hotbar;
        SkillDatabase _db;
        MonoBehaviour _chat;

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
            _hotbar = null;

            var document = Document("UI Root");
            _root = document.gameObject.AddComponent<UiRoot>();
            _root.settings = Track(ScriptableObject.CreateInstance<UiSettings>());
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            document.gameObject.SetActive(true);

            var go = Track(new GameObject("Input"));
            go.SetActive(false);
            _input = go.AddComponent<OwnInput>();
            _input.World = _rig.World;
            _input.Actions = Track(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions")));
            go.SetActive(true);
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
                if (_created[i] is GameObject go) Object.Destroy(go);
            // O banco de teste não veio do Addressables: sai antes de o mundo o soltar.
            SetSkillDb(null);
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

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var asset = Track(ScriptableObject.CreateInstance<T>());
            fill?.Invoke(asset);
            return asset;
        }

        UIDocument Document(string name)
        {
            var go = Track(new GameObject(name));
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            return document;
        }

        GameObject BinderObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _binders.Add(go);
            return go;
        }

        SkillDatabase BuildDb()
        {
            var sp = new[] { 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 };
            SkillRecord Record(int id) => new SkillRecord
            {
                Id = id, IdName = "SK_" + id, Names = new[] { "n" + id, "n" + id, "n" + id, "n" + id }, MaxLevel = 10,
                FirstSp = 0, SpCount = sp.Length,
            };
            var records = new[] { Record(Bash), Record(Heal) };
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c => { c.Skills = records; c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; c.SpAmounts = sp; }),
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

        void SetSkillDb(SkillDatabase db)
        {
            var field = typeof(WorldBootstrap).GetField("_skillDb", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "WorldBootstrap sem o campo _skillDb");
            field.SetValue(_rig.World, db);
        }

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";
        static string Chars(string s) => string.Concat(s.Select(c => ((int)c).ToString("X2")));

        // Bash no slot 0 da barra 0 (tecla 1 e F1) e Heal no primeiro da barra 1 (tecla Q).
        void FillHotbar()
        {
            var skills = new StringBuilder();
            foreach (var (id, level) in new[] { (Bash, 10), (Heal, 7) })
                skills.Append(Le16(id)).Append(Le(1u)).Append(Le16(level)).Append(Le16(0)).Append(Le16(9)).Append('0', 48).Append("00");
            _rig.Client.Deliver(new SKILL_LIST(Hex(skills.ToString())));

            var entries = new HotkeyEntry[HOTKEY_LIST.Entries];
            entries[0] = new HotkeyEntry(HotkeyEntry.TypeSkill, Bash, 10);
            entries[OwnHotkeys.SlotsPerBar] = new HotkeyEntry(HotkeyEntry.TypeSkill, Heal, 7);
            var bar = new StringBuilder("00").Append(Le16(0));
            foreach (var e in entries) bar.Append($"{e.Type:X2}").Append(Le(e.Id)).Append(Le16(e.Count));
            _rig.Client.Deliver(new HOTKEY_LIST(Hex(bar.ToString())));
        }

        // Em jogo, com o UiWorldBinder e a barra de atalhos.
        IEnumerator InGame()
        {
            _ui = BinderObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.Input = _input;
            _ui.World = _rig.World;
            _ui.gameObject.SetActive(true);

            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            _rig.World.Session.BeginMap(new OwnInputArmedPlayTests.OpenGrid());
            _input.OnMapChanged(FlatMap());

            _db = BuildDb();
            _rig.World.Session.UseSkills(Make<SkillSettings>(), _db, new FakeSoundCentre());
            SetSkillDb(_db);
            FillHotbar();

            _hotbar = BinderObject("Hotbar Binder").AddComponent<HotbarBinder>();
            _hotbar.Ui = _ui;
            _hotbar.Root = _root;
            _hotbar.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            _hotbar.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml");
            _hotbar.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml");
            _hotbar.Skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
            _hotbar.UseSources(_rig.World.Session, _db, _rig.World.Clock, _input.Actions, new MemoryPrefs());
            _hotbar.gameObject.SetActive(true);

            yield return Frames(5);
            Assert.IsTrue(_ui.InGame);
            _rig.Client.ClearRecords();
        }

        MapData FlatMap()
        {
            const int n = 400;
            var map = Track(ScriptableObject.CreateInstance<MapData>());
            var flags = new byte[n * n];
            for (int i = 0; i < flags.Length; i++) flags[i] = (byte)MapCellFlags.Walkable;
            map.Assign("flat", n, n, 1f, Vector2.zero, 1f, false, new float[n * n * 4], new byte[n * n], flags, new byte[n * n]);
            return map;
        }

        // O ChatBinder, com os mesmos campos públicos dos outros binders da cena.
        IEnumerator AddChat()
        {
            var type = typeof(UiWorldBinder).Assembly.GetType("Uninarok.World.UI.Chat.ChatBinder");
            Assert.IsNotNull(type, "sem o tipo Uninarok.World.UI.Chat.ChatBinder");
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
            // A lista de emotes que a cena liga (T5.2); os macros iniciais são comandos dela.
            var emotes = type.GetField("Emotes");
            if (emotes != null) emotes.SetValue(_chat, AssetDatabase.LoadAssetAtPath("Assets/Data/UI/ChatEmotes.asset", emotes.FieldType));
            go.SetActive(true);
            yield return Frames(5);
        }

        IEnumerator InGameWithChat()
        {
            yield return InGame();
            yield return AddChat();
        }

        static void SetMember(object target, string name, object value)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = target.GetType().GetField(name, any);
            if (field != null) { field.SetValue(target, value); return; }
            var property = target.GetType().GetProperty(name, any);
            Assert.IsNotNull(property, $"{target.GetType().Name} sem o membro {name}");
            property.SetValue(target, value);
        }

        static object GetMember(object target, string name)
        {
            var property = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(property, $"{target.GetType().Name} sem a propriedade {name}");
            return property.GetValue(target);
        }

        // ---- teclado ----

        // No InputTestFixture só há um quadro de input quando o teste pede: sem isto a tecla seguiria "apertada neste quadro".
        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++)
            {
                InputSystem.Update();
                yield return null;
            }
        }

        // Aperta e solta a tecla com os modificadores pedidos; um quadro entre um evento e outro.
        IEnumerator Tap(ButtonControl key, params ButtonControl[] modifiers)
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

        // A skill armada pela tecla, ou 0; desarma antes, para a próxima tecla começar limpa.
        IEnumerator AssertTapArms(int skill, ButtonControl key, string why, params ButtonControl[] modifiers)
        {
            _rig.World.Session.SkillUse.Cancel();
            yield return Tap(key, modifiers);
            Assert.AreEqual(skill, _rig.World.Session.SkillUse.ArmedSkill, why);
            _rig.World.Session.SkillUse.Cancel();
        }

        static VisualElement Focused(VisualElement any) => any.panel.focusController.focusedElement as VisualElement;

        static bool HasFocus(VisualElement field)
        {
            var focused = Focused(field);
            return focused != null && (focused == field || field.Contains(focused));
        }

        // Os caracteres digitados, no elemento focado.
        static IEnumerator Type(VisualElement field, string text)
        {
            foreach (char c in text) yield return Key(field, c, KeyCode.None);
        }

        // Uma tecla que o campo lê pelo UI Toolkit.
        static IEnumerator Key(VisualElement field, char character, KeyCode code)
        {
            Assert.IsTrue(HasFocus(field), "o campo tem o foco");
            var focused = Focused(field);
            using (KeyDownEvent down = KeyDownEvent.GetPooled(character, code, EventModifiers.None))
            {
                down.target = focused.Q<TextElement>() ?? focused;
                focused.SendEvent(down);
            }
            yield return Frames(2);
        }

        // O campo de mensagem é o campo de chat de 100 caracteres (o de destinatário tem 23).
        TextField MessageField
        {
            get
            {
                var fields = _root.HudLayer.Query<TextField>(className: ChatFieldClass).ToList().Where(f => f.maxLength == 100).ToList();
                Assert.AreEqual(1, fields.Count, "campo de mensagem");
                return fields[0];
            }
        }

        // Do nada focado: Enter, escreve e Enter.
        IEnumerator Send(string line)
        {
            var field = MessageField;
            if (!HasFocus(field)) yield return Tap(_keyboard.enterKey);
            field.value = line;
            yield return Tap(_keyboard.enterKey);
        }

        // /bm pelo próprio campo; no fim o campo fica vazio e focado.
        IEnumerator AlwaysFocused()
        {
            yield return InGameWithChat();
            yield return Send("/bm");
            Assert.IsTrue(HasFocus(MessageField), "o campo fica focado");
            Assert.AreEqual(string.Empty, MessageField.value);
            _rig.Client.ClearRecords();
        }

        int Sent(ushort id) => _rig.Client.SentCount(id);

        TextField AddField(string extraClass = null)
        {
            var field = new TextField();
            if (extraClass != null) field.AddToClassList(extraClass);
            _root.HudLayer.Add(field);
            return field;
        }

        SkillWindowBinder AddSkillWindow()
        {
            var binder = BinderObject("Skill Window Binder").AddComponent<SkillWindowBinder>();
            binder.World = _rig.World;
            binder.Ui = _ui;
            binder.Root = _root;
            binder.Input = _input;
            binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml");
            binder.CellTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml");
            binder.RowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml");
            binder.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionWindow.uxml");
            binder.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionLine.uxml");
            binder.CastTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastWindow.uxml");
            binder.CastRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastRow.uxml");
            binder.SkillSkin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            binder.gameObject.SetActive(true);
            return binder;
        }

        // ---- atalhos (T3.2): sem o chat, com um campo que só tem a classe dele ----

        [UnityTest]
        public IEnumerator AltS_TogglesTheSkillWindow_WithAChatFieldFocused_ButNotWithAnotherField()
        {
            yield return InGame();
            var window = AddSkillWindow();
            yield return Frames();

            var other = AddField();
            other.Focus();
            yield return Frames();
            yield return Tap(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsFalse(window.IsOpen, "outro campo de texto fica com o teclado");
            other.RemoveFromHierarchy();

            var chat = AddField(ChatFieldClass);
            chat.Focus();
            yield return Frames();
            yield return Tap(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsTrue(window.IsOpen, "com o campo do chat o atalho vale");
            Assert.IsTrue(HasFocus(chat));
            yield return Tap(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsFalse(window.IsOpen);
        }

        [UnityTest]
        public IEnumerator AltGr_IsNotAnAltShortcut_NorACtrlOne()
        {
            yield return InGame();
            var window = AddSkillWindow();
            yield return Frames();

            // O AltGr do Windows chega como Ctrl esquerdo com Alt direito.
            yield return Tap(_keyboard.sKey, _keyboard.leftCtrlKey, _keyboard.rightAltKey);
            Assert.IsFalse(window.IsOpen, "AltGr");
            yield return Tap(_keyboard.sKey, _keyboard.leftCtrlKey, _keyboard.leftAltKey);
            Assert.IsFalse(window.IsOpen, "Ctrl+Alt");

            yield return Tap(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsTrue(window.IsOpen, "o Alt sozinho vale");
        }

        [UnityTest]
        public IEnumerator ShortcutsAndHotkeys_FollowTheFocusedFieldTheCaptureAndTheReservedLetters()
        {
            yield return InGame();
            bool Shortcuts() => (bool)GetMember(_ui, "ShortcutsAllowed");
            bool Held() => (bool)GetMember(_root.Keyboard, "Held");

            Assert.IsTrue(Shortcuts() && _ui.HotkeysAllowed, "sem nada focado");

            var chat = AddField(ChatFieldClass);
            chat.Focus();
            yield return Frames();
            Assert.IsTrue(Shortcuts(), "campo do chat");
            Assert.IsFalse(_ui.HotkeysAllowed, "letras são do campo");
            Assert.IsFalse(Held(), "campo focado não é captura");
            Assert.IsTrue(_root.Keyboard.Captured);
            yield return AssertTapArms(0, _keyboard.digit1Key, "1 é do campo");
            yield return Tap(_keyboard.f12Key);
            Assert.AreEqual(2, _hotbar.Model.Rows, "o F12 continua valendo");
            chat.RemoveFromHierarchy();
            yield return Frames();

            SetMember(_ui, "LettersReserved", (Func<bool>)(() => true));
            Assert.IsTrue(Shortcuts(), "letras reservadas não tiram os atalhos");
            Assert.IsFalse(_ui.HotkeysAllowed);
            SetMember(_ui, "LettersReserved", null);
            Assert.IsTrue(_ui.HotkeysAllowed);

            using (_root.Keyboard.Capture())
            {
                Assert.IsTrue(Held());
                Assert.IsFalse(Shortcuts(), "teclado capturado");
                Assert.IsFalse(_ui.HotkeysAllowed);
            }
        }

        // ---- modo do Enter (T3.3 e T3.4) ----

        [UnityTest]
        public IEnumerator EnterMode_Enter_FocusesSends_AndLeavesWithTheFieldEmpty()
        {
            yield return InGameWithChat();
            var field = MessageField;
            Assert.IsFalse(HasFocus(field), "o modo inicial não foca sozinho");

            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(HasFocus(field), "Enter leva o cursor ao campo");

            yield return Type(field, "oi");
            Assert.AreEqual("oi", field.value);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT), "Enter envia, uma vez");
            Assert.AreEqual(string.Empty, field.value);
            Assert.IsTrue(HasFocus(field), "e continua no campo");

            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(HasFocus(field), "Enter com o campo vazio sai");
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT));
        }

        // O KeyDownEvent vai direto ao campo: o teclado simulado não passa por ele em batch.
        [UnityTest]
        public IEnumerator FieldKeyDown_OnlyTabSwapsTheField_EnterAndEscDoNot()
        {
            yield return InGameWithChat();
            var message = MessageField;
            var recipient = _root.HudLayer.Query<TextField>(className: ChatFieldClass).ToList().Single(f => f.maxLength == 23);
            yield return Tap(_keyboard.enterKey);

            foreach (var (field, other) in new[] { (message, recipient), (recipient, message) })
            {
                Assert.IsTrue(HasFocus(field));
                foreach (var (character, code) in new[]
                    { ('\n', KeyCode.Return), ('\n', KeyCode.KeypadEnter), ('\0', KeyCode.Escape) })
                {
                    yield return Key(field, character, code);
                    Assert.IsTrue(HasFocus(field), $"FR-2: {code} não troca de campo");
                }
                yield return Key(field, '\0', KeyCode.Tab);
                Assert.IsTrue(HasFocus(other), "FR-10: Tab troca de campo");
            }
        }

        [UnityTest]
        public IEnumerator EnterMode_InTheFieldLettersAndDigitsUseNoSlot_OutOfItTheyDo()
        {
            yield return InGameWithChat();
            yield return AssertTapArms(Heal, _keyboard.qKey, "fora do campo, Q usa");

            yield return Tap(_keyboard.enterKey);
            yield return AssertTapArms(0, _keyboard.qKey, "Q no campo");
            yield return AssertTapArms(0, _keyboard.digit1Key, "1 no campo");
            Assert.IsTrue(HasFocus(MessageField));

            yield return Tap(_keyboard.enterKey);
            yield return AssertTapArms(Bash, _keyboard.digit1Key, "de volta fora do campo");
        }

        [UnityTest]
        public IEnumerator EnterMode_Esc_OnlyLeavesTheField_ThenActsAsUsual()
        {
            yield return InGameWithChat();
            var window = new UiWindow("test.chatkeyboard.window", "w", _root.Skin);
            _root.Windows.Add(window, new Vector2(10f, 10f));
            _root.Windows.Open(window);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(HasFocus(MessageField));

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(HasFocus(MessageField), "Esc sai do campo");
            Assert.IsTrue(window.IsOpen, "e só isso");

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(window.IsOpen);
        }

        [UnityTest]
        public IEnumerator MessageField_Takes100CharactersWithAccents_AndPastedLineBreaksBecomeSpaces()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.enterKey);
            var field = MessageField;
            Assert.IsFalse(field.multiline);

            field.value = "ação\r\nsegunda\nterceira";
            yield return Frames();
            Assert.AreEqual("ação segunda terceira", field.value, "FR-3");

            field.value = string.Empty;
            yield return Type(field, new string('é', 101));
            Assert.AreEqual(new string('é', 100), field.value);
        }

        // FR-31: o comando de dev é digitado no chat; a fonte é achada no objeto do mundo.
        [UnityTest]
        public IEnumerator DevCommand_TypedInTheChat_RunsFromTheWorldObject_AndSendsNothing()
        {
            yield return InGameWithChat();
            var line = _rig.World.gameObject.AddComponent<DevCommandLine>();
            var ran = new List<string>();
            line.AddWithArguments("/probe", arguments => { ran.Add(arguments); return null; });
            _rig.Client.ClearRecords();

            yield return Send("/probe um dois");

            CollectionAssert.AreEqual(new[] { "um dois" }, ran);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [UnityTest]
        public IEnumerator Arrows_BringBackTheSentMessages()
        {
            yield return InGameWithChat();
            yield return Send("primeira");
            yield return Send("segunda");
            var field = MessageField;
            Assert.IsTrue(HasFocus(field));

            yield return Key(field, '\0', KeyCode.UpArrow);
            Assert.AreEqual("segunda", field.value, "FR-3: a última enviada");
            yield return Key(field, '\0', KeyCode.UpArrow);
            Assert.AreEqual("primeira", field.value);
            yield return Key(field, '\0', KeyCode.DownArrow);
            Assert.AreEqual("segunda", field.value);
            Assert.AreEqual(2, Sent(PacketIds.GLOBAL_CHAT), "trazer não envia");

            yield return Key(field, '\0', KeyCode.DownArrow);
            Assert.AreEqual(string.Empty, field.value, "depois da mais nova, o que havia no campo");
            field.value = "rascunho";
            yield return Key(field, '\0', KeyCode.UpArrow);
            Assert.AreEqual("segunda", field.value);
            yield return Key(field, '\0', KeyCode.DownArrow);
            Assert.AreEqual("rascunho", field.value);
        }

        // O teclado simulado só gera a navegação do UI Toolkit, não o KeyDownEvent: a seta vai como no jogo, o KeyDownEvent
        // que o campo lê e depois a tecla do Input System.
        IEnumerator Arrow(TextField field, ButtonControl key, KeyCode code)
        {
            yield return Key(field, '\0', code);
            yield return Tap(key);
            Assert.IsTrue(HasFocus(field), $"{code} não tira o foco do campo");
        }

        // A navegação endereçada à raiz do painel: o UI Toolkit move o foco a partir do campo do mesmo jeito.
        static IEnumerator NavigateFromThePanel(TextField field, NavigationMoveEvent.Direction direction)
        {
            var tree = field.panel.visualTree;
            using (var move = NavigationMoveEvent.GetPooled(direction))
            {
                move.target = tree;
                tree.SendEvent(move);
            }
            yield return Frames();
            Assert.IsTrue(HasFocus(field), $"a navegação {direction} não tira o foco do campo");
        }

        [UnityTest]
        public IEnumerator Arrows_StayInTheField_AndBrowseItsOwnHistory()
        {
            yield return InGameWithChat();
            var message = MessageField;
            var recipient = _root.HudLayer.Query<TextField>(className: ChatFieldClass).ToList().Single(f => f.maxLength == 23);
            recipient.value = "Alvo1";
            yield return Send("primeira");
            recipient.value = "Alvo2";
            yield return Send("segunda");
            recipient.value = string.Empty;

            yield return Arrow(message, _keyboard.upArrowKey, KeyCode.UpArrow);
            Assert.AreEqual("segunda", message.value, "FR-3: a última enviada");
            yield return NavigateFromThePanel(message, NavigationMoveEvent.Direction.Up);
            yield return Arrow(message, _keyboard.upArrowKey, KeyCode.UpArrow);
            Assert.AreEqual("primeira", message.value);
            Assert.AreEqual(string.Empty, recipient.value);

            message.value = string.Empty;
            recipient.Focus();
            yield return Frames();
            yield return Arrow(recipient, _keyboard.upArrowKey, KeyCode.UpArrow);
            Assert.AreEqual("Alvo2", recipient.value, "FR-10: o último destinatário");
            yield return NavigateFromThePanel(recipient, NavigationMoveEvent.Direction.Up);
            yield return Arrow(recipient, _keyboard.upArrowKey, KeyCode.UpArrow);
            Assert.AreEqual("Alvo1", recipient.value);
            yield return Arrow(recipient, _keyboard.downArrowKey, KeyCode.DownArrow);
            Assert.AreEqual("Alvo2", recipient.value);
            yield return Arrow(recipient, _keyboard.downArrowKey, KeyCode.DownArrow);
            Assert.AreEqual(string.Empty, recipient.value);
            Assert.AreEqual(string.Empty, message.value);

            // Um sussurro muda a ordem dos destinatários: as setas recomeçam do mais novo.
            yield return Arrow(recipient, _keyboard.upArrowKey, KeyCode.UpArrow);
            yield return Arrow(recipient, _keyboard.upArrowKey, KeyCode.UpArrow);
            message.Focus();
            yield return Frames();
            yield return Send("terceira");
            recipient.Focus();
            yield return Frames();
            yield return Arrow(recipient, _keyboard.upArrowKey, KeyCode.UpArrow);
            yield return Arrow(recipient, _keyboard.upArrowKey, KeyCode.UpArrow);
            Assert.AreEqual("Alvo2", recipient.value, "Alvo1 passou a ser o mais novo");
        }

        // ---- modo sempre focado (T3.5) ----

        [UnityTest]
        public IEnumerator Bm_QWritesInTheField_AndBmAgainGivesQBackToTheBar()
        {
            yield return AlwaysFocused();
            var field = MessageField;

            yield return AssertTapArms(0, _keyboard.qKey, "no sempre focado, Q só escreve");
            yield return Type(field, "q");
            Assert.AreEqual("q", field.value);

            field.value = string.Empty;
            yield return Send("/bm");
            if (HasFocus(MessageField)) yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(HasFocus(MessageField), "no modo do Enter o campo vazio sai");
            yield return AssertTapArms(Heal, _keyboard.qKey, "FR-32");
        }

        [UnityTest]
        public IEnumerator AlwaysFocused_TheFocusStaysAfterSendingAndAfterLosingIt()
        {
            yield return AlwaysFocused();
            var field = MessageField;

            yield return Type(field, "oi");
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT), "digitar oi e Enter fala, sem passo anterior");
            Assert.IsTrue(HasFocus(field), "após enviar");

            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT), "Enter com o campo vazio não faz nada");
            Assert.IsTrue(HasFocus(field));

            // O clique no mundo tira o foco do UI Toolkit; em batch o mouse simulado não chega ao painel.
            field.Blur();
            yield return Frames();
            Assert.IsTrue(HasFocus(field), "o foco volta");
        }

        [UnityTest]
        public IEnumerator AlwaysFocused_EscKeepsTheFocusAndClosesTheWindow_AndAltSStillWorks()
        {
            yield return AlwaysFocused();
            var skills = AddSkillWindow();
            yield return Frames();

            yield return Tap(_keyboard.sKey, _keyboard.leftAltKey);
            Assert.IsTrue(skills.IsOpen, "atalho com Alt");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(skills.IsOpen, "o Esc age como fora do campo");
            Assert.IsTrue(HasFocus(MessageField), "e não tira o foco");
        }

        [UnityTest]
        public IEnumerator AlwaysFocused_AnotherTextFieldKeepsTheKeyboard()
        {
            yield return AlwaysFocused();
            var other = AddField();
            yield return Frames();

            other.Focus();
            yield return Frames(6);
            Assert.IsTrue(HasFocus(other), "o chat não rouba o foco");

            other.Blur();
            yield return Frames();
            Assert.IsTrue(HasFocus(MessageField));
        }

        // A visibilidade é posta à mão: o Alt+F10 só chega na T4.4.
        [UnityTest]
        public IEnumerator WindowHidden_TheEnterModeApplies_AndEnterDoesNothing()
        {
            yield return AlwaysFocused();
            var field = MessageField;

            SetMember(_chat, "WindowVisible", false);
            yield return Frames();
            field.Blur();
            yield return Frames();
            Assert.IsFalse(HasFocus(field), "escondida, o foco não volta");

            yield return AssertTapArms(Heal, _keyboard.qKey, "letras voltam à barra");
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(HasFocus(field));
            Assert.IsFalse(_root.Keyboard.Submit.Dispatch(), "o Enter não é consumido");

            SetMember(_chat, "WindowVisible", true);
            yield return Frames();
            Assert.IsTrue(HasFocus(field), "de volta ao sempre focado");
        }

        [UnityTest]
        public IEnumerator NpcDialogOpen_EnterSpaceAndArrowsGoToIt_AndNotToTheMessageField()
        {
            yield return AlwaysFocused();
            var npc = BinderObject("Npc Dialog Binder").AddComponent<NpcDialogBinder>();
            npc.World = _rig.World;
            npc.Input = _input;
            npc.Root = _root;
            npc.Ui = _ui;
            NpcDialogViewTests.WireAssets(npc);
            npc.gameObject.SetActive(true);
            yield return Frames(5);
            var field = MessageField;

            // Uma mensagem enviada, para as setas terem o que trazer se o campo as lesse.
            yield return Send("antes");
            _rig.Client.ClearRecords();
            _rig.Client.Deliver(new NPC_DIALOG_TEXT(Hex(Le(NpcId) + Chars("Olá") + "00")));
            _rig.Client.Deliver(new NPC_DIALOG_NEXT(Hex(Le(NpcId))));
            yield return Frames(5);
            Assert.IsTrue(HasFocus(field), "o campo principal continua focado");

            field.value = "oi";
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1, Sent(PacketIds.NPC_NEXT_REQUEST), "o Enter avança a conversa");
            Assert.AreEqual(0, Sent(PacketIds.GLOBAL_CHAT));
            Assert.AreEqual("oi", field.value);

            _rig.Client.Deliver(new NPC_DIALOG_NEXT(Hex(Le(NpcId))));
            yield return Frames(5);
            yield return Tap(_keyboard.spaceKey);
            yield return Key(field, ' ', KeyCode.Space);
            Assert.AreEqual(2, Sent(PacketIds.NPC_NEXT_REQUEST), "o Espaço também");
            Assert.AreEqual("oi", field.value, "e não é escrito");

            _rig.Client.Deliver(new NPC_DIALOG_MENU(Hex(Le(NpcId) + Chars("a:b") + "00")));
            yield return Frames(5);
            yield return Tap(_keyboard.downArrowKey);
            yield return Key(field, '\0', KeyCode.UpArrow);
            Assert.AreEqual("oi", field.value, "as setas não trazem as enviadas");
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1, Sent(PacketIds.NPC_MENU_CHOICE), "a escolha vai à conversa");
            Assert.AreEqual(0, Sent(PacketIds.GLOBAL_CHAT));
        }

        // ---- a janela (T3.3): posição, histórico no warp e o que se cola ----

        VisualElement Window => _root.HudLayer.Q("chat-window");

        List<string> Lines => Window.Q("chat-lines").Query<Label>().ToList().Select(l => l.text).ToList();

        [UnityTest]
        public IEnumerator Window_OpensAtTheBottomLeft_WithoutCloseButton_AndEscKeepsIt()
        {
            yield return InGame();
            var go = BinderObject("Chat Binder");
            var chat = go.AddComponent<Uninarok.World.UI.Chat.ChatBinder>();
            chat.World = _rig.World;
            chat.Input = _input;
            chat.Root = _root;
            chat.Ui = _ui;
            chat.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Chat/Chat.uss");
            Assert.IsNotNull(chat.Style, "Chat.uss");
            chat.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/ChatWindow.uxml");
            chat.WhisperTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/WhisperWindow.uxml");
            chat.RoomTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/RoomWindow.uxml");
            chat.RoomCreateTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/RoomCreateWindow.uxml");
            chat.MacroTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/MacroWindow.uxml");
            chat.EmoteListTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/EmoteListWindow.uxml");
            chat.AnnouncementTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/Announcement.uxml");
            chat.BalloonTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/Balloon.uxml");
            chat.RoomPlateTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Chat/RoomPlate.uxml");
            go.SetActive(true);
            yield return Frames(8);

            var window = Window;
            Assert.AreEqual(DisplayStyle.Flex, window.resolvedStyle.display, "visível em jogo");
            Assert.AreEqual(600f, window.layout.width, 1f);
            Assert.AreEqual(0f, window.layout.x, 1f, "FR-1: à esquerda");
            Assert.AreEqual(_root.HudLayer.layout.height, window.layout.yMax, 1f, "FR-1: embaixo");
            Assert.IsTrue(window.ClassListContains("ui-blocks-world"));
            Assert.IsNull(window.Q<Button>("window-close"), "sem X");

            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(DisplayStyle.Flex, window.resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator History_SurvivesAMapChange_AndGoesAwayWithTheSession()
        {
            yield return InGameWithChat();
            yield return Send("antes do warp");
            _rig.Client.Deliver(new OWN_MESSAGE(Hex(Chars("aviso do servidor") + "00")));
            yield return Frames();
            CollectionAssert.Contains(Lines, "aviso do servidor");

            LogAssert.Expect(LogType.Warning, new Regex("elsewhere.*no converted scene"));
            _rig.ChangeMap("elsewhere.gat", 10, 10);
            yield return _rig.WaitInGame();
            yield return Frames(5);
            CollectionAssert.Contains(Lines, "aviso do servidor", "FR-1: a troca de mapa mantém o histórico");

            _rig.World.Session.Chat.Log.ClearLines();
            yield return Frames();
            Assert.IsEmpty(Lines, "o histórico apagado sai da janela");
        }

        [UnityTest]
        public IEnumerator MessageField_DropsControlCharacters()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.enterKey);
            var field = MessageField;

            field.value = "a\u0001b\u007fc\td\u009de";
            yield return Frames();
            Assert.AreEqual("abc de", field.value);
        }

        // ---- barra de atalhos (T3.6) ----

        [UnityTest]
        public IEnumerator F1_UsesTheFirstSlot_InBothModes_AndTextKeysUseNoneWhenAlwaysFocused()
        {
            yield return InGameWithChat();
            yield return AssertTapArms(Bash, _keyboard.f1Key, "F1 no modo do Enter");
            yield return Tap(_keyboard.enterKey);
            yield return AssertTapArms(Bash, _keyboard.f1Key, "F1 digitando");
            yield return AssertTapArms(0, _keyboard.f1Key, "Alt+F1 é de outro atalho", _keyboard.leftAltKey);
            yield return AssertTapArms(0, _keyboard.f1Key, "Ctrl+F1 também", _keyboard.leftCtrlKey);

            yield return Send("/bm");
            yield return AssertTapArms(Bash, _keyboard.f1Key, "F1 no sempre focado");
            yield return AssertTapArms(0, _keyboard.digit1Key, "1 só escreve");
            yield return AssertTapArms(0, _keyboard.qKey, "Q só escreve");
        }

        // ---- macros (T5.7) ----

        [UnityTest]
        public IEnumerator Alt1_RunsTheFirstMacro_InBothModes_AndUsesNoSlot()
        {
            yield return InGameWithChat();
            yield return AssertTapArms(0, _keyboard.digit1Key, "Alt+1 não usa o slot", _keyboard.leftAltKey);
            Assert.AreEqual(1, Sent(PacketIds.EMOTION_REQUEST), "o macro inicial é /!");

            yield return Send("/bm");
            _rig.Client.ClearRecords();
            yield return Tap(_keyboard.digit1Key, _keyboard.leftAltKey);
            Assert.AreEqual(1, Sent(PacketIds.EMOTION_REQUEST), "FR-33: Alt+1 continua valendo");
            Assert.IsTrue(HasFocus(MessageField));
        }

        [UnityTest]
        public IEnumerator Alt1_WithAText_SaysIt()
        {
            var prefsType = typeof(UiWorldBinder).Assembly.GetType("Uninarok.World.UI.Chat.PlayerPrefsChatPrefs");
            var set = prefsType.GetMethod("SetMacro", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(set, "PlayerPrefsChatPrefs sem o método SetMacro");
            set.Invoke(Activator.CreateInstance(prefsType, true), new object[] { 0, "oi do macro" });
            yield return InGameWithChat();

            yield return Tap(_keyboard.digit1Key, _keyboard.leftAltKey);

            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT), "FR-22: o personagem diz o texto");
        }

        [UnityTest]
        public IEnumerator AltM_OpensTheTenMacros_AndAnEditedOneIsSaid()
        {
            yield return InGameWithChat();

            yield return Tap(_keyboard.mKey, _keyboard.leftAltKey);
            var window = _root.HudLayer.parent.Q<UiWindow>("chat.macros");
            Assert.IsNotNull(window, "FR-22: Alt+M abre os macros");
            Assert.IsTrue(window.IsOpen);
            var fields = window.Content.Query<TextField>(className: ChatFieldClass).ToList();
            Assert.AreEqual(10, fields.Count);
            Assert.IsTrue(fields.All(f => f.ClassListContains("ui-chat-field--aux")), "FR-33");

            fields[9].value = "oi do zero";
            fields[9].Focus();
            yield return Frames();
            yield return Tap(_keyboard.digit0Key, _keyboard.leftAltKey);
            Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT), "Alt+0 é a décima casa, também num campo dos macros");

            yield return Tap(_keyboard.mKey, _keyboard.leftAltKey);
            Assert.IsFalse(window.IsOpen, "Alt+M de novo fecha");
            Assert.IsFalse(HasFocus(fields[9]), "o foco não fica na janela escondida");
        }

        // ---- criação de sala (T6.3) ----

        UiWindow RoomForm => _root.HudLayer.parent.Q<UiWindow>("chat.room.create");

        static void Activate(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator AltC_AndChatCommand_OpenTheSameRoomForm()
        {
            yield return InGameWithChat();

            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            var window = RoomForm;
            Assert.IsNotNull(window, "FR-23: Alt+C abre a criação de sala");
            Assert.IsTrue(window.IsOpen);
            Assert.IsTrue(HasFocus(window.Q<TextField>("room-title")), "o cursor vai ao título");

            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            Assert.IsFalse(window.IsOpen, "Alt+C de novo fecha");
            Assert.IsFalse(HasFocus(window.Q<TextField>("room-title")), "o foco não fica na janela escondida");

            yield return Send("/chat");
            Assert.AreSame(window, RoomForm);
            Assert.IsTrue(window.IsOpen, "FR-23: /chat abre a mesma janela");
            Assert.IsTrue(HasFocus(window.Q<TextField>("room-title")));
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [UnityTest]
        public IEnumerator RoomForm_CreatesAPrivateRoomWithPassword_OnEnter()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            var window = RoomForm;
            var title = window.Q<TextField>("room-title");
            var limit = window.Q<TextField>("room-limit");
            var password = window.Q<TextField>("room-password");
            var create = window.Q<Button>("room-create");
            Assert.IsFalse(create.enabledSelf, "sem título");
            Assert.IsFalse(password.enabledSelf, "a pública não tem senha");
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
            Assert.IsTrue(window.IsOpen);

            title.value = "Sala ção";
            limit.value = "1";
            Assert.IsFalse(create.enabledSelf, "o limite vai de 2 a 20");
            limit.value = "1a2";
            Assert.AreEqual("12", limit.value);
            Activate(window.Q<Button>("room-type"));
            yield return Frames();
            Assert.IsTrue(password.enabledSelf);
            password.value = "abc";
            password.Focus();
            yield return Frames();
            yield return Tap(_keyboard.enterKey);

            Assert.AreEqual(1, _rig.Client.Sent.Count);
            var expected = new ROOM_CREATE(12, 0, "abc", "Sala ção");
            var bytes = new byte[expected.WireSize];
            expected.Serialize(bytes);
            CollectionAssert.AreEqual(bytes, _rig.Client.Sent[0].Bytes);
            Assert.IsFalse(window.IsOpen);
            Assert.AreEqual(string.Empty, password.value);
        }

        [UnityTest]
        public IEnumerator RoomForm_SurvivesANewBinder()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            var window = RoomForm;

            Object.Destroy(_chat.gameObject);
            yield return Frames();
            Assert.IsFalse(window.IsOpen);
            yield return AddChat();
            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);

            Assert.AreSame(window, RoomForm);
            Assert.IsTrue(window.IsOpen);
            Assert.AreEqual(1, window.Query<TextField>("room-title").ToList().Count);
            Assert.AreEqual(1, window.Query<Button>("room-create").ToList().Count);
        }

        // ---- lista de emotes (T5.6) ----

        UiWindow EmoteList => _root.HudLayer.parent.Q<UiWindow>("chat.emotes");
        List<Button> ShownEmotes() => EmoteList.Content.Query<Button>(className: "chat-emote").ToList()
            .FindAll(button => button.resolvedStyle.display != DisplayStyle.None);

        [UnityTest]
        public IEnumerator AltL_AndEmotion_OpenTheEmoteList_AndAClickSendsTheEmote()
        {
            yield return InGameWithChat();

            yield return Tap(_keyboard.lKey, _keyboard.leftAltKey);
            Assert.IsNotNull(EmoteList, "FR-21: Alt+L abre a lista");
            Assert.IsTrue(EmoteList.IsOpen);
            var emote = EmoteList.Content.Query<Button>(className: "chat-emote").First();
            Assert.IsNotNull(emote, "um botão por emote");
            Assert.AreEqual("emote-0", emote.name, "a ordem do cliente original começa no /!");
            Assert.IsTrue(string.IsNullOrEmpty(emote.text), "FR-21: ícone, sem o texto do comando");
            for (int i = 0; i < 600 && emote.childCount == 0; i++) yield return null;
            Assert.Greater(emote.childCount, 0, "o ícone foi desenhado");
            Assert.AreEqual(30, ShownEmotes().Count, "30 por página");
            var page = EmoteList.Content.Q<Label>("emote-page");
            Assert.AreEqual("1 / 3", page.text);
            Activate(EmoteList.Content.Q<Button>("emote-next"));
            yield return Frames();
            Assert.AreEqual("2 / 3", page.text);
            Assert.AreEqual(30, ShownEmotes().Count);
            Assert.AreNotSame(emote, ShownEmotes()[0], "Próximo troca de página");
            Activate(EmoteList.Content.Q<Button>("emote-previous"));
            yield return Frames();
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = emote;
                emote.SendEvent(submit);
            }
            yield return Frames();
            Assert.AreEqual(1, Sent(PacketIds.EMOTION_REQUEST));

            _root.Windows.Close(EmoteList);
            yield return Frames();
            yield return Send("/emotion");
            Assert.IsTrue(EmoteList.IsOpen, "FR-21: /emotion também abre");
        }

        [UnityTest]
        public IEnumerator EmoteList_SurvivesANewBinder()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.lKey, _keyboard.leftAltKey);
            var window = EmoteList;
            int buttons = window.Content.Query<Button>(className: "chat-emote").ToList().Count;

            Object.Destroy(_chat.gameObject);
            yield return Frames();
            Assert.IsFalse(window.IsOpen);
            yield return AddChat();
            _rig.Client.ClearRecords();
            yield return Tap(_keyboard.lKey, _keyboard.leftAltKey);

            Assert.AreSame(window, EmoteList);
            Assert.IsTrue(window.IsOpen);
            var emotes = window.Content.Query<Button>(className: "chat-emote").ToList();
            Assert.AreEqual(buttons, emotes.Count, "os botões são refeitos, não somados");
            Activate(emotes[0]);
            yield return Frames();
            Assert.AreEqual(1, Sent(PacketIds.EMOTION_REQUEST), "o clique usa a sessão do binder novo");
        }
    }
}
