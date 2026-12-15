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
    // SPEC-0019 FR-9 (PLAN-0019 4.9, 6): o modo lista da janela de skills, aberta pelo SkillWindowBinder num painel de verdade, com o
    // mouse do Input System, a sessão simulada (sem servidor) e o catálogo montado à mão.
    public class SkillWindowListPlayTests : InputTestFixture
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

        // ids reais do cliente: Basic Skill 1 (passiva), Heal 28, Increase AGI 29, Decrease AGI 30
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
        bool _hadMode;
        int _savedMode;
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        public override void Setup()
        {
            base.Setup();
            // O modo lembrado é do computador: guarda o valor de quem roda os testes e o devolve no fim.
            _hadMode = PlayerPrefs.HasKey(PlayerPrefsSkillWindowModeStore.Key);
            _savedMode = PlayerPrefs.GetInt(PlayerPrefsSkillWindowModeStore.Key, 0);
            PlayerPrefs.DeleteKey(PlayerPrefsSkillWindowModeStore.Key);

            _mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
            _go = new GameObject("Skill Window List UI");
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
            if (_hadMode) PlayerPrefs.SetInt(PlayerPrefsSkillWindowModeStore.Key, _savedMode);
            else PlayerPrefs.DeleteKey(PlayerPrefsSkillWindowModeStore.Key);
        }

        // ---- montagem ----

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(a);
            _created.Add(a);
            return a;
        }

        // O catálogo da captura: Curar com níveis separados e SP por nível (nível 5 = 25), Aumentar e Diminuir Agilidade com pré-requisitos.
        SkillDatabase BuildDb()
        {
            // id, máximo, separados, pré-requisitos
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
                if (d.Id == Heal) { r.FirstSp = 0; r.SpCount = 10; }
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
                    c.SpAmounts = new[] { 13, 16, 19, 22, 25, 28, 31, 34, 37, 40 };   // Curar, níveis 1 a 10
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

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        // inf 0 = passiva; 4 = em si mesma (ativa)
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

        // Um acólito com 1 ponto: Básica 9 (passiva), Curar 5, Aumentar Agilidade 1 e Diminuir Agilidade não aprendida e pronta para subir.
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

        // O binder com o PlayerPrefs do modo ligado; a janela abre perto do canto, onde cabe nos dois tamanhos.
        SkillWindowBinder OpenBinder(bool persist = true)
        {
            var actions = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(actions);
            actions.FindActionMap("World").Enable();
            BuildSession(points: 1);

            var go = new GameObject("Skill Window List Binder");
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
            _binder.UseSources(_session, _db, _clock, _manager, AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset"),
                actions.FindAction("World/SkillWindow"), () => true, new MemoryLevelStore());
            if (persist) _binder.UseModeStore();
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

        IEnumerator Click(VisualElement element, int times = 1)
        {
            yield return MoveTo(element);
            for (int i = 0; i < times; i++)
            {
                Press(_mouse.leftButton);
                yield return null;
                Release(_mouse.leftButton);
                yield return null;
            }
            yield return Frames();
        }

        VisualElement MinimizeButton => _binder.View.Window.Q("window-minimize");

        IEnumerator OpenAndShowList()
        {
            OpenBinder();
            _binder.Toggle();
            yield return Frames();
            yield return Click(MinimizeButton);
            yield return Frames();
            Assert.AreEqual(SkillWindowMode.List, _binder.View.Mode, "o minimizar leva à lista");
        }

        SkillRowView Row(int skillId)
        {
            SkillWindowView view = _binder.View;
            for (int i = 0; i < view.RowsIn(SkillTab.First); i++)
                if (view.RowAt(SkillTab.First, i).SkillId == skillId) return view.RowAt(SkillTab.First, i);
            Assert.Fail("sem a linha da skill " + skillId);
            return null;
        }

        static int IndexIn(SkillWindowModel model, int skillId)
        {
            for (int i = 0; i < model.CellCount(SkillTab.First); i++)
                if (model.Cell(SkillTab.First, i).SkillId == skillId) return i;
            return -1;
        }

        // ---- casos ----

        [UnityTest]
        public IEnumerator Minimize_SwitchesToList_AndBackToGrid_KeepingTheTopLeftCorner()
        {
            OpenBinder();
            _binder.Toggle();
            yield return Frames();
            UiWindow window = _binder.View.Window;
            Assert.IsTrue(window.ShowMinimize, "FR-9: o botão minimizar aparece");
            Assert.AreEqual(SkillWindowMode.Grid, _binder.View.Mode, "sem valor lembrado, a grade");
            Assert.AreEqual(DisplayStyle.Flex, _binder.View.GridScroll(SkillTab.First).resolvedStyle.display);
            Assert.AreEqual(DisplayStyle.None, _binder.View.ListScroll(SkillTab.First).resolvedStyle.display);
            Rect grid = window.worldBound;
            Assert.AreEqual(542f, grid.width, 1f, "grade 542 de largura (o quadro da captura de 561)");
            Assert.AreEqual(400f, grid.height, 1f, "400 de altura");

            yield return Click(MinimizeButton);
            yield return Frames();

            Assert.AreEqual(SkillWindowMode.List, _binder.View.Mode);
            Assert.AreEqual(DisplayStyle.None, _binder.View.GridScroll(SkillTab.First).resolvedStyle.display, "a grade some");
            Assert.AreEqual(DisplayStyle.Flex, _binder.View.ListScroll(SkillTab.First).resolvedStyle.display, "a lista aparece");
            Rect list = window.worldBound;
            Assert.AreEqual(312f, list.width, 1f, "lista de 312 de largura (o quadro da captura de 332)");
            Assert.AreEqual(400f, list.height, 1f, "400 de altura, como a grade");
            Assert.AreEqual(grid.x, list.x, 0.5f, "o canto superior esquerdo fica no lugar (x)");
            Assert.AreEqual(grid.y, list.y, 0.5f, "o canto superior esquerdo fica no lugar (y)");
            Assert.IsTrue(window.IsOpen);

            yield return Click(MinimizeButton);
            yield return Frames();

            Assert.AreEqual(SkillWindowMode.Grid, _binder.View.Mode, "apertar de novo volta à grade");
            Assert.AreEqual(542f, window.worldBound.width, 1f);
            Assert.AreEqual(grid.x, window.worldBound.x, 0.5f);
            Assert.AreEqual(grid.y, window.worldBound.y, 0.5f);
        }

        [UnityTest]
        public IEnumerator Mode_IsSaved_AndRestoredWhenTheWindowReopens()
        {
            yield return OpenAndShowList();
            Assert.AreEqual(SkillWindowMode.List, new PlayerPrefsSkillWindowModeStore().Load(), "gravado a cada troca");

            _binder.Toggle();   // fecha
            yield return Frames();
            Assert.IsFalse(_binder.IsOpen);
            _binder.Toggle();   // reabre
            yield return Frames();
            Assert.IsTrue(_binder.IsOpen);
            Assert.AreEqual(SkillWindowMode.List, _binder.View.Mode, "reabre na lista");
            Assert.AreEqual(DisplayStyle.Flex, _binder.View.ListScroll(SkillTab.First).resolvedStyle.display);
            Assert.AreEqual(4, _binder.View.RowsIn(SkillTab.First));

            // O valor lembrado vale na abertura: grade gravada, grade ao abrir.
            _binder.Toggle();
            new PlayerPrefsSkillWindowModeStore().Save(SkillWindowMode.Grid);
            _binder.Toggle();
            yield return Frames();
            Assert.AreEqual(SkillWindowMode.Grid, _binder.View.Mode);
            Assert.AreEqual(DisplayStyle.None, _binder.View.ListScroll(SkillTab.First).resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator HealRow_ShowsTheChosenLevelWithArrows_AndTheSpOfThatLevel()
        {
            yield return OpenAndShowList();

            SkillRowView row = Row(Heal);
            Assert.AreEqual("n28", row.NameLabel.text, "nome inteiro do catálogo");
            Assert.AreEqual("Nv : 5 / 5", row.LevelText);
            Assert.AreEqual(DisplayStyle.Flex, row.LeftArrow.resolvedStyle.display, "◄");
            Assert.AreEqual(DisplayStyle.Flex, row.RightArrow.resolvedStyle.display, "►");
            Assert.AreEqual("Sp : 25", row.InfoLabel.text);
            Assert.IsFalse(row.NameLabel.ClassListContains("skill-row__name--unlearned"), "aprendida: nome preto");

            // A seta esquerda baixa o nível escolhido e o SP acompanha (FR-4, FR-9).
            yield return Click(row.LeftArrow);
            Assert.AreEqual("Nv : 4 / 5", row.LevelText);
            Assert.AreEqual("Sp : 22", row.InfoLabel.text);
            Assert.IsTrue(row.ChosenLabel.ClassListContains("skill-row__chosen--lower"), "o escolhido abaixo do aprendido fica rosa");
            Assert.AreEqual(0, _binder.Model.PendingTotal, "a seta não soma pendente");
        }

        [UnityTest]
        public IEnumerator Rows_PlainLevelPassiveAndNotLearned()
        {
            yield return OpenAndShowList();

            SkillRowView basic = Row(Basic);
            Assert.AreEqual("Nv :9", basic.LevelText, "sem níveis separados: Nv :N");
            Assert.AreEqual("Passiva", basic.InfoLabel.text, "passiva mostra Passiva no lugar do SP");
            Assert.AreEqual(DisplayStyle.None, basic.LeftArrow.resolvedStyle.display, "sem setas");

            SkillRowView inc = Row(IncAgi);
            Assert.AreEqual("Nv :1", inc.LevelText);
            Assert.AreEqual("Sp : 10", inc.InfoLabel.text, "sem dado de SP no catálogo e escolhido = aprendido: o SP do servidor");

            SkillRowView dec = Row(DecAgi);
            Assert.AreEqual(string.Empty, dec.LevelText, "não aprendida: sem 2ª linha");
            Assert.AreEqual(string.Empty, dec.InfoLabel.text);
            Assert.IsTrue(dec.NameLabel.ClassListContains("skill-row__name--unlearned"), "nome cinza");
        }

        [UnityTest]
        public IEnumerator LevelUp_OnlyOnRaisableRows_AndAClickAddsOnePending()
        {
            yield return OpenAndShowList();

            Assert.AreEqual(DisplayStyle.None, Row(Basic).LevelUp.resolvedStyle.display, "passiva sem Lv UP");
            Assert.AreEqual(DisplayStyle.None, Row(Heal).LevelUp.resolvedStyle.display);
            Assert.AreEqual(DisplayStyle.None, Row(IncAgi).LevelUp.resolvedStyle.display);
            SkillRowView dec = Row(DecAgi);
            Assert.AreEqual(DisplayStyle.Flex, dec.LevelUp.resolvedStyle.display, "só a Raisable (a que o servidor deixa subir) tem Lv UP");
            Assert.IsTrue(dec.ClassListContains("skill-row--blue"), "a linha que sobe é azul, como na grade");

            yield return Click(dec.LevelUp);

            Assert.AreEqual(1, _binder.Model.PendingTotal, "um clique no Lv UP soma um pendente");
            Assert.AreEqual("+1", dec.PendingLabel.text);
            Assert.AreEqual("0(1) / 1", _binder.View.PointsText);
            Assert.IsTrue(_binder.View.ApplyEnabled);
            Assert.AreEqual(DisplayStyle.None, dec.LevelUp.resolvedStyle.display, "sem pontos restantes, nada sobe mais");
            Assert.AreEqual(0, _client.SentCount(0x0112), "nada vai ao servidor antes do Aplicar");
        }

        [UnityTest]
        public IEnumerator Hover_MarksTheRowAndItsPrerequisiteRowsRed_WithTheRequiredLevel()
        {
            yield return OpenAndShowList();

            yield return MoveTo(Row(DecAgi));

            Assert.IsTrue(Row(DecAgi).ClassListContains("skill-row--red"), "a linha sob o mouse");
            Assert.IsTrue(Row(IncAgi).ClassListContains("skill-row--red"), "pré-requisito direto");
            Assert.AreEqual("1", Row(IncAgi).NeedLabel.text, "nível exigido de Aumentar Agilidade");
            Assert.IsTrue(Row(Heal).ClassListContains("skill-row--red"), "pré-requisito do pré-requisito");
            Assert.AreEqual("3", Row(Heal).NeedLabel.text, "nível exigido de Curar");
            Assert.IsFalse(Row(Basic).ClassListContains("skill-row--red"), "o resto fica como estava");
            Assert.AreEqual(DisplayStyle.Flex, _binder.View.Tooltip.resolvedStyle.display, "o tooltip da lista também");

            Move(_mouse.position, ToScreen(new Vector2(880f, 680f)));
            yield return Frames();
            Assert.IsFalse(Row(IncAgi).ClassListContains("skill-row--red"), "sai do hover, sai o vermelho");
            Assert.AreEqual(string.Empty, Row(IncAgi).NeedLabel.text);
        }

        [UnityTest]
        public IEnumerator List_HasNoPortrait_AndTheGridHasItBack()
        {
            OpenBinder();
            _binder.Toggle();
            yield return Frames();
            Image portrait = _binder.View.PortraitImage;
            Assert.AreNotEqual(DisplayStyle.None, portrait.resolvedStyle.display, "na grade o espaço do personagem existe");

            yield return Click(MinimizeButton);
            yield return Frames();
            Assert.AreEqual(DisplayStyle.None, portrait.resolvedStyle.display, "FR-9 (D28): sem personagem na lista");
            Assert.IsNull(portrait.image, "e sem textura ligada");

            yield return Click(MinimizeButton);
            yield return Frames();
            Assert.AreNotEqual(DisplayStyle.None, portrait.resolvedStyle.display, "de volta à grade");
        }

        [UnityTest]
        public IEnumerator List_HasAVisibleScrollBar_DrawnInUss()
        {
            yield return OpenAndShowList();

            ScrollView scroll = _binder.View.ListScroll(SkillTab.First);
            Assert.AreEqual(ScrollViewMode.Vertical, scroll.mode);
            Assert.AreEqual(ScrollerVisibility.AlwaysVisible, scroll.verticalScrollerVisibility, "barra sempre visível");
            Scroller bar = scroll.verticalScroller;
            Assert.AreEqual(DisplayStyle.Flex, bar.resolvedStyle.display);
            Assert.Greater(bar.layout.height, 40f, "a barra tem altura");
            Assert.AreEqual(9f, bar.layout.width, 1f, "9 de largura (2.png)");
            Assert.AreEqual(bar.worldBound.xMax, scroll.worldBound.xMax, 1.5f, "junto da borda direita");
            Assert.AreEqual(4f, _binder.View.Window.worldBound.xMax - scroll.worldBound.xMax, 1f, "a 4 da borda da janela");
            Assert.AreEqual(StyleKeyword.Null, bar.lowButton.style.backgroundImage.keyword, "sem peça do cliente: o USS desenha");
            Assert.IsTrue(bar.ClassListContains("skill-scroller"));
            Assert.AreEqual(new Color32(214, 222, 222, 255), (Color32)bar.resolvedStyle.backgroundColor, "trilho cinza claro");
        }

        // FR-9 (2ª revisão, item d): nada da barra (slider, drag-container, tracker, dragger, botões) passa da borda direita da janela.
        [UnityTest]
        public IEnumerator List_ScrollBarAndItsChildren_StayInsideTheWindow()
        {
            yield return OpenAndShowList();
            yield return Frames(3);

            Scroller bar = _binder.View.ListScroll(SkillTab.First).verticalScroller;
            float limit = _binder.View.Window.worldBound.xMax - 4f + 0.5f;
            var report = new StringBuilder("janela xMax=" + _binder.View.Window.worldBound.xMax);
            bool inside = true;
            void Check(VisualElement e)
            {
                report.Append("\n  ").Append(e.GetType().Name).Append('.').Append(e.name).Append(" [").Append(string.Join(" ", e.GetClasses()))
                    .Append("] xMax=").Append(e.worldBound.xMax).Append(" w=").Append(e.worldBound.width);
                if (e.worldBound.xMax > limit) inside = false;
            }
            Check(bar);
            foreach (VisualElement child in bar.Query<VisualElement>().Build()) Check(child);
            Debug.Log(report.ToString());

            Assert.AreEqual(9f, bar.worldBound.width, 0.5f, "a barra visível tem 9 de largura");
            Assert.IsTrue(inside, "FR-9: a barra e seus filhos ficam dentro da janela (xMax <= borda - 4)\n" + report);
        }

        // PLAN-0019 4.9 (emenda de 2026-12-11): as medidas da captura 1:1 da lista (2.png).
        [UnityTest]
        public IEnumerator List_FollowsTheMeasuresOfTheClientCapture()
        {
            yield return OpenAndShowList();

            Assert.AreEqual(20f, _binder.View.Window.Q("window-title-bar").worldBound.height, 0.5f, "título de 20");
            Assert.AreEqual(32f, _binder.View.Window.Q("window-footer").worldBound.height, 0.5f, "rodapé de 32");
            Assert.AreEqual(55f, _binder.View.ApplyButton.worldBound.width, 0.5f, "Aplicar 55 x 20");
            Assert.AreEqual(60f, _binder.View.ResetButton.worldBound.width, 0.5f, "Resetar 60 x 20");

            SkillRowView first = _binder.View.RowAt(SkillTab.First, 0), second = _binder.View.RowAt(SkillTab.First, 1);
            Assert.AreEqual(32f, second.worldBound.y - first.worldBound.y, 0.5f, "passo de 32 entre linhas");
            // Sem cache de ícones os dois ficam escondidos: mostra-os para medir o que o USS lhes dá.
            first.Icon.style.display = DisplayStyle.Flex;
            first.LevelUp.style.display = DisplayStyle.Flex;
            yield return Frames();
            Assert.AreEqual(24f, first.Icon.layout.width, 0.5f, "ícone 24 x 24");
            Assert.AreEqual(24f, first.Icon.layout.height, 0.5f);
            Assert.AreEqual(26f, first.Icon.worldBound.x - _binder.View.Window.worldBound.x, 0.5f, "ícone a 26 da borda");
            Assert.AreEqual(24f, first.LevelUp.layout.width, 0.5f, "Lv UP 24 x 24");
            Assert.AreEqual(24f, first.LevelUp.layout.height, 0.5f);
            Assert.AreEqual(60f, first.LevelUp.layout.x, 0.5f, "Lv UP a 10 do ícone");
            first.Icon.style.display = DisplayStyle.None;
            first.LevelUp.style.display = DisplayStyle.None;
            Assert.AreEqual(95f, first.NameLabel.layout.x, 0.5f, "nome a 95");
            Assert.AreEqual(11f, first.NameLabel.resolvedStyle.fontSize, 0.1f, "11 px na lista");
            Assert.AreEqual(195f, first.InfoLabel.layout.x, 0.5f, "coluna do Sp a 195, com vão claro");
        }

        [UnityTest]
        public IEnumerator PendingAndFooter_AreTheSameInBothModes_AndResetWorksFromTheList()
        {
            OpenBinder();
            _binder.Toggle();
            yield return Frames();
            _binder.Model.Click(SkillTab.First, IndexIn(_binder.Model, DecAgi));   // o mesmo clique da grade
            yield return Frames();
            Assert.AreEqual("0(1) / 1", _binder.View.PointsText, "na grade");
            Assert.IsTrue(_binder.View.ApplyEnabled);

            yield return Click(MinimizeButton);
            yield return Frames();

            Assert.AreEqual("0(1) / 1", _binder.View.PointsText, "o rodapé não muda com o modo");
            Assert.AreEqual("Pontos de Habilidade: ", _binder.View.PointsLabel);
            Assert.AreEqual(1, _binder.Model.PendingTotal);
            Assert.AreEqual("+1", Row(DecAgi).PendingLabel.text, "o +N está na linha");
            Assert.IsTrue(_binder.View.ApplyEnabled);
            Assert.IsTrue(_binder.View.ResetEnabled);

            yield return Click(_binder.View.ResetButton);
            Assert.AreEqual("1", _binder.View.PointsText, "Resetar na lista remove o pendente");
            Assert.AreEqual(string.Empty, Row(DecAgi).PendingLabel.text);
            Assert.AreEqual(0, _client.SentCount(0x0112), "Resetar não envia");

            yield return Click(Row(DecAgi).LevelUp);
            yield return Click(_binder.View.ApplyButton);
            Assert.AreEqual(1, _client.SentCount(0x0112), "Aplicar na lista gera um só UPGRADE_SKILL");

            yield return Click(MinimizeButton);
            yield return Frames();
            Assert.AreEqual(SkillWindowMode.Grid, _binder.View.Mode);
            Assert.AreEqual("+1", _binder.View.CellAt(SkillTab.First, IndexIn(_binder.Model, DecAgi)).PendingLabel.text, "o pendente aparece na grade");
        }

        [UnityTest]
        public IEnumerator Rows_FollowTheModelOrder_AndClickingAPassiveRowAddsNothing()
        {
            yield return OpenAndShowList();

            SkillWindowModel model = _binder.Model;
            Assert.AreEqual(model.RowCount(SkillTab.First), _binder.View.RowsIn(SkillTab.First));
            for (int i = 0; i < model.RowCount(SkillTab.First); i++)
                Assert.AreEqual(model.Cell(SkillTab.First, model.RowCell(SkillTab.First, i)).SkillId, _binder.View.RowAt(SkillTab.First, i).SkillId, "linha " + i);

            // Clique numa linha que não sobe (a passiva já no máximo e sem o aval do servidor): nada pendente, igual à grade.
            yield return Click(Row(Basic), times: 2);
            Assert.AreEqual(0, model.PendingTotal);
            Assert.AreEqual(0, _client.SentCount(0x0112));
        }
    }
}
