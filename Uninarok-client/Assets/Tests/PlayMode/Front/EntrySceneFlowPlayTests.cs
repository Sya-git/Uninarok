using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Character;
using Uninarok.World.View;
using UnityEditor;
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

        [UnitySetUp]
        public IEnumerator SetUpEntry()
        {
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
