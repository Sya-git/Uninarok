using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio.Testing;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-16, FR-17 (plano 4.8, 6): montagem comum dos testes de tecla de atalho (sessão, UiRoot, HotbarBinder e teclado do
    // Input System), usada por ConsumerKeyTests e KeysWindowPlayTests.
    public abstract class ConsumerKeyFixture : InputTestFixture
    {
        protected sealed class MemoryPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = 1;
            public HotbarHidden Hidden { get; set; }
        }

        protected sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        protected sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        protected const int Bash = 5, Heal = 28;

        protected static readonly string[] PositionKeys =
            { "Uninarok.UI.Window." + HotbarView.BarsId, "Uninarok.UI.Window." + HotbarView.ExtrasId,
              "Uninarok.UI.Window.party", "Uninarok.UI.Window." + BasicInfoView.PositionId };

        protected readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        protected readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        protected readonly List<GameObject> _objects = new List<GameObject>();
        protected GameObject _go;
        protected UiRoot _root;
        protected UiWorldBinder _ui;
        protected HotbarBinder _binder;
        protected Keyboard _keyboard;
        protected KeyBindings _keys;
        protected FakeNetworkClient _client;
        protected FakeClock _local;
        protected NetworkFlow _flow;
        protected ServerClock _clock;
        protected WorldSession _session;
        protected SkillDatabase _db;

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            foreach (string key in PositionKeys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPositions[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            _keyboard = InputSystem.AddDevice<Keyboard>();

            _go = new GameObject("Consumer Key UI");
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
        public IEnumerator TearDownConsumers()
        {
            foreach (var go in _objects) UnityEngine.Object.Destroy(go);
            _objects.Clear();
            UnityEngine.Object.Destroy(_go);
            yield return null;
            _session?.Dispose();
            _flow?.Dispose();
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
            foreach (string key in PositionKeys)
            {
                if (_savedPositions.TryGetValue(key, out string value)) PlayerPrefs.SetString(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        protected T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(a);
            _created.Add(a);
            return a;
        }

        protected SkillDatabase BuildDb()
        {
            var sp = new[] { 8, 8, 8, 8, 8, 15, 15, 15, 15, 15 };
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

        protected static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        protected static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        protected static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        protected static byte[] Character()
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

        // Bash no slot 0 (tecla 1 e F1) e Heal no slot 1 (tecla 2 e F2).
        protected void BuildSession()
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

            _db = BuildDb();
            _session.UseSkills(Make<SkillSettings>(), _db, new FakeSoundCentre());
            var skills = new StringBuilder();
            foreach (var (id, level) in new[] { (Bash, 10), (Heal, 7) })
                skills.Append(Le16(id)).Append(Le(1u)).Append(Le16(level)).Append(Le16(15)).Append(Le16(9)).Append('0', 48).Append("00");
            _client.Deliver(new SKILL_LIST(Hex(skills.ToString())));

            var entries = new HotkeyEntry[HOTKEY_LIST.Entries];
            entries[0] = new HotkeyEntry(HotkeyEntry.TypeSkill, Bash, 10);
            entries[1] = new HotkeyEntry(HotkeyEntry.TypeSkill, Heal, 7);
            var tab = new StringBuilder("00").Append(Le16(0));
            foreach (var e in entries) tab.Append($"{e.Type:X2}").Append(Le(e.Id)).Append(Le16(e.Count));
            _client.Deliver(new HOTKEY_LIST(Hex(tab.ToString())));
        }

        protected GameObject TestObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _objects.Add(go);
            return go;
        }

        protected IEnumerator StartHotbar()
        {
            BuildSession();
            _keys = new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());

            _ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, true);

            _binder = TestObject("Hotbar Binder").AddComponent<HotbarBinder>();
            _binder.Ui = _ui;
            _binder.Root = _root;
            _binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            _binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml");
            _binder.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml");
            _binder.Skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
            _binder.UseSources(_session, _db, _clock, null, new MemoryPrefs(), _keys);
            _binder.gameObject.SetActive(true);
            yield return InputFrames();
        }

        // No InputTestFixture só há um quadro de input quando o teste pede.
        protected static IEnumerator InputFrames(int n = 3)
        {
            for (int i = 0; i < n; i++)
            {
                InputSystem.Update();
                yield return null;
            }
        }

        // Aperta e solta a tecla; confere a skill armada no quadro do aperto (0: nada).
        protected IEnumerator Tap(ButtonControl key, int expectedSkill)
        {
            _session.SkillUse.Cancel();
            Press(key);
            yield return null;
            Assert.AreEqual(expectedSkill, _session.SkillUse.ArmedSkill, key.name);
            yield return InputFrames(1);
            Release(key);
            yield return InputFrames(1);
        }

    }
}
