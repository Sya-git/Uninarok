using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Uninarok.Networking.Client;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Character;
using Uninarok.Networking.Packets.In.Login;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Uninarok.Front.PlayTests
{
    // SPEC-0023 FR-1, FR-6; PLAN-0023 4.8 e 6. O FrontController sobre um NetworkFlow real, com a conexão simulada. Os
    // pacotes do servidor são montados aqui pelos layouts do fonte do Hercules.
    public class FrontFlowPlayTests
    {
        const int AccountId = 2000001;

        readonly List<Object> _created = new List<Object>();
        FakeNetworkClient _client;
        NetworkFlow _flow;
        UiRoot _root;
        FrontController _front;
        bool _mapReady;

        [UnitySetUp]
        public IEnumerator SetUpFront()
        {
            _mapReady = false;
            _client = new FakeNetworkClient();
            _flow = new NetworkFlow(_client, new UnityClock(), new NetworkSettings(),
                new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));

            var settings = ScriptableObject.CreateInstance<UiSettings>();
            _created.Add(settings);
            GameObject rootObject = NewInactive("UI Root");
            var document = rootObject.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = rootObject.AddComponent<UiRoot>();
            _root.settings = settings;
            rootObject.SetActive(true);

            GameObject frontObject = NewInactive("Front");
            _front = frontObject.AddComponent<FrontController>();
            _front.Root = _root;
            _front.Skin = AssetDatabase.LoadAssetAtPath<FrontSkin>("Assets/Data/UI/FrontSkin.asset");
            _front.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Front/Front.uss");
            _front.Connect(_flow, () => _mapReady);
            frontObject.SetActive(true);
            yield return Frames();
        }

        [UnityTearDown]
        public IEnumerator TearDownFront()
        {
            // O controller sai antes: solta os eventos do fluxo.
            for (int i = _created.Count - 1; i >= 0; i--) Object.Destroy(_created[i]);
            _created.Clear();
            yield return null;
            _flow.Dispose();
        }

        [UnityTest]
        public IEnumerator ScreensFollowFlowState()
        {
            AssertScreen(FlowState.Idle, FrontScreen.Login);

            _flow.StartLogin("user", "pass");
            yield return Frames();
            AssertScreen(FlowState.LoggingIn, FrontScreen.Login);

            _client.RaiseConnected();
            _client.Deliver(AcceptLoginWithOneServer());
            yield return Frames();
            AssertScreen(FlowState.ServerSelection, FrontScreen.ServerList);

            _flow.SelectServer(0);
            yield return Frames();
            AssertScreen(FlowState.ConnectingToChar, FrontScreen.ServerList);

            _client.RaiseConnected();
            _client.Deliver(EmptyCharacterList());
            _client.Deliver(PinPassed());
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);

            Assert.IsTrue(_flow.CreateCharacter(new CharacterDraft(new FixedString32Bytes("Hero"), 0, 0, 1, 0,
                AccountSex.SEX_MALE)));
            yield return Frames();
            AssertScreen(FlowState.CreatingCharacter, FrontScreen.Characters);

            _client.Deliver(new CHARACTER_CREATION_FAILED(new byte[] { 0x00 }));
            Assert.IsTrue(_flow.SelectCharacter(0));
            yield return Frames();
            AssertScreen(FlowState.SelectingCharacter, FrontScreen.Characters);

            _client.Deliver(MapAccepted());
            yield return Frames();
            AssertScreen(FlowState.ConnectingToMap, FrontScreen.Loading);

            _client.RaiseConnected();
            yield return Frames();
            AssertScreen(FlowState.LoadingMap, FrontScreen.Loading);

            _client.Deliver(AuthenticationAccepted());
            _flow.MapLoaded();
            yield return Frames();
            AssertScreen(FlowState.InGame, FrontScreen.Loading);

            // O mapa fica pronto sem o estado do fluxo mudar.
            _mapReady = true;
            yield return Frames();
            AssertScreen(FlowState.InGame, FrontScreen.None);

            _mapReady = false;
            _client.RaiseDisconnected();
            yield return Frames();
            AssertScreen(FlowState.Disconnected, FrontScreen.Login);

            _flow.Reset();
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected();
            _client.Deliver(new LOGIN_REFUSAL(new byte[21]));
            yield return Frames();
            AssertScreen(FlowState.Failed, FrontScreen.Login);

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // A tela escolhida e o que está de fato visível na ModalLayer.
        void AssertScreen(FlowState state, FrontScreen screen)
        {
            Assert.AreEqual(state, _flow.State);
            Assert.AreEqual(screen, _front.Current, state.ToString());

            VisualElement front = _root.ModalLayer[0];
            Assert.AreEqual("front", front.name);
            Assert.AreEqual(screen != FrontScreen.None, Shown(front), "raiz do Front em " + state);
            Assert.AreEqual(screen == FrontScreen.Login, Shown(front.Q("front-login")), "tela de login em " + state);
            if (screen != FrontScreen.Login) return;

            // O aviso de espera só aparece enquanto o login está em curso.
            Assert.AreEqual(state == FlowState.LoggingIn,
                front.Q("waiting").resolvedStyle.visibility == Visibility.Visible, "aviso de espera em " + state);
        }

        static bool Shown(VisualElement element) => element.resolvedStyle.display == DisplayStyle.Flex;

        GameObject NewInactive(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _created.Add(go);
            return go;
        }

        // Cobre o LateUpdate, onde a tela troca, e a atualização do estilo no painel.
        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Um servidor, 127.0.0.1:6121, depois dos 60 bytes fixos.
        static ACCEPT_LOGIN AcceptLoginWithOneServer()
        {
            const int FixedBytes = 60;
            var payload = new byte[FixedBytes + ServerEndpoint.WireSize];
            BitConverter.GetBytes(AccountId).CopyTo(payload, 4);
            new byte[] { 127, 0, 0, 1 }.CopyTo(payload, FixedBytes);
            BitConverter.GetBytes((ushort)6121).CopyTo(payload, FixedBytes + 4);
            return new ACCEPT_LOGIN(payload);
        }

        // Só o cabeçalho, sem personagens.
        static CHARACTER_DATA EmptyCharacterList() => new CHARACTER_DATA(new byte[23]);

        // Estado 0: PIN aceito, comandos da seleção liberados.
        static PINCODE_LOGINSTATE PinPassed()
        {
            var payload = new byte[10];
            BitConverter.GetBytes(AccountId).CopyTo(payload, 4);
            return new PINCODE_LOGINSTATE(payload);
        }

        static MAP_ENTER_REQUEST_ACCEPTED MapAccepted()
        {
            var payload = new byte[MAP_ENTER_REQUEST_ACCEPTED.Size - 2];
            System.Text.Encoding.ASCII.GetBytes("prontera").CopyTo(payload, 4);
            new byte[] { 127, 0, 0, 1 }.CopyTo(payload, 20);
            BitConverter.GetBytes((ushort)5121).CopyTo(payload, 24);
            return new MAP_ENTER_REQUEST_ACCEPTED(payload);
        }

        static AUTHENTICATION_ACCEPTED AuthenticationAccepted()
            => new AUTHENTICATION_ACCEPTED(new byte[] { 0x04, 0x03, 0x02, 0x01, 0x25, 0x8C, 0x84, 0x05, 0x05, 0x00, 0x00 });
    }
}
