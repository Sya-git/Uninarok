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
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0019 FR-1 a FR-7 (PLAN-0019 4.5, 6): a janela de skills em grade num painel de verdade, com o mouse do Input System,
    // a sessão simulada (sem servidor) e o catálogo montado à mão. O binder e o Alt+S são da T4.5.
    public class SkillWindowPlayTests : InputTestFixture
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

        // ids reais do cliente: Heal 28, Increase AGI 29, Decrease AGI 30, Basic Skill 1
        const int Basic = 1, Heal = 28, IncAgi = 29, DecAgi = 30, Acolyte = 4, Novice = 0;
        const string LongName = "Diminuir Agilidade com um nome comprido demais para a célula";

        GameObject _go;
        PanelSettings _panelSettings;
        VisualElement _layer;
        UiWindowManager _manager;
        Mouse _mouse;
        Keyboard _keyboard;
        bool _hotkeysAllowed = true;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSettings _worldSettings;
        SkillSettings _skillSettings;
        WorldSession _session;
        SkillDatabase _db;
        SkillWindowModel _model;
        SkillWindowView _view;
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _go = new GameObject("Skill Window UI");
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

        SkillDatabase BuildDb()
        {
            // id, máximo, pré-requisitos
            var defs = new (int Id, int Max, (int, int)[] Needs)[]
            {
                (Basic, 9, null), (Heal, 10, null), (IncAgi, 10, new[] { (Heal, 3) }), (DecAgi, 10, new[] { (IncAgi, 1) }),
            };
            var skills = new List<SkillRecord>();
            var needs = new List<SkillPrerequisite>();
            foreach (var d in defs)
            {
                var r = new SkillRecord
                {
                    Id = d.Id, IdName = "SK_" + d.Id, Names = new[] { "n" + d.Id, "n" + d.Id, "n" + d.Id, "n" + d.Id },
                    MaxLevel = (byte)d.Max, FirstNeed = needs.Count, NeedCount = d.Needs?.Length ?? 0,
                };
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
                    c.SkillSlotsByJob = new[] { 0, 1, 2, 3 }; c.Prerequisites = needs.ToArray(); c.SpAmounts = new int[0];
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

        static SKILL_LIST List(params (int Id, int Level, bool Up)[] skills)
        {
            var b = new StringBuilder();
            foreach (var s in skills)
                b.Append(Le16(s.Id)).Append(Le(4u)).Append(Le16(s.Level)).Append(Le16(10)).Append(Le16(9)).Append('0', 48).Append(s.Up ? "01" : "00");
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

        // Um acólito com 1 ponto: Curar 10, Aumentar Agilidade 1 e Diminuir Agilidade pronta para subir (a captura do noviço do PLAN-0019).
        void OpenWindow(int points = 1, Func<int, string> names = null)
        {
            BuildSession(points);
            _model = new SkillWindowModel(new MemoryLevelStore());
            _model.Sync(_session, _db, _clock.Now);

            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            var skillSkin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            names ??= id => id == DecAgi ? LongName : "Skill " + id;
            _view = new SkillWindowView(skin, skillSkin, style,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml"),
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml"),
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml"), null, names);
            _view.Bind(_model);
            _manager.Add(_view.Window, new Vector2(40f, 20f));
            _manager.Open(_view.Window);
            _view.ShowTab(_model.CurrentClassTab);
        }

        // A sessão simulada, sem janela: o SkillWindowBinder monta a dele.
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
            _client.Deliver(List((Basic, 9, false), (Heal, 10, false), (IncAgi, 1, false), (DecAgi, 0, true)));
            _client.ClearRecords();
        }

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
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

        SkillCellView Cell(int skillId)
        {
            for (int i = 0; i < _model.CellCount(SkillTab.First); i++)
                if (_model.Cell(SkillTab.First, i).SkillId == skillId) return _view.CellAt(SkillTab.First, i);
            Assert.Fail("sem a célula da skill " + skillId);
            return null;
        }

        // ---- casos ----

        [UnityTest]
        public IEnumerator Tabs_Acolyte_ShowsFirstAndEtcOnly_AndOpensOnTheClassTab()
        {
            OpenWindow();
            yield return Frames();

            Assert.AreEqual(DisplayStyle.Flex, _view.TabHeader(SkillTab.First).style.display.value, "1a");
            Assert.AreEqual(DisplayStyle.None, _view.TabHeader(SkillTab.Second).style.display.value, "2a some: acólito só tem 1ª classe");
            Assert.AreEqual(DisplayStyle.Flex, _view.TabHeader(SkillTab.Etc).style.display.value, "Etc");
            Assert.AreEqual(SkillTab.First, _view.ActiveTab);
            Assert.AreEqual(SkillWindowModel.Columns * 6, _view.CellsIn(SkillTab.First), "7 colunas, 6 linhas");
        }

        [UnityTest]
        public IEnumerator Cell_LongName_IsCutToTheCellWidthWithEllipsis()
        {
            OpenWindow();
            yield return Frames();

            Label name = Cell(DecAgi).NameLabel;
            Assert.AreEqual(LongName, name.text);
            Assert.LessOrEqual(name.layout.width, 48.5f, "do tamanho do nome na célula (48 de 68)");
            Vector2 text = name.MeasureTextSize(name.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            Assert.Greater(text.x, name.layout.width, "o texto é mais largo que o espaço: o USS o corta com reticências");
            Assert.AreEqual(Overflow.Hidden, name.resolvedStyle.overflow);
        }

        // PLAN-0019 4.5 (emenda de 2026-12-11): as medidas da captura 1:1 da grade (3.png).
        // T7.1 (2ª revisão visual): moldura contínua. Raiz transparente com a skin; bordas laterais de 3 px cinza/branco/cinza no corpo.
        [UnityTest]
        public IEnumerator Window_WithSkin_HasTransparentRootAndThreePixelSideBorders()
        {
            OpenWindow(points: 1);
            yield return Frames();

            Assert.IsTrue(_view.Window.ClassListContains("ui-window--skinned"));
            Assert.AreEqual(0f, _view.Window.resolvedStyle.backgroundColor.a, 0.001f, "raiz transparente: os cantos das pontas não mostram branco");

            foreach (VisualElement border in new[] { _view.LeftBorder, _view.RightBorder })
            {
                Assert.AreEqual(3f, border.worldBound.width, 0.5f, "borda lateral de 3 px");
                Assert.AreEqual(PickingMode.Ignore, border.pickingMode);
                Assert.AreEqual(194f / 255f, border.resolvedStyle.borderLeftColor.r, 0.01f, "cinza rgb(194)");
                Assert.AreEqual(1f, border.resolvedStyle.backgroundColor.r, 0.01f, "branco no meio");
            }
            Rect content = _view.Window.Content.worldBound;
            Assert.AreEqual(content.xMin, _view.LeftBorder.worldBound.xMin, 0.5f);
            Assert.AreEqual(content.xMax, _view.RightBorder.worldBound.xMax, 0.5f);
            Assert.AreEqual(content.height, _view.LeftBorder.worldBound.height, 0.5f, "a altura toda do corpo");
        }

        [UnityTest]
        public IEnumerator Window_FollowsTheMeasuresOfTheClientCapture()
        {
            OpenWindow(points: 1);
            yield return Frames();

            Rect window = _view.Window.worldBound;
            Assert.AreEqual(542f, window.width, 1f, "grade: quadro de 542 (a captura de 561 inclui as abas e a margem)");
            Assert.AreEqual(400f, window.height, 1f, "20 de título + 348 de conteúdo + 32 de rodapé");
            Assert.AreEqual(20f, _view.Window.Q("window-title-bar").worldBound.height, 0.5f, "título de 20");
            Assert.AreEqual(32f, _view.Window.Q("window-footer").worldBound.height, 0.5f, "rodapé de 32");

            Assert.AreEqual("Pontos de Habilidade: ", _view.PointsLabel, "H maiúsculo, espaço rígido depois dos dois-pontos (T7.1)");
            Assert.AreEqual(55f, _view.ApplyButton.worldBound.width, 0.5f, "Aplicar 55 x 20");
            Assert.AreEqual(20f, _view.ApplyButton.worldBound.height, 0.5f);
            Assert.AreEqual(60f, _view.ResetButton.worldBound.width, 0.5f, "Resetar 60 x 20");
            Assert.AreEqual(4f, _view.ResetButton.worldBound.xMin - _view.ApplyButton.worldBound.xMax, 0.5f, "vão de 4");
            Assert.AreEqual(13f, window.xMax - _view.ResetButton.worldBound.xMax, 0.5f, "13 da borda direita");

            Assert.AreEqual(68f, _view.CellAt(SkillTab.First, 1).worldBound.x - _view.CellAt(SkillTab.First, 0).worldBound.x, 0.5f, "passo de 68 entre colunas");
            Assert.AreEqual(56f, _view.CellAt(SkillTab.First, SkillWindowModel.Columns).worldBound.y - _view.CellAt(SkillTab.First, 0).worldBound.y, 0.5f, "passo de 56 entre linhas");
            Assert.AreEqual(17f, _view.TabHeader(SkillTab.First).worldBound.width, 0.5f, "abas de 17 de largura");
            Assert.AreEqual(54f, _view.TabHeader(SkillTab.First).worldBound.height, 0.5f, "e 54 de altura");
        }

        // O corte (overflow hidden de um ancestral) aparece no worldClip interno; lido por reflexão, só no teste.
        static Rect WorldClip(VisualElement e)
        {
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            return (Rect)typeof(VisualElement).GetProperty("worldClip", all).GetValue(e);
        }

        [UnityTest]
        public IEnumerator TabHeaders_SitOutsideTheLeftEdge_AndNoAncestorClipsThem()
        {
            OpenWindow(points: 1);
            yield return Frames();

            Rect window = _view.Window.worldBound;
            int measured = 0;
            foreach (SkillTab tab in new[] { SkillTab.First, SkillTab.Second, SkillTab.Etc })
            {
                VisualElement header = _view.TabHeader(tab);
                if (header.resolvedStyle.display == DisplayStyle.None) continue;   // a classe da fixture (Acolyte) não tem a aba 2a
                measured++;
                Rect box = header.worldBound;
                Assert.AreEqual(window.xMin - 17f, box.xMin, 0.5f, $"aba {tab}: 17 px à esquerda da janela");
                Assert.AreEqual(17f, box.width, 0.5f, $"aba {tab}: 17 de largura");
                Assert.Less(box.xMax, window.xMin + 1.5f, $"aba {tab}: toda fora da borda esquerda");
                for (VisualElement a = header; a != null; a = a.parent)
                {
                    Rect clip = WorldClip(a);
                    Assert.IsTrue(clip.xMin <= box.xMin + 0.5f && clip.xMax >= box.xMax - 0.5f && clip.yMin <= box.yMin + 0.5f && clip.yMax >= box.yMax - 0.5f,
                        $"aba {tab}: o clip de '{a.name}' ({a.GetType().Name}) {clip} corta a aba {box}");
                }
            }
            Assert.GreaterOrEqual(measured, 2, "ao menos 1a e Etc visíveis");
            Assert.AreEqual(window.yMin + 6f, _view.TabHeader(SkillTab.First).worldBound.yMin, 1f, "primeira aba 6 px abaixo do topo");
            Assert.AreSame(_view.Window, _view.TabHeaders.parent, "contêiner dos cabeçalhos direto na janela");
        }

        [UnityTest]
        public IEnumerator Cell_LevelText_IsNotBold_DarkGray_AndOnlyTheLowerChosenIsPinkAndBold()
        {
            OpenWindow(points: 1);
            yield return Frames();

            SkillCellView cell = Cell(Heal);
            Label learned = cell.LearnedLabel;
            Assert.AreEqual("10", learned.text);
            Assert.AreEqual(FontStyle.Normal, learned.resolvedStyle.unityFontStyleAndWeight, "nível sem negrito (D39)");
            Assert.AreEqual(new Color32(85, 85, 85, 255), (Color32)learned.resolvedStyle.color, "cinza escuro");
            Assert.AreEqual(10f, learned.resolvedStyle.fontSize, 0.1f, "10 px na grade");
            Assert.AreEqual(10f, cell.NameLabel.resolvedStyle.fontSize, 0.1f);

            var probe = new Label("1");
            probe.AddToClassList("skill-cell__level");
            probe.AddToClassList("skill-cell__chosen--lower");
            cell.Add(probe);
            yield return Frames();
            Assert.AreEqual(new Color32(255, 60, 128, 255), (Color32)probe.resolvedStyle.color, "rosa só no escolhido menor");
            Assert.AreEqual(FontStyle.Bold, probe.resolvedStyle.unityFontStyleAndWeight, "o negrito vale só aí");
            probe.RemoveFromHierarchy();
        }

        [UnityTest]
        public IEnumerator Footer_WithoutPending_ShowsTheServerPoints()
        {
            OpenWindow(points: 1);
            yield return Frames();

            Assert.AreEqual("Pontos de Habilidade: ", _view.PointsLabel);
            Assert.AreEqual("1", _view.PointsText);
            Assert.IsFalse(_view.ApplyEnabled, "Aplicar desabilitado sem pendentes");
            Assert.IsFalse(_view.ResetEnabled, "Resetar desabilitado sem pendentes");
        }

        [UnityTest]
        public IEnumerator Click_OnRaisableSkill_AddsPending_AndFooterShowsRemainingPendingTotal()
        {
            OpenWindow(points: 1);
            yield return Frames();
            Assert.AreEqual(SkillCellLook.Blue, _model.Cell(SkillTab.First, IndexOf(DecAgi)).Look, "com 1 ponto, a skill que sobe é azul");

            yield return Click(Cell(DecAgi));

            Assert.AreEqual("+1", Cell(DecAgi).PendingLabel.text);
            Assert.AreEqual("0(1) / 1", _view.PointsText);
            Assert.IsTrue(_view.ApplyEnabled);
            Assert.IsTrue(_view.ResetEnabled);
            Assert.AreEqual(0, _client.SentCount(0x0112), "nada vai ao servidor antes do Aplicar");
        }

        [UnityTest]
        public IEnumerator Apply_SendsOneRequest_AndReset_DropsPendingWithoutSending()
        {
            OpenWindow(points: 1);
            yield return Frames();
            yield return Click(Cell(DecAgi));

            yield return Click(_view.ResetButton);
            Assert.AreEqual("1", _view.PointsText, "Resetar remove o pendente");
            Assert.AreEqual(string.Empty, Cell(DecAgi).PendingLabel.text);
            Assert.AreEqual(0, _client.SentCount(0x0112), "Resetar não envia");
            Assert.IsFalse(_view.ResetEnabled);

            yield return Click(Cell(DecAgi));
            yield return Click(_view.ApplyButton);
            Assert.AreEqual(1, _client.SentCount(0x0112), "Aplicar gera um só UPGRADE_SKILL");
        }

        [UnityTest]
        public IEnumerator Hover_ShowsTheFullNameInOneTooltipLabel_AndHidesOnLeave()
        {
            OpenWindow(points: 1);
            yield return Frames();
            Assert.AreEqual(DisplayStyle.None, _view.Tooltip.resolvedStyle.display, "escondido sem hover");

            yield return MoveTo(Cell(DecAgi));

            Assert.AreEqual(DisplayStyle.Flex, _view.Tooltip.resolvedStyle.display);
            Assert.AreEqual(LongName, _view.Tooltip.text, "o nome completo, sem corte");
            Assert.AreEqual(PickingMode.Ignore, _view.Tooltip.pickingMode);
            Assert.AreEqual(1, _view.Window.Query<Label>("skill-tooltip").ToList().Count, "um só Label de tooltip");
            Assert.AreEqual(SkillCellLook.Red, _model.Cell(SkillTab.First, IndexOf(DecAgi)).Look, "o hover pinta a skill de vermelho (FR-6)");

            Move(_mouse.position, ToScreen(new Vector2(880f, 680f)));
            yield return Frames();
            Assert.AreEqual(DisplayStyle.None, _view.Tooltip.resolvedStyle.display, "some quando o mouse sai");
        }

        int IndexOf(int skillId)
        {
            for (int i = 0; i < _model.CellCount(SkillTab.First); i++)
                if (_model.Cell(SkillTab.First, i).SkillId == skillId) return i;
            return -1;
        }

        // ---- da T4.5: o binder e o Alt+S ----

        SkillWindowBinder MakeBinder(SkillWindowPortrait portrait = null)
        {
            var actions = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(actions);
            actions.FindActionMap("World").Enable();
            BuildSession(points: 1);
            if (portrait != null)
            {
                var look = new EntityLook { Job = (short)PlayerJob.JOB_ACOLYTE, HairStyle = 2 };
                _session.Model.Upsert(_session.Model.OwnId, EntityKind.Player, in look, 150, 10, 10, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            }

            var go = new GameObject("Skill Window Binder");
            _created.Add(go);
            go.SetActive(false);
            var binder = go.AddComponent<SkillWindowBinder>();
            binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml");
            binder.CellTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml");
            binder.RowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml");
            binder.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionWindow.uxml");
            binder.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionLine.uxml");
            binder.CastTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastWindow.uxml");
            binder.CastRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastRow.uxml");
            binder.SkillSkin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            binder.UseSources(_session, _db, _clock, _manager, AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset"),
                actions.FindAction("World/SkillWindow"), () => _hotkeysAllowed, new MemoryLevelStore());
            if (portrait != null) binder.UsePortrait(portrait);
            go.SetActive(true);
            return binder;
        }

        // Aperta Alt+S (ou só a tecla pedida) por um quadro e solta.
        IEnumerator Chord(bool alt)
        {
            // O binder lê o teclado (KeyBindings): no InputTestFixture só há quadro de input quando o teste pede (mesmo passo de
            // ConsumerKeyTests.Tap), e o aperto é visto pelo Update do binder do quadro seguinte.
            if (alt)
            {
                Press(_keyboard.leftAltKey);
                InputSystem.Update();
                yield return null;
            }
            Press(_keyboard.sKey);
            yield return null;
            InputSystem.Update();
            yield return null;
            Release(_keyboard.sKey);
            InputSystem.Update();
            yield return null;
            if (alt) Release(_keyboard.leftAltKey);
            InputSystem.Update();
            yield return Frames(2);
        }

        static int IndexIn(SkillWindowModel model, int skillId)
        {
            for (int i = 0; i < model.CellCount(SkillTab.First); i++)
                if (model.Cell(SkillTab.First, i).SkillId == skillId) return i;
            return -1;
        }

        [UnityTest]
        public IEnumerator AltS_OpensAndCloses_SAloneDoesNot_AndIsIgnoredWhenHotkeysAreNotAllowed()
        {
            var binder = MakeBinder();
            yield return Frames();

            yield return Chord(alt: false);
            Assert.IsFalse(binder.IsOpen, "S sozinho não abre (FR-1)");

            _hotkeysAllowed = false;
            yield return Chord(alt: true);
            Assert.IsFalse(binder.IsOpen, "com HotkeysAllowed falso o Alt+S é ignorado");

            _hotkeysAllowed = true;
            yield return Chord(alt: true);
            Assert.IsTrue(binder.IsOpen, "Alt+S abre");
            Assert.IsTrue(binder.View.Window.IsOpen);
            Assert.AreEqual(binder.Model.CurrentClassTab, binder.View.ActiveTab, "abre na aba da classe");
            Assert.AreEqual("1", binder.View.PointsText, "o Refresh do binder já desenhou os pontos");

            yield return Chord(alt: true);
            Assert.IsFalse(binder.IsOpen, "Alt+S fecha");
        }

        [UnityTest]
        public IEnumerator CloseAll_ClosesTheWindow_AndDropsPending()
        {
            var binder = MakeBinder();
            binder.Toggle();
            yield return Frames();
            Assert.IsTrue(binder.IsOpen);

            binder.Model.Click(SkillTab.First, IndexIn(binder.Model, DecAgi));
            yield return Frames();
            Assert.AreEqual(1, binder.Model.PendingTotal);
            Assert.AreEqual("0(1) / 1", binder.View.PointsText, "o LateUpdate redesenha o pendente");

            _manager.CloseAll();
            yield return Frames();

            Assert.IsFalse(binder.IsOpen, "o CloseAll fecha a janela");
            Assert.AreEqual(0, binder.Model.PendingTotal, "FR-3: fechar descarta os pendentes");
            Assert.AreEqual(0, _client.SentCount(0x0112), "nada vai ao servidor");
        }

        [UnityTest]
        public IEnumerator CloseWithPending_SendsNothing_AndReopensWithoutThem()
        {
            var binder = MakeBinder();
            yield return Chord(alt: true);
            Assert.IsTrue(binder.IsOpen);
            binder.Model.Click(SkillTab.First, IndexIn(binder.Model, DecAgi));
            Assert.AreEqual(1, binder.Model.PendingTotal);

            yield return Chord(alt: true);
            Assert.IsFalse(binder.IsOpen);
            Assert.AreEqual(0, _client.SentCount(0x0112), "fechar com pendentes não envia nada");
            Assert.AreEqual(0, binder.Model.PendingTotal);

            yield return Chord(alt: true);
            Assert.IsTrue(binder.IsOpen, "reabre");
            Assert.AreEqual(0, binder.Model.PendingTotal, "sem pendentes");
            Assert.AreEqual("1", binder.View.PointsText);
            Assert.AreEqual(string.Empty, binder.View.CellAt(SkillTab.First, IndexIn(binder.Model, DecAgi)).PendingLabel.text);
        }

        // Mede por tempo real (o binder anda o portrait com unscaledDeltaTime).
        IEnumerator RealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        // FR-8 (emenda 2026-12-11): o /doridori do personagem é um só ciclo (esquerda, direita, reta) quando o mouse passa de nenhuma
        // skill para uma skill; com o mouse parado na skill não há giro depois de 1 s; de skill para skill não gira.
        [UnityTest]
        [Category("NeedsData")]
        public IEnumerator Portrait_TurnsOnceFromNoSkillToASkill_RestsStill_AndSkillToSkillDoesNotTurn()
        {
            AssetDatabaseUnitAssetSource source = AssetDatabaseUnitAssetSource.Create();
            if (source == null || source.Tables == null) Assert.Ignore("o catálogo e as tabelas de composição não estão importados");
            int layer = LayerMask.NameToLayer("UiPortrait");
            Assert.GreaterOrEqual(layer, 0, "a camada UiPortrait");
            var portrait = new SkillWindowPortrait(new UnitLoader(source), null, layer);
            try
            {
                var binder = MakeBinder(portrait);
                binder.Toggle();
                yield return Frames();
                for (int i = 0; i < 180 && !portrait.View.Loaded; i++) yield return null;
                Assert.IsTrue(portrait.View.Loaded, "a aparência do personagem carregou");
                yield return Frames();
                Assert.AreEqual(0, portrait.DoridoriCalls, "abrir não gira");

                SkillCellView heal = binder.View.CellAt(SkillTab.First, IndexIn(binder.Model, Heal));
                int enters = 0, leaves = 0;
                heal.RegisterCallback<PointerEnterEvent>(_ => enters++);
                heal.RegisterCallback<PointerLeaveEvent>(_ => leaves++);

                // Nenhuma skill -> Curar, e o mouse fica parado nela por 3 s.
                int hover0 = binder.Model.HoverChanges;
                yield return MoveTo(heal);
                int turnsAfterMove = portrait.DoridoriCalls;
                int notStraightLate = 0, frames = 0;
                float start = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - start < 3f)
                {
                    if (Time.realtimeSinceStartup - start > 1f)
                    {
                        frames++;
                        if (portrait.View.HeadFacing != HeadFacing.Straight) notStraightLate++;
                    }
                    yield return null;
                }
                Debug.Log("[Portrait hover] mouse parado 3 s: HoverChanges+" + (binder.Model.HoverChanges - hover0) + " Doridori()=" + portrait.DoridoriCalls
                    + " enters=" + enters + " leaves=" + leaves + " quadros girando depois de 1 s=" + notStraightLate + "/" + frames);
                Assert.AreEqual(1, binder.Model.HoverChanges - hover0, "nenhuma -> skill conta uma vez");
                Assert.AreEqual(1, portrait.DoridoriCalls, "um só doridori, sem repetir com o mouse parado");
                Assert.AreEqual(1, turnsAfterMove);
                Assert.AreEqual(0, notStraightLate, "depois de 1 s a cabeça está reta");

                // Skill -> outra skill: não gira.
                int hover1 = binder.Model.HoverChanges;
                Move(_mouse.position, ToScreen(binder.View.CellAt(SkillTab.First, IndexIn(binder.Model, IncAgi)).worldBound.center));   // direto, sem passar por fora de skill
                yield return Frames();
                yield return RealSeconds(0.5f);
                Assert.AreEqual(hover1, binder.Model.HoverChanges, "de skill para skill não conta");
                Assert.AreEqual(1, portrait.DoridoriCalls, "de skill para skill não gira");

                // Sai da janela e volta a uma skill: gira de novo, uma vez.
                Move(_mouse.position, ToScreen(new Vector2(880f, 680f)));
                yield return Frames();
                yield return MoveTo(heal);
                yield return RealSeconds(1.5f);
                Assert.AreEqual(2, portrait.DoridoriCalls, "de nenhuma para uma skill gira de novo, uma vez");
                Assert.AreEqual(HeadFacing.Straight, portrait.View.HeadFacing);
            }
            finally
            {
                portrait.Dispose();
            }
        }
    }
}
