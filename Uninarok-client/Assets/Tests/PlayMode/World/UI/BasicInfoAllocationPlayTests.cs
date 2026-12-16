using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0025 FR-5 e critério de alocação (spec 5; PLAN-0025 5, 6): com a janela de informações básicas parada, compacta ou
    // completa, com o menu aberto ou recolhido e com os avisos acesos ou apagados, o nosso código por frame (Update e LateUpdate
    // do BasicInfoBinder) não aloca. A skin é a real; o trabalho interno do painel do UI Toolkit fica fora do delegado medido.
    [Category("NeedsData")]
    public class BasicInfoAllocationPlayTests : InputTestFixture
    {
        const ushort VarHp = 5, VarMaxHp = 6, VarSp = 7, VarMaxSp = 8, VarStatusPoint = 9, VarBaseLevel = 11, VarSkillPoint = 12,
            VarWeight = 24, VarMaxWeight = 25, VarJobLevel = 55, VarZeny = 20, VarBaseExp = 1, VarNextBaseExp = 22;
        const int NoviceMessage = 861; // msgstringtable: Noviça (masculino)
        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        // As preferências do dono não são tocadas.
        sealed class MemoryBasicInfoPrefs : IBasicInfoPrefs
        {
            public bool Compact { get; set; }
            public bool MenuOpen { get; set; }
        }

        GameObject _go, _binderObject, _inventoryObject;
        UiRoot _root;
        WorldSession _session;
        NetworkFlow _flow;
        FakeNetworkClient _client;
        InputActionAsset _actions;
        BasicInfoSkin _skin;
        BasicInfoBinder _binder;
        readonly List<Object> _created = new List<Object>();

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
            _skin = Load<BasicInfoSkin>("Assets/Data/UI/BasicInfoSkin.asset");
            BuildUi();
            BuildSession();
        }

        [UnityTearDown]
        public IEnumerator TearDownBasicInfoAllocation()
        {
            // Primeiro o binder, que lê a sessão a cada frame.
            if (_binderObject != null) Object.Destroy(_binderObject);
            if (_inventoryObject != null) Object.Destroy(_inventoryObject);
            Object.Destroy(_go);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        // ---- montagem ----

        T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        void BuildUi()
        {
            _go = new GameObject("BasicInfo Allocation UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = Load<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _root.settings = Make<UiSettings>();
            _root.skin = Load<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = Load<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = Load<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = Load<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);
        }

        // A sessão em jogo, com o próprio personagem num mapa.
        void BuildSession()
        {
            _client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _session = new WorldSession(_client, _flow, new ServerClock(clock), Make<WorldSettings>());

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
            _client.ClearRecords();
        }

        static byte[] Character()
        {
            var c = new CharInfo
            {
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = 0, Hair = 5,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

        void StartBinder(bool compact, bool menuOpen)
        {
            var messages = Make<ClientMessageTable>();
            messages.Keys = new string[NoviceMessage + 1];
            messages.Texts = new string[NoviceMessage + 1];
            messages.Texts[NoviceMessage] = "Noviça";

            _actions = Object.Instantiate(Load<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(_actions);
            _actions.FindActionMap("World").Enable();

            // Nunca é ativado: só para o binder consultar IsOpen a cada frame, como no jogo com o inventário fechado.
            _inventoryObject = new GameObject("Inventory Binder");
            _inventoryObject.SetActive(false);

            _binderObject = new GameObject("BasicInfo Binder");
            _binderObject.SetActive(false);
            _binder = _binderObject.AddComponent<BasicInfoBinder>();
            _binder.Root = _root;
            _binder.Style = Load<StyleSheet>("Assets/UI/BasicInfo/BasicInfo.uss");
            _binder.Skin = _skin;
            _binder.WindowTree = Load<VisualTreeAsset>("Assets/UI/BasicInfo/BasicInfo.uxml");
            _binder.Inventory = _inventoryObject.AddComponent<InventoryBinder>();
            _binder.UseSources(_session, _actions.FindAction("World/BasicInfo"), () => true, () => true,
                new MemoryBasicInfoPrefs { Compact = compact, MenuOpen = menuOpen }, messages);
            _binderObject.SetActive(true);
        }

        // ---- pacotes (a carga, sem o id) ----

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        void Param(ushort varId, int value) =>
            _client.Deliver(new PARAMETER_CHANGE(Hex(Le16(varId) + Le((uint)value))));

        void Long(ushort varId, long value) =>
            _client.Deliver(new LONG_PARAMETER_CHANGE(Hex(Le16(varId) + Le((uint)value) + Le((uint)(value >> 32)))));

        // HP baixo e peso vermelho: os estados de cor também ficam na tela durante a medição.
        void Values()
        {
            Param(VarMaxHp, 200);
            Param(VarHp, 40);
            Param(VarMaxSp, 20);
            Param(VarSp, 10);
            Param(VarBaseLevel, 25);
            Param(VarJobLevel, 22);
            Long(VarNextBaseExp, 100);
            Long(VarBaseExp, 5);
            Param(VarMaxWeight, 80000);
            Param(VarWeight, 75000);
            Long(VarZeny, 1234567);
        }

        // Pontos de status e de skill e uma poção que chega com o inventário fechado.
        void LightAlerts()
        {
            Param(VarStatusPoint, 5);
            Param(VarSkillPoint, 3);
            _client.Deliver(new ITEM_PICKUP_ACK(Hex(Le16(2) + Le16(1) + Le(501) + "01" + "00" + new string('0', 32) + Le(0) +
                                                    "00" + "00" + new string('0', 62) + "00" + "0000" + "00" + "00")));
        }

        // ---- medição ----

        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        static Action PerFrame(BasicInfoBinder binder, string method) => (Action)Delegate.CreateDelegate(typeof(Action), binder,
            typeof(BasicInfoBinder).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        VisualElement Named(string name)
        {
            VisualElement element = _root.HudLayer.Q(name);
            Assert.IsNotNull(element, name);
            return element;
        }

        // O que está na tela é o caso pedido, com a skin real: sem isso o zero não provaria nada.
        void AssertOnScreen(bool compact, bool menuOpen, bool alerts)
        {
            VisualElement block = Named("basic-info");
            Assert.IsTrue(IsShown(block) && block.worldBound.width > 0f && block.worldBound.height > 0f, "janela com layout");
            Assert.AreEqual(compact, IsShown(Named("compact")), "forma compacta");
            Assert.AreEqual(!compact, IsShown(Named("full")), "forma completa");
            Assert.AreEqual(menuOpen, IsShown(Named("menu")), "menu");

            Assert.AreEqual("Nv. 25 / Noviça / Nv. 22 / Exp. 5 %", ((Label)Named("compact-line1")).text);
            Assert.AreEqual("40 / 200", ((Label)Named("hp-value")).text);
            Assert.AreSame(compact ? _skin.CompactBackground : _skin.Background,
                Named(compact ? "compact" : "full").resolvedStyle.backgroundImage.sprite, "fundo da skin");

            foreach ((GameMenuButton button, string name) in new[]
                     {
                         (GameMenuButton.Status, "menu-status"), (GameMenuButton.Inventory, "menu-inventory"),
                         (GameMenuButton.Skills, "menu-skills"),
                     })
            {
                BasicInfoSkin.ButtonPieces pieces = _skin.Buttons[(int)button];
                Assert.IsNotNull(pieces.Alert, name + ": skin sem a imagem de aviso");
                Assert.AreSame(alerts ? pieces.Alert : pieces.Normal, Named(name).resolvedStyle.backgroundImage.sprite, name);
            }
        }

        // ---- casos ----

        [UnityTest]
        public IEnumerator StillWindow_AllocatesNothingPerFrame([Values] bool compact, [Values] bool menuOpen, [Values] bool alerts)
        {
            Assert.IsNotNull(_skin, "Data/UI/BasicInfoSkin.asset não foi gerado");
            StartBinder(compact, menuOpen);
            yield return null;
            Values();
            if (alerts) LightAlerts();
            for (int i = 0; i < 3; i++) yield return null;
            AssertOnScreen(compact, menuOpen, alerts);

            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            Action update = PerFrame(_binder, "Update"), late = PerFrame(_binder, "LateUpdate");
            Action tick = () => { update(); late(); };
            for (int f = 0; f < WarmUpFrames; f++) { tick(); yield return null; }

            int allocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(tick)) allocating++;
                yield return null;
            }
            Debug.Log($"[BasicInfo] zero-allocation (compacta {compact}, menu {menuOpen}, avisos {alerts}): " +
                $"{allocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, allocating, $"frames que alocam, de {MeasuredFrames} (FR-5)");
            AssertOnScreen(compact, menuOpen, alerts);
        }
    }
}
