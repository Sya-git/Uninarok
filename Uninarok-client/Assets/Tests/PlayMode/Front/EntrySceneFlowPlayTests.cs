using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Dev;
using Uninarok.UI;
using UnityEngine.UIElements;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Character;
using Uninarok.World.Dev;
using Uninarok.World.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Uninarok.Front.PlayTests
{
    // SPEC-0043 FR-8, FR-10 (PLAN-0043 6): o prefab Entry, o mesmo das cenas Login e Bootstrap, conduzido do login ao mapa
    // pela conexão simulada. Sem servidor: o fluxo e o mundo são ligados pelas costuras que os testes já usam.
    public class EntrySceneFlowPlayTests
    {
        const string EntryPath = "Assets/Prefabs/Entry/Entry.prefab";
        // Sem cena registrada nos Addressables: o mundo avisa, segue sem mapa e termina a carga (sem baixar mapa de verdade).
        const string UnregisteredMap = "entry_flow_test";

        readonly List<Object> _created = new List<Object>();
        FakeNetworkClient _client;
        NetworkFlow _flow;
        GameObject _entry;
        FrontController _front;
        WorldBootstrap _world;
        FakeMusicPlayer _music;
        FakeSoundCentre _sounds;

        const string LoginScenePath = "Assets/Scenes/Login.unity";
        const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";

        // Os testes de abertura de cena carregam a cena inteira: não montam o Entry simulado.
        static bool IsSceneOpenTest => TestContext.CurrentContext.Test.Name.Contains("Scene_Opens");

        [UnitySetUp]
        public IEnumerator SetUpEntry()
        {
            if (IsSceneOpenTest) yield break;
            _client = new FakeNetworkClient();
            _flow = new NetworkFlow(_client, new UnityClock(), new NetworkSettings(),
                new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));

            // O Entry nasce sob um pai inativo: os Awake e Start só rodam depois de ligado o fluxo simulado.
            var holder = new GameObject("Entry Holder");
            holder.SetActive(false);
            _created.Add(holder);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EntryPath);
            Assert.IsNotNull(prefab, "prefab Entry");
            _entry = Object.Instantiate(prefab, holder.transform);
            _created.Add(_entry);

            _front = _entry.GetComponentInChildren<FrontController>(true);
            _world = _entry.GetComponentInChildren<WorldBootstrap>(true);
            Assert.IsNotNull(_front, "FrontController no Entry");
            Assert.IsNotNull(_world, "WorldBootstrap no Entry");

            _music = new FakeMusicPlayer();
            _front.Music = _music;
            _sounds = new FakeSoundCentre();
            _front.Sounds = _sounds;
            _world.Connect(_client, _flow, new UnityClock());
            _front.Connect(_flow, () => _world.MapReady, () => _world.MapLoadProgress);

            // Sai do pai inativo: o Entry fica ativo e a árvore inteira acorda.
            _entry.transform.SetParent(null, false);
            yield return Frames();
        }

        [UnityTearDown]
        public IEnumerator TearDownEntry()
        {
            if (_flow == null)
            {
                // O NetworkClient da cena sobrevive à troca de cena (DontDestroyOnLoad): sai aqui, para não vazar para o próximo teste.
                if (NetworkClient.Instance != null) Object.Destroy(NetworkClient.Instance.gameObject);
                yield return null;
                yield break;
            }
            // O controller sai antes do fluxo: solta os eventos dele.
            for (int i = _created.Count - 1; i >= 0; i--) Object.Destroy(_created[i]);
            _created.Clear();
            yield return null;
            _flow.Dispose();
        }

        // FR-8, FR-10: login, servidor, personagem e mapa; o Front mostra a tela de cada estado e sai quando o mapa fica pronto.
        [UnityTest]
        public IEnumerator Flow_FromEntryPrefab_LoginToMap()
        {
            var screens = new List<FrontScreen>();
            void Expect(FlowState state, FrontScreen screen)
            {
                Assert.AreEqual(state, _flow.State);
                Assert.AreEqual(screen, _front.Current, state.ToString());
                screens.Add(_front.Current);
            }

            Expect(FlowState.Idle, FrontScreen.Login);

            _flow.StartLogin("user", "pass");
            yield return Frames();
            Expect(FlowState.LoggingIn, FrontScreen.Login);

            _client.RaiseConnected();
            _client.Deliver(FrontFlowPlayTests.AcceptLoginWithOneServer());
            yield return Frames();
            Expect(FlowState.ServerSelection, FrontScreen.ServerList);

            _flow.SelectServer(0);
            yield return Frames();
            Expect(FlowState.ConnectingToChar, FrontScreen.ServerList);

            _client.RaiseConnected();
            _client.Deliver(OneCharacter());
            _client.Deliver(FrontFlowPlayTests.PinPassed());
            yield return Frames();
            Expect(FlowState.CharSelection, FrontScreen.Characters);

            Assert.IsTrue(_flow.SelectCharacter(0));
            yield return Frames();
            Expect(FlowState.SelectingCharacter, FrontScreen.Characters);

            _client.Deliver(FrontFlowPlayTests.MapAccepted(UnregisteredMap));
            yield return Frames();
            Expect(FlowState.ConnectingToMap, FrontScreen.Loading);

            _client.RaiseConnected();
            yield return Frames();
            Expect(FlowState.LoadingMap, FrontScreen.Loading);

            // O mundo pede a cena do mapa, termina a carga e avisa o fluxo; a tela de carregamento sai.
            _client.Deliver(FrontFlowPlayTests.AuthenticationAccepted());
            for (int i = 0; i < 1800 && _front.Current != FrontScreen.None; i++) yield return null;
            Assert.IsTrue(_world.MapReady, "mundo com a carga do mapa terminada");
            Expect(FlowState.InGame, FrontScreen.None);

            CollectionAssert.AreEqual(new[]
            {
                FrontScreen.Login, FrontScreen.Login, FrontScreen.ServerList, FrontScreen.ServerList, FrontScreen.Characters,
                FrontScreen.Characters, FrontScreen.Loading, FrontScreen.Loading, FrontScreen.None,
            }, screens);
            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-9: o mesmo fluxo, conduzido pelo driver do auto-login de dev com credenciais vindas do DevCredentialsSource;
        // o estado final é o do teste sem auto-login (InGame, sem tela de entrada, mapa pronto).
        [UnityTest]
        public IEnumerator Flow_FromEntryPrefabPlusDevAutoLogin_ReachesTheSameState()
        {
            using var driver = StartAutoLogin();
            yield return Frames();
            Assert.IsTrue(driver.Driving);
            Assert.AreEqual(FlowState.LoggingIn, _flow.State);
            Assert.AreEqual(FrontScreen.None, _front.Current, "o auto-login conduz: sem telas de entrada");

            yield return DriveServerCharacterAndMap();

            Assert.IsTrue(_world.MapReady, "mundo com a carga do mapa terminada");
            Assert.AreEqual(FlowState.InGame, _flow.State);
            Assert.AreEqual(FrontScreen.None, _front.Current);
            Assert.IsFalse(driver.Driving, "o driver termina no jogo");
            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-11: queda no meio do jogo, com janela e diálogo abertos: o aviso, depois o login, sem janelas, sem unidades
        // da sessão anterior e sem novo auto-login.
        [UnityTest]
        public IEnumerator Disconnect_FromEntryPrefab_ReturnsToLogin_WithoutSessionLeftovers()
        {
            using var driver = StartAutoLogin();
            yield return Frames();
            yield return DriveServerCharacterAndMap();
            Assert.AreEqual(FlowState.InGame, _flow.State);

            UiRoot root = _front.Root;
            var window = new UiWindow("entry-flow-test", "teste", null);
            root.Windows.Add(window, Vector2.zero);
            root.Windows.Open(window);
            root.Dialogs.Message("diálogo da sessão");
            Assert.IsTrue(window.IsOpen);
            int connects = _client.Connects;

            _client.RaiseDisconnected();
            yield return Frames(5);

            Assert.AreEqual(FlowState.Disconnected, _flow.State);
            Assert.AreEqual(FrontScreen.Login, _front.Current);
            // Só o aviso da queda; o diálogo da sessão anterior saiu.
            var dialogs = root.ModalLayer.Query(className: "ui-dialog").ToList();
            Assert.AreEqual(1, dialogs.Count, "avisos abertos");
            Assert.AreEqual(FrontMessages.ForFailure(_flow.Failure.GetValueOrDefault(), _front.Messages),
                dialogs[0].Q<Label>(className: "ui-dialog__text").text);
            Assert.IsFalse(window.IsOpen, "janela da sessão anterior");
            Assert.IsFalse(_world.MapReady, "mapa da sessão anterior");
            Assert.IsNull(_world.Map);
            Assert.IsNull(_world.Session.Model, "unidades da sessão anterior");

            // Nenhum novo login automático, nem depois de mais alguns quadros.
            yield return Frames(10);
            Assert.IsFalse(driver.Driving);
            Assert.AreEqual(connects, _client.Connects, "reconexão");
            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-2, FR-6: a cena Login abre sem erro, mostra o login e não traz nada de dev.
        [UnityTest]
        public IEnumerator LoginScene_OpensWithoutErrors_ShowsLogin()
        {
            yield return LoadScene(LoginScenePath, deactivateAutoLogin: false);

            var front = Object.FindFirstObjectByType<FrontController>(FindObjectsInactive.Include);
            Assert.IsNotNull(front, "FrontController na cena Login");
            Assert.AreEqual(FrontScreen.Login, front.Current);
            Assert.IsNull(Object.FindFirstObjectByType<DevCommandLine>(FindObjectsInactive.Include), "DevCommandLine na Login");
            Assert.IsNull(Object.FindFirstObjectByType<DevAutoLogin>(FindObjectsInactive.Include), "DevAutoLogin na Login");
            LogAssert.NoUnexpectedReceived();
        }

        // FR-1, FR-6, FR-9: a cena Bootstrap abre sem erro, traz as ferramentas de dev e, sem credenciais, para no login.
        // O DevAutoLogin é desativado ao carregar (antes do Start): simula "sem credenciais" sem mexer nas preferências do dono.
        [UnityTest]
        public IEnumerator BootstrapScene_OpensWithoutErrors()
        {
            yield return LoadScene(BootstrapScenePath, deactivateAutoLogin: true);

            var front = Object.FindFirstObjectByType<FrontController>(FindObjectsInactive.Include);
            Assert.IsNotNull(front, "FrontController na cena Bootstrap");
            Assert.IsNotNull(Object.FindFirstObjectByType<DevAutoLogin>(FindObjectsInactive.Include), "DevAutoLogin na Bootstrap");
            Assert.IsNotNull(Object.FindFirstObjectByType<DevCommandLine>(), "DevCommandLine na Bootstrap (portão WorldDevTools)");
            Assert.AreEqual(FrontScreen.Login, front.Current);
            LogAssert.NoUnexpectedReceived();
        }

        static IEnumerator LoadScene(string path, bool deactivateAutoLogin)
        {
            void OnLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
            {
                // O RuntimeInitializeOnLoadMethod (AfterSceneLoad) só roda na primeira cena do Play: aqui ele é chamado à mão,
                // no mesmo ponto (depois dos Awake, antes dos Start), para exercitar o portão do WorldDevTools com a cena real.
                var devTools = System.Type.GetType("Uninarok.World.Dev.WorldDevTools, Uninarok.World.Dev");
                Assert.IsNotNull(devTools, "WorldDevTools");
                devTools.GetMethod("Boot", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);

                if (!deactivateAutoLogin) return;
                foreach (var login in Object.FindObjectsByType<DevAutoLogin>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    login.gameObject.SetActive(false);
            }

            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded;
            try
            {
                var op = EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                    new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                yield return op;
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded;
            }
            yield return Frames(10);
        }

        // Credenciais de teste fictícias, entregues pelo parser do DevCredentialsSource (sem EditorPrefs nem arquivo).
        DevAutoLoginDriver StartAutoLogin()
        {
            var driver = new DevAutoLoginDriver(_flow, new DevAutoLoginSettings { MaxLoginAttempts = 1 },
                () => DevCredentialsSource.Parse("{\"user\":\"conta-teste\",\"password\":\"senha-teste\"}"));
            _front.DevDriving = () => driver.Driving;
            driver.Start();
            return driver;
        }

        // O driver já pediu o login: da conexão com o login até o mapa pronto, sem tocar em servidor nem personagem.
        IEnumerator DriveServerCharacterAndMap()
        {
            _client.RaiseConnected();
            _client.Deliver(FrontFlowPlayTests.AcceptLoginWithOneServer());
            yield return Frames();
            _client.RaiseConnected();
            _client.Deliver(OneCharacter());
            _client.Deliver(FrontFlowPlayTests.PinPassed());
            yield return Frames();
            _client.Deliver(FrontFlowPlayTests.MapAccepted(UnregisteredMap));
            yield return Frames();
            _client.RaiseConnected();
            yield return Frames();
            _client.Deliver(FrontFlowPlayTests.AuthenticationAccepted());
            for (int i = 0; i < 1800 && !(_flow.State == FlowState.InGame && _world.MapReady); i++) yield return null;
            yield return Frames();
        }

        static CharInfo Character(int id, short slot, string name) =>
            new CharInfo { CharId = id, Slot = slot, Name = new FixedString32Bytes(name), Hp = 40, MaxHp = 40 };

        // 23 bytes de cabeçalho e um registro de personagem.
        static CHARACTER_DATA OneCharacter()
        {
            var payload = new byte[23 + CharInfo.WireSize];
            var writer = new PacketWriter(new System.Span<byte>(payload, 23, CharInfo.WireSize));
            Character(901, 0, "Lina").Write(ref writer);
            return new CHARACTER_DATA(payload);
        }

        // Cobre o LateUpdate, onde a tela troca.
        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }
    }
}
