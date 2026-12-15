using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0019 FR-10 (PLAN-0019 4.10, 6): a janela de descrição e a "Informação de Conjuração", abertas pelo clique direito na janela
    // de skills (SkillWindowBinder) num painel de verdade, com o mouse do Input System, a sessão simulada e o catálogo montado à mão.
    public class SkillDescriptionPlayTests : InputTestFixture
    {
        sealed class MemoryStore : IWindowPositionStore
        {
            readonly Dictionary<string, Vector2> _positions = new Dictionary<string, Vector2>();
            public bool TryLoad(string id, out Vector2 position) => _positions.TryGetValue(id, out position);
            public void Save(string id, Vector2 position) => _positions[id] = position;
        }

        sealed class MemoryLevelStore : ISkillLevelStore
        {
            public void Load(int characterId, Dictionary<int, int> levels) => levels.Clear();
            public void Save(int characterId, Dictionary<int, int> levels) { }
        }

        // ids reais do cliente: Basic Skill 1 (passiva, sem dado de conjuração), Heal 28 (com descrição e conjuração), Increase AGI 29, Decrease AGI 30
        const int Basic = 1, Heal = 28, IncAgi = 29, DecAgi = 30, Acolyte = 4, Novice = 0;

        GameObject _go;
        PanelSettings _panelSettings;
        VisualElement _layer;
        UiWindowManager _manager;
        Mouse _mouse;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSettings _worldSettings;
        SkillSettings _skillSettings;
        WorldSession _session;
        SkillDatabase _db;
        SkillWindowBinder _binder;
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
            _go = new GameObject("Skill Description UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            _panelSettings = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset"));
            document.panelSettings = _panelSettings;
            _go.SetActive(true);
            document.rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss"));
            _layer = new VisualElement { pickingMode = PickingMode.Ignore };
            _layer.style.position = Position.Absolute;
            _layer.style.width = 900f;
            _layer.style.height = 700f;
            document.rootVisualElement.Add(_layer);
            _manager = new UiWindowManager(_layer, new MemoryStore());
        }

        [UnityTearDown]
        public IEnumerator TearDownWindow()
        {
            UnityEngine.Object.Destroy(_go);
            yield return null;
            UnityEngine.Object.Destroy(_panelSettings);
            _session?.Dispose();
            _flow?.Dispose();
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
        }

        // ---- montagem ----

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(a);
            _created.Add(a);
            return a;
        }

        // Curar tem 3 níveis de conjuração (nível 1: fixa 0.2s, variável 0.8s, pós 1s, recarga 0s); as outras não têm dado.
        SkillDatabase BuildDb()
        {
            var defs = new (int Id, int Max, bool Separate, (int, int)[] Needs)[]
            {
                (Basic, 9, false, null), (Heal, 10, true, null), (IncAgi, 10, false, new[] { (Heal, 3) }), (DecAgi, 10, false, new[] { (IncAgi, 1) }),
            };
            var skills = new List<SkillRecord>();
            var needs = new List<SkillPrerequisite>();
            foreach (var d in defs)
            {
                var r = new SkillRecord
                {
                    Id = d.Id, IdName = "SK_" + d.Id, Names = new[] { "n" + d.Id, "n" + d.Id, "n" + d.Id, "n" + d.Id },
                    MaxLevel = (byte)d.Max, FirstNeed = needs.Count, NeedCount = d.Needs?.Length ?? 0, SeparateLevels = d.Separate,
                };
                if (d.Id == Heal) { r.FirstSp = 0; r.SpCount = 10; r.FirstCast = 0; r.CastCount = 3; }
                if (d.Needs != null) foreach (var (s, l) in d.Needs) needs.Add(new SkillPrerequisite { SkillId = s, Level = (byte)l });
                skills.Add(r);
            }
            var jobs = new[]
            {
                new JobRecord { Job = Novice, Name = "Novice", Parent = -1, FirstSkill = 0, SkillCount = 1, Covered = true },
                new JobRecord { Job = Acolyte, Name = "Acolyte", Parent = Novice, FirstSkill = 1, SkillCount = 3, Covered = true },
            };
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c =>
                {
                    c.Skills = skills.ToArray(); c.Jobs = jobs; c.SkillIdsByJob = new[] { Basic, Heal, IncAgi, DecAgi };
                    c.SkillSlotsByJob = new[] { 0, 1, 2, 3 }; c.Prerequisites = needs.ToArray();
                    c.SpAmounts = new[] { 13, 16, 19, 22, 25, 28, 31, 34, 37, 40 };
                    c.CastTimes = new[]
                    {
                        new SkillCastTime { Fixed = 200, Variable = 800, AfterCast = 1000, Cooldown = 0 },
                        new SkillCastTime { Fixed = 300, Variable = 1250, AfterCast = 1000, Cooldown = 5000 },
                        new SkillCastTime { Fixed = 0, Variable = 0, AfterCast = 0, Cooldown = 0 },
                    };
                }),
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

        // Curar e Aumentar Agilidade têm descrição; Básica e Diminuir Agilidade não (só o título).
        SkillDescriptionAsset BuildDescriptions()
        {
            return Make<SkillDescriptionAsset>(a =>
            {
                a.SkillIds = new[] { Heal, IncAgi };
                a.FirstLine = new[] { 0, 3 };
                a.LineCount = new[] { 3, 1 };
                a.Lines = new[] { "Nível máximo: 10", "Tipo: <color=#0000ff>Suporte</color>", "Alvo &lt; 5 células", "Aumenta a Agilidade." };
            });
        }

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        static SKILL_LIST List(params (int Id, int Level, bool Up, uint Inf)[] skills)
        {
            var b = new StringBuilder();
            foreach (var s in skills)
                b.Append(Le16(s.Id)).Append(Le(s.Inf)).Append(Le16(s.Level)).Append(Le16(10)).Append(Le16(9)).Append('0', 48).Append(s.Up ? "01" : "00");
            return new SKILL_LIST(Hex(b.ToString()));
        }

        static byte[] Character(int job, int points)
        {
            var c = new CharInfo
            {
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = (short)job, Hair = 5, SkillPoint = (short)points,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

        void BuildSession(int points)
        {
            _client = new FakeNetworkClient();
            _local = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, _local, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _clock = new ServerClock(_local);
            _worldSettings = Make<WorldSettings>();
            _session = new WorldSession(_client, _flow, _clock, _worldSettings);

            _flow.StartLogin("u", "p");
            _client.RaiseConnected(ConnectionRole.Login);
            _client.Deliver(TestPackets.AcceptLogin(TestPackets.ServerEntry(new byte[] { 10, 0, 0, 1 }, 6121, "First")));
            _flow.SelectServer(0);
            _client.RaiseConnected(ConnectionRole.Character);
            _client.Deliver(TestPackets.CharacterData(Character(Acolyte, points)));
            _client.Deliver(TestPackets.PinLoginState(0));
            _flow.SelectCharacter(0);
            _client.Deliver(TestPackets.MapAccepted(140593, "prontera.gat", new byte[] { 10, 0, 0, 2 }, 6122));
            _client.RaiseConnected(ConnectionRole.Map);
            _client.Deliver(TestPackets.AuthenticationAccepted());
            _session.BeginMap(new OpenGrid());
            _flow.MapLoaded();

            _db = BuildDb();
            _skillSettings = Make<SkillSettings>();
            _session.UseSkills(_skillSettings, _db, new FakeSoundCentre());
            _client.Deliver(List((Basic, 9, false, 0u), (Heal, 5, false, 4u), (IncAgi, 1, false, 4u), (DecAgi, 0, true, 4u)));
            _client.ClearRecords();
        }

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        // O binder com as descrições; a janela de skills abre perto do canto e a de descrição ao lado, tudo dentro da camada de 900 x 700.
        SkillWindowBinder OpenBinder(bool withDescriptions = true)
        {
            var actions = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(actions);
            actions.FindActionMap("World").Enable();
            BuildSession(points: 1);

            var go = new GameObject("Skill Description Binder");
            _created.Add(go);
            go.SetActive(false);
            _binder = go.AddComponent<SkillWindowBinder>();
            _binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            _binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml");
            _binder.CellTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml");
            _binder.RowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml");
            _binder.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionWindow.uxml");
            _binder.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionLine.uxml");
            _binder.CastTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastWindow.uxml");
            _binder.CastRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastRow.uxml");
            _binder.SkillSkin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            _binder.DefaultPositionRatio = new Vector2(0.02f, 0.02f);
            if (withDescriptions) _binder.Descriptions = BuildDescriptions();
            _binder.UseSources(_session, _db, _clock, _manager, AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset"),
                actions.FindAction("World/SkillWindow"), () => true, new MemoryLevelStore());
            go.SetActive(true);
            return _binder;
        }

        // ---- ponteiro ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        Vector2 ToScreen(Vector2 panel)
        {
            var panelSize = _layer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / panelSize.x, Screen.height - panel.y * Screen.height / panelSize.y);
        }

        IEnumerator MoveTo(VisualElement element)
        {
            Vector2 at = element.worldBound.center;
            Move(_mouse.position, ToScreen(at + new Vector2(-3f, 0f)));
            yield return null;
            Move(_mouse.position, ToScreen(at));
            yield return Frames();
        }

        IEnumerator Click(VisualElement element)
        {
            yield return MoveTo(element);
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return Frames();
        }

        IEnumerator RightClick(VisualElement element)
        {
            yield return MoveTo(element);
            Press(_mouse.rightButton);
            yield return null;
            Release(_mouse.rightButton);
            yield return Frames();
        }

        static int IndexIn(SkillWindowModel model, int skillId)
        {
            for (int i = 0; i < model.CellCount(SkillTab.First); i++)
                if (model.Cell(SkillTab.First, i).SkillId == skillId) return i;
            return -1;
        }

        SkillCellView CellOf(int skillId) => _binder.View.CellAt(SkillTab.First, IndexIn(_binder.Model, skillId));

        SkillRowView RowOf(int skillId)
        {
            SkillWindowView view = _binder.View;
            for (int i = 0; i < view.RowsIn(SkillTab.First); i++)
                if (view.RowAt(SkillTab.First, i).SkillId == skillId) return view.RowAt(SkillTab.First, i);
            Assert.Fail("sem a linha da skill " + skillId);
            return null;
        }

        SkillDescriptionWindow Description => _binder.DescriptionWindow;

        IEnumerator OpenSkills()
        {
            OpenBinder();
            _binder.Toggle();
            yield return Frames();
        }

        // ---- casos ----

        [UnityTest]
        public IEnumerator RightClickOnACell_OpensTheDescription_WithTheNameAndTheLines()
        {
            yield return OpenSkills();
            Assert.IsNull(Description, "só nasce na primeira abertura");

            yield return RightClick(CellOf(Heal));

            Assert.IsNotNull(Description);
            Assert.IsTrue(Description.Window.IsOpen);
            Assert.AreEqual("n28", Description.TitleText, "o título é o nome da skill");
            Assert.AreEqual(Heal, Description.SkillId);
            Assert.AreEqual(3, Description.LineCount);
            Assert.AreEqual("Nível máximo: 10", Description.LineText(0));
            Assert.AreEqual(DisplayStyle.Flex, Description.Window.resolvedStyle.display);
            Assert.IsTrue(_binder.IsOpen, "a janela de skills continua aberta");
        }

        [UnityTest]
        public IEnumerator RightClickOnARow_InTheList_OpensTheDescription()
        {
            yield return OpenSkills();
            yield return Click(_binder.View.Window.Q("window-minimize"));
            Assert.AreEqual(SkillWindowMode.List, _binder.View.Mode);

            yield return RightClick(RowOf(Heal));

            Assert.IsTrue(Description.Window.IsOpen);
            Assert.AreEqual("n28", Description.TitleText);
        }

        [UnityTest]
        public IEnumerator AnotherRightClick_SwapsTheContent_InTheSameWindow()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));
            UiWindow first = Description.Window;

            yield return RightClick(CellOf(IncAgi));

            Assert.AreSame(first, Description.Window, "uma só janela de descrição");
            Assert.AreEqual("n29", Description.TitleText);
            Assert.AreEqual(1, Description.LineCount, "as linhas de sobra somem");
            Assert.AreEqual("Aumenta a Agilidade.", Description.LineText(0));

            yield return RightClick(CellOf(DecAgi));
            Assert.AreEqual("n30", Description.TitleText, "sem descrição: só o nome");
            Assert.AreEqual(0, Description.LineCount);
            Assert.IsTrue(Description.Window.IsOpen);
        }

        [UnityTest]
        public IEnumerator EscAndTheX_CloseTheDescription()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));

            Assert.IsTrue(_manager.CloseFront(), "o Esc da base fecha a mais da frente");
            Assert.IsFalse(Description.Window.IsOpen, "FR-10: Esc fecha a descrição");
            Assert.IsTrue(_binder.IsOpen, "e só ela");

            yield return RightClick(CellOf(Heal));
            Assert.IsTrue(Description.Window.IsOpen);
            yield return Click(Description.Window.Q("window-close"));
            Assert.IsFalse(Description.Window.IsOpen, "FR-10: o X fecha");
        }

        [UnityTest]
        public IEnumerator ClosingTheSkillsWindow_ClosesTheDescriptionAndTheCastWindow()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));
            yield return Click(Description.ClockButton);
            Assert.IsTrue(Description.CastWindow.IsOpen);

            _binder.Toggle();   // Alt+S: fecha a de skills
            yield return Frames();

            Assert.IsFalse(_binder.IsOpen);
            Assert.IsFalse(Description.Window.IsOpen, "fecha junto com o dono");
            Assert.IsFalse(Description.CastWindow.IsOpen, "e a de conjuração com ela");
        }

        [UnityTest]
        public IEnumerator CloseAll_ClosesTheDescriptionToo()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));

            _manager.CloseAll();

            Assert.IsFalse(_binder.IsOpen);
            Assert.IsFalse(Description.Window.IsOpen);
        }

        [UnityTest]
        public IEnumerator OpenedWithANullOwner_DoesNotCloseWithTheSkillsWindow()
        {
            yield return OpenSkills();
            _binder.ShowDescription(Heal, null);   // como a barra de atalhos (SPEC-0020)
            yield return Frames();
            Assert.IsTrue(Description.Window.IsOpen);

            _binder.Toggle();
            yield return Frames();
            Assert.IsFalse(_binder.IsOpen);
            Assert.IsTrue(Description.Window.IsOpen, "dono nulo: não fecha com ninguém");

            _binder.Toggle();
            yield return Frames();
            _binder.ShowDescription(Heal, _binder.View.Window);   // com o dono, passa a fechar com ele
            _binder.Toggle();
            yield return Frames();
            Assert.IsFalse(Description.Window.IsOpen);
        }

        [UnityTest]
        public IEnumerator RightClick_DoesNotAddAPendingLevel_AndSendsNothing()
        {
            yield return OpenSkills();
            Assert.AreEqual(0, _binder.Model.PendingTotal);

            yield return RightClick(CellOf(DecAgi));   // a skill que pode subir
            yield return RightClick(CellOf(Heal));

            Assert.AreEqual(0, _binder.Model.PendingTotal, "FR-3: o botão direito não é clique");
            Assert.AreEqual("1", _binder.View.PointsText, "o rodapé não mudou");
            Assert.AreEqual(0, _client.SentCount(0x0112));
            Assert.IsTrue(Description.Window.IsOpen);
        }

        // FR-10: o rodapé da skin fecha a janela embaixo, e o relógio é a imagem do cliente original, à direita, antes do X.
        [UnityTest]
        public IEnumerator Window_ShowsTheSkinnedFooter_AndTheClockImageBeforeTheCloseButton()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));

            UiWindow window = Description.Window;
            VisualElement footer = window.Footer;
            Assert.AreEqual(DisplayStyle.Flex, footer.resolvedStyle.display);
            Assert.Greater(footer.layout.height, 0f);
            Assert.AreEqual(window.layout.height, footer.layout.yMax, 0.5f, "fecha a janela embaixo");

            var skin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            VisualElement clock = Description.ClockButton;
            Assert.AreSame(skin.CastInfo, clock.resolvedStyle.backgroundImage.sprite, "imagem do relógio");
            Assert.AreEqual(skin.CastInfo.rect.width, clock.layout.width, 0.5f);
            VisualElement titleBar = window.Q("window-title-bar");
            Assert.AreSame(titleBar, clock.parent);
            Assert.AreEqual(titleBar.IndexOf(window.Q("window-close")) - 1, titleBar.IndexOf(clock), "logo antes do X");
            Assert.LessOrEqual(clock.worldBound.xMax, window.Q("window-close").worldBound.xMin + 0.5f);
            Assert.Greater(clock.worldBound.xMin, window.Q("window-icon").worldBound.xMax, "não fica na borda esquerda");
        }

        // FR-10: o rodapé da skin fecha a janela de conjuração embaixo, como nas outras janelas.
        [UnityTest]
        public IEnumerator CastWindow_ShowsTheSkinnedFooter()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));
            yield return Click(Description.ClockButton);

            UiWindow cast = Description.CastWindow;
            VisualElement footer = cast.Footer;
            Assert.AreEqual(DisplayStyle.Flex, footer.resolvedStyle.display);
            Assert.Greater(footer.layout.height, 0f);
            Assert.AreEqual(cast.layout.height, footer.layout.yMax, 0.5f, "fecha a janela embaixo");
        }

        [UnityTest]
        public IEnumerator Clock_OpensTheCastWindow_WithOneRowPerLevel()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));
            Assert.IsTrue(Description.ClockButton.enabledSelf, "Curar tem dado de conjuração");
            Assert.IsFalse(Description.CastWindow.IsOpen);

            yield return Click(Description.ClockButton);

            Assert.IsTrue(Description.CastWindow.IsOpen);
            Assert.AreEqual(3, Description.CastRowCount, "uma linha por nível");
            Assert.AreEqual("Nv. 1 | 0.2s / 0.8s | 1s / 0s", Description.CastRowText(0));
            Assert.AreEqual("Nv. 2 | 0.3s / 1.25s | 1s / 5s", Description.CastRowText(1));
            Assert.AreEqual("Nv. 3 | 0s / 0s | 0s / 0s", Description.CastRowText(2));
            Assert.AreEqual("Informação de Conjuração", Description.CastWindow.Q<Label>("window-title").text);
            Assert.AreEqual("n28", Description.CastWindow.Q<Label>("skill-cast-name").text, "o nome da skill");

            // Esc e X fecham a de conjuração; a de descrição fica.
            Assert.IsTrue(_manager.CloseFront());
            Assert.IsFalse(Description.CastWindow.IsOpen, "Esc fecha a mais da frente: a de conjuração");
            Assert.IsTrue(Description.Window.IsOpen);

            yield return Click(Description.ClockButton);
            Assert.IsTrue(Description.CastWindow.IsOpen);
            yield return Click(Description.CastWindow.Q("window-close"));
            Assert.IsFalse(Description.CastWindow.IsOpen, "o X fecha");
            Assert.IsTrue(Description.Window.IsOpen);
        }

        [UnityTest]
        public IEnumerator Clock_IsDisabledWithoutData_AndSwappingUpdatesTheOpenCastWindow()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Basic));
            Assert.IsFalse(Description.ClockButton.enabledSelf, "sem tempos no catálogo: relógio desabilitado");
            yield return Click(Description.ClockButton);
            Assert.IsFalse(Description.CastWindow.IsOpen, "e não abre nada");

            yield return RightClick(CellOf(Heal));
            yield return Click(Description.ClockButton);
            Assert.IsTrue(Description.CastWindow.IsOpen);

            yield return RightClick(CellOf(Basic));   // trocar para uma skill sem dado fecha a de conjuração
            Assert.IsFalse(Description.CastWindow.IsOpen);
            Assert.IsFalse(Description.ClockButton.enabledSelf);
        }

        [UnityTest]
        public IEnumerator ClosingTheDescription_ClosesTheCastWindow()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));
            yield return Click(Description.ClockButton);
            Assert.IsTrue(Description.CastWindow.IsOpen);

            Description.Close();

            Assert.IsFalse(Description.Window.IsOpen);
            Assert.IsFalse(Description.CastWindow.IsOpen, "fecha com a de descrição");
        }

        [UnityTest]
        public IEnumerator WithoutDescriptionData_ShowsOnlyTheName()
        {
            OpenBinder(withDescriptions: false);
            _binder.Toggle();
            yield return Frames();

            yield return RightClick(CellOf(Heal));

            Assert.IsTrue(Description.Window.IsOpen);
            Assert.AreEqual("n28", Description.TitleText);
            Assert.AreEqual(0, Description.LineCount);
        }

        [Test]
        public void Seconds_UsesUpToTwoDecimals_WithAPointAndAnS()
        {
            Assert.AreEqual("0s", SkillDescriptionWindow.Seconds(0));
            Assert.AreEqual("0.2s", SkillDescriptionWindow.Seconds(200));
            Assert.AreEqual("1s", SkillDescriptionWindow.Seconds(1000));
            Assert.AreEqual("1.25s", SkillDescriptionWindow.Seconds(1250));
            Assert.AreEqual("0.05s", SkillDescriptionWindow.Seconds(50));
            Assert.AreEqual("12.5s", SkillDescriptionWindow.Seconds(12500));
        }

        // PLAN-0019 4.10: as linhas trazem "<" como "&lt;", e o rich text do UI Toolkit NÃO decodifica a entidade (medido: o rótulo fica
        // mais largo, com o texto escrito). A janela troca "&lt;" por um "<" protegido do analisador; o resultado tem a largura do "<" literal.
        [UnityTest]
        public IEnumerator EscapedLessThan_IsShownAsALiteralLessThan()
        {
            yield return OpenSkills();
            yield return RightClick(CellOf(Heal));
            Label shown = Description.Window.Query<Label>(className: "skill-desc__line").ToList()[2];
            // Mesmo estilo e mesma fonte, com o "<" já literal (sem tags no resto do texto, o rich text o mostra como está).
            var literal = new Label("Alvo < 5 células") { enableRichText = true };
            literal.AddToClassList("skill-desc__line");
            literal.style.position = Position.Absolute;
            literal.style.whiteSpace = WhiteSpace.NoWrap;
            Description.Window.Content.Add(literal);
            shown.style.position = Position.Absolute;   // largura do conteúdo, para comparar
            shown.style.whiteSpace = WhiteSpace.NoWrap;
            yield return Frames();

            Assert.AreEqual(literal.layout.width, shown.layout.width, 0.5f, "&lt; aparece como '<'");
        }
    }
}
