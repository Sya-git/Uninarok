using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Dev;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Character;
using Uninarok.Networking.Packets.In.Login;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using Uninarok.Units;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Uninarok.Front.PlayTests
{
    // SPEC-0023 FR-1, FR-3, FR-4, FR-6, FR-7, FR-8, FR-9, FR-10, FR-11, FR-12, FR-13, FR-14, FR-15, FR-16, FR-17, FR-18, FR-19, FR-20, FR-21; PLAN-0023 4.8, 4.9 e 6. O FrontController sobre um NetworkFlow real, com a conexão simulada. Os
    // pacotes do servidor são montados aqui pelos layouts do fonte do Hercules.
    public class FrontFlowPlayTests
    {
        const int AccountId = 2000001;
        // Ids 3 (conexão perdida) e 7 (senha errada) da msgstringtable.
        const string LostText = "conexão perdida (tabela)";
        const string WrongPasswordText = "senha errada (tabela)";
        const string KnightText = "cavaleira (tabela)";   // id 881: Knight feminino

        readonly List<Object> _created = new List<Object>();
        FakeNetworkClient _client;
        NetworkFlow _flow;
        UiRoot _root;
        FrontController _front;
        bool _mapReady;
        float _mapProgress;
        FakeMusicPlayer _music;
        FakeSoundCentre _sounds;
        SoundCue _click;
        int _savedLastCharacter;   // a preferência de quem roda os testes é devolvida

        static string LastCharacterKey => "Uninarok.Front.LastCharacter." + AccountId;

        [UnitySetUp]
        public IEnumerator SetUpFront()
        {
            _savedLastCharacter = PlayerPrefs.GetInt(LastCharacterKey, 0);
            PlayerPrefs.DeleteKey(LastCharacterKey);
            _mapReady = false;
            _mapProgress = 0f;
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
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            rootObject.SetActive(true);

            GameObject frontObject = NewInactive("Front");
            _front = frontObject.AddComponent<FrontController>();
            _front.Root = _root;
            _front.Skin = AssetDatabase.LoadAssetAtPath<FrontSkin>("Assets/Data/UI/FrontSkin.asset");
            _front.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Front/Front.uss");
            _front.LoginAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Front/Login.uxml");
            _front.ServerListAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Front/ServerList.uxml");
            _front.CharacterSelectAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Front/CharacterSelect.uxml");
            _front.CreationAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Front/Creation.uxml");
            _front.PinAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Front/Pin.uxml");
            _front.LoadingAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Front/Loading.uxml");
            var messages = ScriptableObject.CreateInstance<ClientMessageTable>();
            _created.Add(messages);
            messages.Texts = new string[882];
            messages.Texts[881] = KnightText;
            messages.Texts[3] = LostText;
            messages.Texts[7] = WrongPasswordText;
            _front.Messages = messages;
            _music = new FakeMusicPlayer();
            _front.Music = _music;
            _click = ScriptableObject.CreateInstance<SoundCue>();
            _created.Add(_click);
            _sounds = new FakeSoundCentre();
            _sounds.Names["버튼소리.wav"] = _click;
            _front.Sounds = _sounds;
            _front.Connect(_flow, () => _mapReady, () => _mapProgress);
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
            if (_savedLastCharacter != 0) PlayerPrefs.SetInt(LastCharacterKey, _savedLastCharacter);
            else PlayerPrefs.DeleteKey(LastCharacterKey);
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

        [UnityTest]
        public IEnumerator ServerListShowsServers()
        {
            yield return LogInWithServers();
            AssertScreen(FlowState.ServerSelection, FrontScreen.ServerList);

            VisualElement view = _root.ModalLayer[0].Q("front-servers");
            Assert.IsTrue(Shown(view), "lista de servidores visível");
            AssertRow(view, "Midgard", string.Empty, "Tranquilo");
            AssertRow(view, "Asgard", "Novo", "Lotado");
            // A manutenção toma o lugar da lotação; a classe 4 não indica nada.
            AssertRow(view, "Alfheim", string.Empty, "Manutenção");
            AssertRow(view, "Vanaheim", string.Empty, string.Empty);

            // Cancelar volta ao login sem aviso de falha.
            Press(view.Q("cancel"));
            yield return Frames();
            AssertScreen(FlowState.Idle, FrontScreen.Login);
            Assert.IsFalse(Shown(view), "lista de servidores escondida");
            Assert.IsNull(_flow.Failure);

            // Enter com a lista focada escolhe o servidor selecionado.
            yield return LogInWithServers();
            var list = view.Q<ListView>("servers");
            Assert.AreEqual(0, list.selectedIndex);
            list.selectedIndex = 2;
            Press(list.Q<ScrollView>().contentContainer);
            yield return Frames();
            AssertScreen(FlowState.ConnectingToChar, FrontScreen.ServerList);
            Assert.AreEqual(6123, _client.Port);
            Assert.IsFalse(view.Q("ok").enabledSelf, "OK durante a conexão");
            Assert.IsFalse(view.Q("cancel").enabledSelf, "cancelar durante a conexão");

            // Duplo clique escolhe o servidor clicado.
            _client.RaiseDisconnected();
            yield return Frames();
            _flow.Reset();
            yield return LogInWithServers();
            DoubleClick(Row(view, "Asgard"));
            yield return Frames();
            AssertScreen(FlowState.ConnectingToChar, FrontScreen.ServerList);
            Assert.AreEqual(6122, _client.Port);

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        [UnityTest]
        public IEnumerator FailureShowsOnceAndReturnsToLogin()
        {
            // Recusa de login, com um diálogo da tentativa ainda aberto: sobra só o aviso.
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected();
            _root.Dialogs.Message("antigo");
            var refusal = new byte[21];
            refusal[0] = 1;
            _client.Deliver(new LOGIN_REFUSAL(refusal));
            yield return Frames(5);
            AssertScreen(FlowState.Failed, FrontScreen.Login);
            AssertSingleNotice(WrongPasswordText);

            yield return Confirm();
            Assert.AreEqual(1, _client.Connects, "nova tentativa de login");

            // Queda no jogo. Como o WorldLeft, um ouvinte do fluxo fecha os diálogos na própria troca de estado.
            yield return EnterGame();
            _flow.StateChanged += state => { if (state == FlowState.Disconnected) _root.Dialogs.CloseAll(); };
            _mapReady = false;
            _client.RaiseDisconnected();
            yield return Frames(5);
            AssertScreen(FlowState.Disconnected, FrontScreen.Login);
            AssertSingleNotice(LostText);

            int connects = _client.Connects;
            yield return Confirm();
            Assert.AreEqual(connects, _client.Connects, "reconexão");
            CollectionAssert.IsEmpty(_flow.Context.Servers, "sessão anterior");

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        [UnityTest]
        public IEnumerator MusicStartsOnceAcrossFrontScreens()
        {
            yield return LogInWithServers();
            AssertScreen(FlowState.ServerSelection, FrontScreen.ServerList);
            _flow.SelectServer(0);
            _client.RaiseConnected();
            _client.Deliver(EmptyCharacterList());
            _client.Deliver(PinPassed());
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            CollectionAssert.AreEqual(new[] { "PlayTrack 01" }, _music.Calls);

            // Vindo do jogo, a música de login é pedida de novo.
            Assert.IsTrue(_flow.SelectCharacter(0));
            _client.Deliver(MapAccepted());
            _client.RaiseConnected();
            _client.Deliver(AuthenticationAccepted());
            _flow.MapLoaded();
            _mapReady = true;
            yield return Frames();
            AssertScreen(FlowState.InGame, FrontScreen.None);
            _mapReady = false;
            _client.RaiseDisconnected();
            yield return Frames();
            AssertScreen(FlowState.Disconnected, FrontScreen.Login);
            CollectionAssert.AreEqual(new[] { "PlayTrack 01", "PlayTrack 01" }, _music.Calls);

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        [UnityTest]
        public IEnumerator LoginButtonPlaysClickSound()
        {
            VisualElement front = _root.ModalLayer[0];
            Assert.AreEqual(0, Clicks(), "antes de qualquer clique");

            // Sem senha, o conectar só abre o aviso.
            Press(front.Q("connect"));
            yield return Frames();
            Assert.AreEqual(1, Clicks(), "botão do login");

            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.AreEqual(2, Clicks(), "botão do diálogo antes do mapa");

            yield return LogInWithServers();
            Press(front.Q("cancel"));
            yield return Frames();
            Assert.AreEqual(3, Clicks(), "botão da lista de servidores");

            // No jogo, o diálogo não é do Front.
            yield return EnterGame();
            _root.Dialogs.Message("do jogo");
            yield return Frames();
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.AreEqual(3, Clicks(), "diálogo no jogo");

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-11: o último personagem escolhido volta selecionado, na página dele; a recusa de entrada fica na seleção.
        [UnityTest]
        public IEnumerator LastCharacterIsReselected()
        {
            CharInfo[] characters =
            {
                Character(101, 0, "Primeiro"), Character(102, 1, "Segundo"), Character(103, 17, "Terceiro"),
            };
            yield return EnterSelection(characters);
            VisualElement view = _root.ModalLayer[0].Q("front-characters");
            Assert.IsTrue(Shown(view), "seleção visível");
            AssertSelected(view, 0, "1 / 2");
            Assert.AreEqual("Primeiro", view.Q("slot-0").Q<Label>("name").text);

            // Outra página: o slot 17 é a terceira célula dela. Duplo clique entra.
            Press(view.Q("next-page"));
            Click(view.Q("slot-2"), 1);
            yield return Frames();
            AssertSelected(view, 2, "2 / 2");
            Click(view.Q("slot-2"), 2);
            yield return Frames();
            AssertScreen(FlowState.SelectingCharacter, FrontScreen.Characters);
            Assert.AreEqual(17, _flow.Context.SelectedSlot);
            Assert.AreEqual(103, PlayerPrefs.GetInt(LastCharacterKey));
            Assert.IsFalse(view.Q("start").enabledSelf, "iniciar durante a entrada");

            // Recusa: o motivo aparece e a seleção continua como estava.
            _client.Deliver(new MAP_ENTER_REQUEST_REFUSED(new byte[] { 0 }));
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            Assert.AreEqual(1, Dialogs().Count, "motivo da recusa");
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            CollectionAssert.IsEmpty(Dialogs());
            AssertSelected(view, 2, "2 / 2");

            // O X pergunta antes de voltar ao login.
            Press(view.Q("close"));
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            AssertScreen(FlowState.Idle, FrontScreen.Login);
            Assert.IsFalse(Shown(view), "seleção escondida");

            yield return EnterSelection(characters);
            AssertSelected(view, 2, "2 / 2");
            Assert.AreEqual("Terceiro", view.Q("slot-2").Q<Label>("name").text);

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-10: o painel mostra, do selecionado, o que o servidor mandou.
        [UnityTest]
        public IEnumerator PanelMatchesServerValues()
        {
            CharInfo first = Character(201, 0, "Lina");
            first.Class = 7;
            first.Sex = AccountSex.SEX_FEMALE;
            first.BaseLevel = 99;
            first.BaseExp = 5_000_000_000UL;
            first.Hp = 12345; first.MaxHp = 20000; first.Sp = 321; first.MaxSp = 654;
            first.Str = 11; first.Agi = 22; first.Vit = 33; first.Int = 44; first.Dex = 55; first.Luk = 66;
            first.MapName = new FixedString32Bytes("prontera.gat");
            CharInfo second = Character(202, 1, "Beto");
            second.Class = 4218;
            second.BaseLevel = 3;
            second.MapName = new FixedString32Bytes("izlude.gat");

            yield return EnterSelection(first, second);
            VisualElement view = _root.ModalLayer[0].Q("front-characters");
            AssertPanel(view, "prontera", KnightText, "99", "5000000000", "12345 / 20000", "321 / 654",
                "11", "22", "33", "44", "55", "66");

            // Selecionar outro troca o painel; classe sem texto na tabela mostra o nome do PlayerJob.
            Click(view.Q("slot-1"), 1);
            yield return Frames();
            AssertPanel(view, "izlude", "SUMMONER", "3", "0", "0 / 0", "0 / 0", "0", "0", "0", "0", "0", "0");

            // Slot vazio: painel em branco e nada para iniciar.
            Click(view.Q("slot-5"), 1);
            yield return Frames();
            AssertPanel(view, "", "", "", "", "", "", "", "", "", "", "", "");
            Assert.IsFalse(view.Q("start").enabledSelf, "iniciar num slot vazio");

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-7: até o estado do PIN chegar a seleção fica sem ações; cancelar a janela volta ao login sem aviso de falha.
        [UnityTest]
        public IEnumerator PinCancelReturnsToLogin()
        {
            yield return EnterSelectionBeforePin(Character(301, 0, "Lina"));
            VisualElement view = _root.ModalLayer[0].Q("front-characters");
            VisualElement pin = _root.ModalLayer[0].Q("front-pin");
            Assert.IsFalse(Shown(pin), "PIN à espera do estado");
            Assert.IsFalse(view.Q("start").enabledSelf, "iniciar à espera");
            Assert.IsFalse(view.Q("close").enabledSelf, "fechar à espera");
            Assert.IsFalse(view.Q("next-page").enabledSelf, "página à espera");

            _client.Deliver(PinPacket(1, 12345));
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            Assert.IsTrue(Shown(pin), "janela do PIN");

            Press(pin.Q("cancel"));
            yield return Frames();
            AssertScreen(FlowState.Idle, FrontScreen.Login);
            Assert.IsNull(_flow.Failure);
            CollectionAssert.IsEmpty(Dialogs());
            Assert.IsFalse(Shown(pin), "janela do PIN depois de cancelar");
            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-3, FR-7: vai a posição do botão, nunca o dígito; um envio por resposta; seed novo descarta o que foi digitado.
        [UnityTest]
        public IEnumerator PinSendsPositionsNotDigits()
        {
            yield return EnterSelectionBeforePin();
            _client.Deliver(PinPacket(1, 12345));
            yield return Frames();
            VisualElement pin = _root.ModalLayer[0].Q("front-pin");
            AssertKeypad(pin, 12345);
            Assert.IsFalse(pin.Q("confirm").enabledSelf, "confirmar sem os 4");

            string positions = TypeDigits(pin, "1234");
            Assert.AreNotEqual("1234", positions, "o seed do teste embaralha os botões");
            Assert.AreEqual(4, FilledMarkers(pin));
            Press(pin.Q("reset"));
            Assert.AreEqual(0, FilledMarkers(pin));
            positions = TypeDigits(pin, "1234");
            Press(pin.Q("confirm"));
            AssertPinPacket(PacketIds.PINCODE_CHECK, positions);
            Assert.AreEqual(0, FilledMarkers(pin), "marcadores depois do envio");

            // Sem resposta, nada mais é digitado nem enviado.
            int sent = _client.Sent.Count;
            TypeDigits(pin, "1234");
            Press(pin.Q("confirm"));
            Assert.AreEqual(0, FilledMarkers(pin));
            Assert.AreEqual(sent, _client.Sent.Count, "segundo envio");

            // PIN errado: aviso, ordem nova e teclado liberado.
            _client.Deliver(PinPacket(8, 999));
            yield return Frames();
            Assert.AreEqual(FrontMessages.ForPin(PinError.Wrong, _front.Messages), pin.Q<Label>("message").text);
            AssertKeypad(pin, 999);
            TypeDigits(pin, "56");
            Assert.AreEqual(2, FilledMarkers(pin));

            _client.Deliver(PinPacket(1, 4242));
            yield return Frames();
            AssertKeypad(pin, 4242);
            Assert.AreEqual(0, FilledMarkers(pin), "digitado na ordem antiga");

            _client.Deliver(PinPassed());
            yield return Frames();
            Assert.IsFalse(Shown(pin), "janela do PIN depois de aceito");
            Assert.IsTrue(_root.ModalLayer[0].Q("front-characters").Q("close").enabledSelf, "seleção liberada");
            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-8: a criação pede o PIN duas vezes e compara antes de enviar; a troca pede o antigo e o novo.
        [UnityTest]
        public IEnumerator PinCreateAndChangeAskTwice()
        {
            yield return EnterSelectionBeforePin();
            _client.Deliver(PinPacket(2, 12345));
            yield return Frames();
            VisualElement pin = _root.ModalLayer[0].Q("front-pin");

            int sent = _client.Sent.Count;
            TypeDigits(pin, "1357");
            Press(pin.Q("confirm"));
            TypeDigits(pin, "1358");
            Press(pin.Q("confirm"));
            Assert.AreEqual(sent, _client.Sent.Count, "PINs diferentes não são enviados");
            Assert.IsNotEmpty(pin.Q<Label>("message").text);

            string positions = TypeDigits(pin, "1357");
            Press(pin.Q("confirm"));
            TypeDigits(pin, "1357");
            Press(pin.Q("confirm"));
            AssertPinPacket(PacketIds.PINCODE_SETNEW, positions);

            _client.Deliver(PinPacket(3, 777));
            yield return Frames();
            AssertKeypad(pin, 777);
            string oldPositions = TypeDigits(pin, "1357");
            Press(pin.Q("confirm"));
            string newPositions = TypeDigits(pin, "2468");
            Press(pin.Q("confirm"));
            TypeDigits(pin, "2468");
            Press(pin.Q("confirm"));
            AssertPinPacket(PacketIds.PINCODE_CHANGE, oldPositions + newPositions);

            // Troca por vontade do jogador, no passo de digitar.
            _client.Deliver(PinPacket(1, 888));
            yield return Frames();
            Press(pin.Q("change"));
            oldPositions = TypeDigits(pin, "2468");
            Press(pin.Q("confirm"));
            newPositions = TypeDigits(pin, "9753");
            Press(pin.Q("confirm"));
            TypeDigits(pin, "9753");
            Press(pin.Q("confirm"));
            AssertPinPacket(PacketIds.PINCODE_CHANGE, oldPositions + newPositions);
            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-13, FR-14 (PLAN-0023 4.11): o nome é validado antes do envio; a recusa mostra o motivo e mantém as escolhas;
        // cancelar volta à seleção; o criado volta à grade selecionado.
        [UnityTest]
        public IEnumerator CreationRefusalKeepsChoices()
        {
            yield return EnterSelection(Character(401, 0, "Lina"));
            VisualElement selection = _root.ModalLayer[0].Q("front-characters");
            VisualElement creation = _root.ModalLayer[0].Q("front-creation");
            Assert.IsFalse(Shown(creation), "criação antes do clique");

            Click(selection.Q("slot-3"), 1);
            yield return Frames();
            Assert.IsTrue(Shown(creation), "clicar num slot vazio abre a criação");

            Press(creation.Q("race-doram"));
            Press(creation.Q("sex-female"));
            Press(creation.Q("style-4"));
            Press(creation.Q("colour-5"));
            Press(creation.Q("rotate-right"));
            var name = creation.Q<TextField>("name");
            yield return Frames();
            Assert.AreEqual(DisplayStyle.None, creation.Q("style-7").resolvedStyle.display, "Doram tem 6 estilos");

            int sent = _client.Sent.Count;
            name.value = "abc";
            Press(creation.Q("make"));
            yield return Frames();
            Assert.AreEqual(sent, _client.Sent.Count, "nome curto não é enviado");
            Assert.AreEqual(1, Dialogs().Count, "aviso do nome");
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();

            name.value = "Nova";
            Press(creation.Q("make"));
            yield return Frames();
            AssertScreen(FlowState.CreatingCharacter, FrontScreen.Characters);
            Assert.AreEqual(sent + 1, _client.Sent.Count);
            Assert.IsFalse(creation.Q("make").enabledSelf, "criar à espera da resposta");
            byte[] packet = _client.Sent[_client.Sent.Count - 1];
            Assert.AreEqual(PacketIds.CREATE_CHARACTER, BitConverter.ToUInt16(packet, 0));
            Assert.AreEqual(3, packet[26], "slot");
            Assert.AreEqual(5, BitConverter.ToUInt16(packet, 27), "cor");
            Assert.AreEqual(4, BitConverter.ToUInt16(packet, 29), "estilo");
            Assert.AreEqual((uint)PlayerJob.JOB_SUMMONER, BitConverter.ToUInt32(packet, 31), "classe");
            Assert.AreEqual((byte)AccountSex.SEX_FEMALE, packet[35], "sexo");

            _client.Deliver(new CHARACTER_CREATION_FAILED(new byte[] { 0x00 }));
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            AssertSingleNotice(FrontMessages.ForCreation(0x00, _front.Messages));
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.IsTrue(Shown(creation), "a criação continua aberta");
            Assert.AreEqual("Nova", name.value);
            CollectionAssert.AreEquivalent(new[] { "race-doram", "sex-female", "style-4", "colour-5" },
                creation.Query(className: "front-create__choice--selected").ToList().ConvertAll(e => e.name));
            Assert.IsTrue(creation.Q("make").enabledSelf);

            Press(creation.Q("close"));
            yield return Frames();
            Assert.IsFalse(Shown(creation), "cancelar fecha a criação");
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            CollectionAssert.IsEmpty(Dialogs());

            // Outra criação: começa das escolhas iniciais e, aceita, o slot dela fica selecionado.
            Click(selection.Q("slot-7"), 1);
            yield return Frames();
            Assert.AreEqual(string.Empty, name.value);
            name.value = "Nova";
            Press(creation.Q("make"));
            var record = new byte[CharInfo.WireSize];
            var writer = new PacketWriter(record);
            Character(402, 7, "Nova").Write(ref writer);
            _client.Deliver(new CHARACTER_CREATION_SUCCESS(record));
            yield return Frames();
            Assert.IsFalse(Shown(creation), "criação fechada no sucesso");
            AssertSelected(selection, 7, "1 / 2");
            Assert.AreEqual("Nova", selection.Q("slot-7").Q<Label>("name").text);

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-15 (PLAN-0023 4.5, 4.9): a exclusão pede confirmação, o slot mostra o tempo restante, o agendado não entra no
        // jogo e o cancelamento devolve o personagem ao normal; a recusa mostra o motivo.
        [UnityTest]
        public IEnumerator DeleteCancelRestoresCharacter()
        {
            const int CharId = 501;
            yield return EnterSelection(Character(CharId, 0, "Lina"));
            VisualElement view = _root.ModalLayer[0].Q("front-characters");
            VisualElement remove = view.Q("delete");
            VisualElement cancel = view.Q("cancel-delete");
            var time = view.Q("slot-0").Q<Label>("delete-time");
            Assert.IsTrue(Shown(remove), "excluir com o personagem selecionado");
            Assert.IsFalse(Shown(cancel), "nada agendado");
            Assert.IsFalse(Shown(time), "slot sem tempo");

            // Recusada a confirmação, nada é enviado.
            int sent = _client.Sent.Count;
            Press(remove);
            yield return Frames();
            Press(Dialogs()[0].Query<Button>().ToList()[1]);
            yield return Frames();
            Assert.AreEqual(sent, _client.Sent.Count, "sem confirmação");

            // Recusa do servidor: o motivo aparece e nada fica agendado.
            Press(remove);
            yield return Frames();
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            AssertDeletePacket(PacketIds.CHARACTER_DELETE_RESERVE, CharId);
            Assert.IsFalse(remove.enabledSelf, "excluir à espera da resposta");
            _client.Deliver(DeleteReserved(CharId, 5, 0));
            yield return Frames();
            AssertSingleNotice(FrontMessages.ForDelete(CharacterRequest.Delete, 5, _front.Messages));
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.IsTrue(remove.enabledSelf);
            Assert.IsFalse(Shown(time), "slot sem tempo depois da recusa");

            // Agendada: 1 dia, 1 hora e 1 minuto, com folga para os segundos gastos pelo teste.
            Press(remove);
            yield return Frames();
            Press(Dialogs()[0].Q<Button>());
            _client.Deliver(DeleteReserved(CharId, 1, 90060 + 30));
            yield return Frames();
            Assert.IsTrue(Shown(time), "tempo no slot");
            StringAssert.StartsWith("Exclusão em 1d 01:01:", time.text);
            Assert.IsTrue(Shown(cancel), "cancelar no agendado");
            Assert.IsFalse(Shown(remove), "excluir no agendado");
            Assert.IsFalse(view.Q("start").enabledSelf, "iniciar com o agendado");
            sent = _client.Sent.Count;
            Click(view.Q("slot-0"), 2);
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            Assert.AreEqual(sent, _client.Sent.Count, "o agendado não entra no jogo");

            string before = time.text;
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Frames();
            Assert.AreNotEqual(before, time.text, "o tempo anda");

            // Cancelamento recusado: continua agendado.
            Press(cancel);
            yield return Frames();
            AssertDeletePacket(PacketIds.CHARACTER_DELETE_CANCEL, CharId);
            _client.Deliver(DeleteCancelled(CharId, 2));
            yield return Frames();
            AssertSingleNotice(FrontMessages.ForDelete(CharacterRequest.CancelDelete, 2, _front.Messages));
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.IsTrue(Shown(time), "continua agendado");

            Press(cancel);
            _client.Deliver(DeleteCancelled(CharId, 1));
            yield return Frames();
            Assert.IsFalse(Shown(time), "tempo depois do cancelamento");
            Assert.IsFalse(Shown(cancel));
            Assert.IsTrue(Shown(remove));
            CollectionAssert.IsEmpty(Dialogs());
            Assert.IsTrue(view.Q("start").enabledSelf, "iniciar depois do cancelamento");
            Click(view.Q("slot-0"), 2);
            yield return Frames();
            AssertScreen(FlowState.SelectingCharacter, FrontScreen.Characters);

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-16 (PLAN-0023 4.5, 4.9): vencido o prazo, a data de nascimento é pedida e validada antes do envio; a recusa mostra
        // o motivo e nada é excluído; aceita, o slot fica vazio.
        [UnityTest]
        public IEnumerator BirthDateValidatedBeforeSend()
        {
            const int CharId = 601;
            CharInfo character = Character(CharId, 0, "Lina");
            character.DeleteName = 2;   // segundos restantes
            yield return EnterSelection(character);
            VisualElement view = _root.ModalLayer[0].Q("front-characters");
            VisualElement confirm = view.Q("confirm-delete");
            Assert.IsFalse(Shown(confirm), "antes do fim do prazo");

            yield return new WaitForSecondsRealtime(2.1f);
            yield return Frames();
            Assert.IsTrue(Shown(confirm), "prazo vencido");
            Assert.IsTrue(Shown(view.Q("cancel-delete")), "cancelar continua valendo");

            // Fora do formato ou cancelada a janela, nada é enviado.
            int sent = _client.Sent.Count;
            foreach (string invalid in new[] { "", "90010", "90a101" })
            {
                Press(confirm);
                yield return Frames();
                yield return AnswerInput(invalid, 0);
                Assert.AreEqual(1, Dialogs().Count, "aviso do formato: " + invalid);
                Press(Dialogs()[0].Q<Button>());
                yield return Frames();
                CollectionAssert.IsEmpty(Dialogs());
            }

            Press(confirm);
            yield return Frames();
            yield return AnswerInput("900101", 1);
            CollectionAssert.IsEmpty(Dialogs(), "janela cancelada");
            Assert.AreEqual(sent, _client.Sent.Count, "nada enviado");

            // Data recusada pelo servidor: um envio só, o motivo aparece e o personagem continua.
            Press(confirm);
            yield return Frames();
            yield return AnswerInput("900101", 0);
            Assert.AreEqual(sent + 1, _client.Sent.Count);
            AssertDeletePacket(PacketIds.CHARACTER_DELETE_ACCEPT, CharId);
            byte[] packet = _client.Sent[_client.Sent.Count - 1];
            Assert.AreEqual("900101", System.Text.Encoding.ASCII.GetString(packet, 6, packet.Length - 6));
            Assert.IsFalse(confirm.enabledSelf, "à espera da resposta");
            Press(confirm);
            yield return Frames();
            CollectionAssert.IsEmpty(Dialogs(), "segundo pedido à espera da resposta");

            _client.Deliver(DeleteAccepted(CharId, 5));
            yield return Frames();
            AssertSingleNotice(FrontMessages.ForDelete(CharacterRequest.ConfirmDelete, 5, _front.Messages));
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.AreEqual("Lina", view.Q("slot-0").Q<Label>("name").text, "nada é excluído");
            Assert.IsTrue(confirm.enabledSelf);

            // Data certa: o slot fica vazio.
            Press(confirm);
            yield return Frames();
            yield return AnswerInput("900102", 0);
            _client.Deliver(DeleteAccepted(CharId, 1));
            yield return Frames();
            CollectionAssert.IsEmpty(Dialogs());
            Assert.AreEqual(string.Empty, view.Q("slot-0").Q<Label>("name").text);
            Assert.IsFalse(Shown(confirm));
            Assert.IsFalse(Shown(view.Q("cancel-delete")));
            Assert.IsFalse(Shown(view.Q("delete")), "slot vazio");

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-12 (PLAN-0023 4.5, 4.9): o botão só existe com a permissão do servidor; o destino é confirmado antes do envio;
        // a grade só muda com a lista nova, e a recusa mostra um aviso.
        [UnityTest]
        public IEnumerator MoveButtonOnlyWhenEnabled()
        {
            CharInfo movable = Character(701, 0, "Lina");
            movable.SlotChangeEnabled = 1;
            CharInfo pinned = Character(702, 1, "Beto");
            yield return EnterSelectionBeforePin(movable, pinned);
            VisualElement view = _root.ModalLayer[0].Q("front-characters");
            var move = view.Q<Button>("move");
            Assert.IsFalse(move.enabledSelf, "troca à espera do PIN");
            _client.Deliver(PinPassed());
            yield return Frames();
            Assert.IsTrue(Shown(move), "com permissão");
            Assert.IsTrue(move.enabledSelf);

            Click(view.Q("slot-1"), 1);
            yield return Frames();
            Assert.IsFalse(Shown(move), "sem permissão");
            Click(view.Q("slot-0"), 1);

            // Desistir pelo mesmo botão devolve a seleção ao normal.
            Press(move);
            yield return Frames();
            Assert.IsFalse(view.Q("start").enabledSelf, "iniciar durante a troca");
            Assert.IsFalse(Shown(view.Q("delete")), "excluir durante a troca");
            Press(move);
            yield return Frames();
            Assert.IsTrue(view.Q("start").enabledSelf);
            Assert.IsTrue(Shown(view.Q("delete")));

            // Um slot vazio é destino, não abre a criação; recusada a confirmação, nada é enviado.
            int sent = _client.Sent.Count;
            Press(move);
            Click(view.Q("slot-4"), 1);
            yield return Frames();
            Assert.IsFalse(Shown(_root.ModalLayer[0].Q("front-creation")), "criação no destino");
            Assert.AreEqual(1, Dialogs().Count, "confirmação");
            Press(Dialogs()[0].Query<Button>().ToList()[1]);
            yield return Frames();
            Assert.AreEqual(sent, _client.Sent.Count, "sem confirmação");
            CollectionAssert.IsEmpty(Dialogs());

            // Recusa do servidor: um envio só, o aviso, e a grade como estava.
            Click(view.Q("slot-0"), 1);
            Press(move);
            Click(view.Q("slot-1"), 1);
            yield return Frames();
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.AreEqual(sent + 1, _client.Sent.Count);
            AssertMovePacket(0, 1);
            Click(view.Q("slot-0"), 1);
            yield return Frames();
            Assert.IsFalse(move.enabledSelf, "à espera da resposta");
            Press(move);
            yield return Frames();
            Assert.AreEqual("Trocar slot", move.Q<Label>()?.text ?? move.text, "segundo pedido");
            _client.Deliver(new CHARACTER_SLOT_MOVED(new byte[] { 1, 0, 0, 0 }));
            yield return Frames();
            AssertSingleNotice(FrontMessages.ForMove(1, _front.Messages));
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            Assert.AreEqual("Lina", view.Q("slot-0").Q<Label>("name").text);
            Assert.AreEqual("Beto", view.Q("slot-1").Q<Label>("name").text);
            Assert.IsTrue(move.enabledSelf);

            // Aceita: a resposta vem antes da lista, e só a lista muda a grade.
            Press(move);
            Click(view.Q("slot-1"), 1);
            yield return Frames();
            Press(Dialogs()[0].Q<Button>());
            _client.Deliver(new CHARACTER_SLOT_MOVED(new byte[4]));
            yield return Frames();
            CollectionAssert.IsEmpty(Dialogs());
            Assert.AreEqual("Lina", view.Q("slot-0").Q<Label>("name").text, "antes da lista");

            movable.Slot = 1;
            pinned.Slot = 0;
            _client.Deliver(CharacterPage(movable, pinned));
            yield return Frames();
            Assert.AreEqual("Beto", view.Q("slot-0").Q<Label>("name").text);
            Assert.AreEqual("Lina", view.Q("slot-1").Q<Label>("name").text);
            AssertSelected(view, 1, "1 / 2");
            Assert.IsTrue(Shown(move), "a permissão acompanha o personagem");

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-17 (PLAN-0023 4.12): a barra segue a entrada no mapa; a imagem é uma só por carga e é solta quando a tela sai.
        [UnityTest]
        public IEnumerator LoadingBarProgresses()
        {
            LoadingView loading = _front.Loading;
            VisualElement view = _root.ModalLayer[0].Q("front-loading");
            var bar = view.Q<ProgressBar>("loading-progress");
            VisualElement image = view.Q("loading-image");
            Assert.IsFalse(Shown(view), "fora da entrada");
            Assert.IsFalse(loading.ImageLoad.IsValid());

            // Conectando, a barra fica em 0 mesmo com o progresso lendo 1 (a cena do servidor de mapa anterior).
            _mapProgress = 1f;
            yield return ConnectToMap();
            Assert.IsTrue(Shown(view));
            Assert.AreEqual(0f, bar.value);
            AsyncOperationHandle<Texture2D> first = loading.ImageLoad;
            yield return WaitImage(first);
            Assert.AreEqual(AsyncOperationStatus.Succeeded, first.Status);
            Assert.AreSame(first.Result, image.resolvedStyle.backgroundImage.texture);

            // O progresso velho continua valendo 0; o da carga nova anda até 90%.
            _client.RaiseConnected();
            yield return Frames();
            AssertScreen(FlowState.LoadingMap, FrontScreen.Loading);
            Assert.AreEqual(0f, bar.value, "progresso da cena anterior");
            _mapProgress = 0f;
            yield return Frames();
            Assert.AreEqual(0f, bar.value);
            _mapProgress = 0.5f;
            yield return Frames();
            Assert.AreEqual(0.45f, bar.value, 1e-4f);

            // Parada ou andando, a tela não aloca.
            TestDelegate advance = () =>
            {
                _mapProgress = 0.6f;
                _front.UpdateLoadingProgress(false);
                _mapProgress = 0.7f;
                _front.UpdateLoadingProgress(false);
            };
            advance();   // aquecimento: mede-se o regime, não o primeiro uso
            Assert.That(advance, Is.Not.AllocatingGCMemory());

            _mapProgress = 1f;
            yield return Frames();
            Assert.AreEqual(0.9f, bar.value, 1e-4f);
            Assert.AreEqual(first, loading.ImageLoad, "a mesma imagem na mesma carga");

            _client.Deliver(AuthenticationAccepted());
            _flow.MapLoaded();
            _mapReady = true;
            yield return Frames();
            AssertScreen(FlowState.InGame, FrontScreen.None);
            Assert.AreEqual(1f, bar.value, "100% com o mapa pronto");
            Assert.IsFalse(Shown(view));
            Assert.IsFalse(loading.ImageLoad.IsValid());
            Assert.IsFalse(first.IsValid(), "imagem solta");
            Assert.IsNull(image.resolvedStyle.backgroundImage.texture);

            // Troca de mapa em jogo: a tela volta, do começo, com outra carga da imagem.
            _mapReady = false;
            _mapProgress = 0f;
            _client.Deliver(MapChange("izlude"));
            yield return Frames();
            AssertScreen(FlowState.LoadingMap, FrontScreen.Loading);
            Assert.IsTrue(Shown(view));
            Assert.AreEqual(0f, bar.value);
            Assert.IsTrue(loading.ImageLoad.IsValid());

            // A queda no meio da carga da imagem também a solta.
            _client.RaiseDisconnected();
            yield return Frames();
            AssertScreen(FlowState.Failed, FrontScreen.Login);
            Assert.IsFalse(Shown(view));
            Assert.IsFalse(loading.ImageLoad.IsValid());

            // Entrada e saída no mesmo instante, antes de a imagem chegar.
            loading.SetVisible(true);
            AsyncOperationHandle<Texture2D> quick = loading.ImageLoad;
            loading.SetVisible(false);
            Assert.IsFalse(loading.ImageLoad.IsValid());
            yield return Frames(10);
            Assert.IsNull(image.resolvedStyle.backgroundImage.texture, "carga abandonada");
            Assert.IsFalse(quick.IsValid(), "handle abandonado");

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-17: sem a imagem, o fundo fica preto e a barra continua andando.
        [UnityTest]
        public IEnumerator LoadingFailureKeepsBar()
        {
            _front.Loading.Images = new[] { new AssetReferenceT<Texture2D>("0123456789abcdef0123456789abcdef") };
            VisualElement view = _root.ModalLayer[0].Q("front-loading");
            var bar = view.Q<ProgressBar>("loading-progress");

            LogAssert.ignoreFailingMessages = true;   // o Addressables registra a chave inexistente como erro
            yield return ConnectToMap();
            AsyncOperationHandle<Texture2D> load = _front.Loading.ImageLoad;
            yield return WaitImage(load);
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(AsyncOperationStatus.Failed, load.Status);

            Assert.IsNull(view.Q("loading-image").resolvedStyle.backgroundImage.texture);
            Assert.AreEqual(Color.black, _root.ModalLayer[0].resolvedStyle.backgroundColor);
            Assert.IsTrue(Shown(view));
            Assert.IsTrue(Shown(bar));
            Assert.Greater(bar.worldBound.width, 0f, "barra desenhada");

            _client.RaiseConnected();
            _mapProgress = 0.5f;
            yield return Frames();
            Assert.AreEqual(0.45f, bar.value, 1e-4f);

            _client.Deliver(AuthenticationAccepted());
            _flow.MapLoaded();
            _mapReady = true;
            yield return Frames();
            AssertScreen(FlowState.InGame, FrontScreen.None);
            Assert.IsFalse(_front.Loading.ImageLoad.IsValid());

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // FR-20: sem credenciais, o auto-login de dev não conduz e a tela de login fica.
        [UnityTest]
        public IEnumerator DevDriverWithoutCredentialsShowsLogin()
        {
            using var driver = new DevAutoLoginDriver(_flow, new DevAutoLoginSettings { MaxLoginAttempts = 1 }, () => null);
            _front.DevDriving = () => driver.Driving;
            driver.Start();
            yield return Frames();

            Assert.IsFalse(driver.Driving);
            AssertScreen(FlowState.Idle, FrontScreen.Login);
            Assert.AreEqual(0, _client.Connects, "login sem credenciais");
        }

        // FR-20: configurado, pula as telas; quando o PIN precisa ser digitado, a seleção assume com a janela dele.
        [UnityTest]
        public IEnumerator DevDriverHidesScreensUntilPinNeedsTyping()
        {
            using var driver = new DevAutoLoginDriver(_flow, new DevAutoLoginSettings { MaxLoginAttempts = 1 },
                () => new DevCredentials("user", "pass"));
            _front.DevDriving = () => driver.Driving;
            driver.Start();
            yield return Frames();
            AssertScreen(FlowState.LoggingIn, FrontScreen.None);

            _client.RaiseConnected();
            _client.Deliver(AcceptLoginWithOneServer());
            yield return Frames();
            AssertScreen(FlowState.ConnectingToChar, FrontScreen.None);

            _client.RaiseConnected();
            _client.Deliver(CharacterList(new[] { Character(801, 0, "Lina") }));
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.None);

            _client.Deliver(PinPacket(1, 12345));
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
            Assert.IsTrue(Shown(_root.ModalLayer[0].Q("front-pin")), "janela do PIN");

            CollectionAssert.IsEmpty(_client.HandlerErrors);
        }

        // Do login até a conexão com o servidor de mapa, ainda sem resposta.
        IEnumerator ConnectToMap()
        {
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected();
            _client.Deliver(AcceptLoginWithOneServer());
            _flow.SelectServer(0);
            _client.RaiseConnected();
            _client.Deliver(EmptyCharacterList());
            _client.Deliver(PinPassed());
            Assert.IsTrue(_flow.SelectCharacter(0));
            _client.Deliver(MapAccepted());
            yield return Frames();
            AssertScreen(FlowState.ConnectingToMap, FrontScreen.Loading);
        }

        static IEnumerator WaitImage(AsyncOperationHandle<Texture2D> load)
        {
            Assert.IsTrue(load.IsValid(), "carga da imagem pedida");
            for (int i = 0; i < 600 && !load.IsDone; i++) yield return null;
            Assert.IsTrue(load.IsDone, "carga da imagem terminada");
            yield return Frames();
        }

        // Nome do mapa (16 bytes) e a célula.
        static MAP_CHANGE MapChange(string map)
        {
            var payload = new byte[20];
            System.Text.Encoding.ASCII.GetBytes(map).CopyTo(payload, 0);
            return new MAP_CHANGE(payload);
        }

        // Digita na janela aberta e aperta o botão (0: OK; 1: Cancelar); o campo não fica com o texto.
        IEnumerator AnswerInput(string text, int button)
        {
            Assert.AreEqual(1, Dialogs().Count, "janela da data");
            var field = Dialogs()[0].Q<TextField>();
            Assert.IsTrue(field.isPasswordField, "data mascarada");
            Assert.AreEqual(6, field.maxLength);
            field.value = text;
            Press(Dialogs()[0].Query<Button>().ToList()[button]);
            Assert.AreEqual(string.Empty, field.value, "campo zerado");
            yield return Frames();
        }

        // FR-9, FR-13 (PLAN-0023 4.9): uma câmera e uma textura para as 15 células; parada, a grade não aloca; o Dispose solta tudo.
        [UnityTest]
        public IEnumerator PortraitsDisposeReleasesTexture()
        {
            AddressablesUnitAssetSource source = null;
            string error = null;
            AddressablesUnitAssetSource.LoadAsync((loaded, reason) => { source = loaded; error = reason; });
            for (int i = 0; i < 600 && source == null && error == null; i++) yield return null;
            Assert.IsNotNull(source, "catálogo de sprites: " + error);

            int layer = LayerMask.NameToLayer("UiPortrait");
            Assert.GreaterOrEqual(layer, 0, "a camada UiPortrait");
            int units = UnitSystem.Count;
            var portraits = new CharacterPortraits(new UnitLoader(source), null, layer, CharacterGridModel.SlotsPerPage);
            try
            {
                var texture = (RenderTexture)portraits.Texture;
                Assert.IsTrue(texture.IsCreated());
                Assert.AreEqual(CharacterPortraits.CellWidth * 5, texture.width);
                Assert.AreEqual(CharacterPortraits.CellHeight * 3, texture.height);
                Camera camera = portraits.Camera;
                Assert.IsTrue(camera.orthographic);
                Assert.AreEqual(1 << layer, camera.cullingMask);

                var look = new UnitLook { Kind = UnitKind.Player, JobId = 0, Sex = AccountSex.SEX_MALE, HairStyle = 1 };
                // A primeira célula e uma da segunda linha.
                portraits.Set(0, in look, UninarokDirection.South);
                portraits.Set(7, in look, UninarokDirection.South);
                for (int i = 0; i < 600 && !(portraits.View(0).Loaded && portraits.View(7).Loaded); i++)
                {
                    portraits.Tick(0.016f);
                    yield return null;
                }

                Assert.IsTrue(portraits.View(0).Loaded && portraits.View(7).Loaded, "as aparências carregaram");
                Assert.AreEqual(units, UnitSystem.Count, "as cópias não estão no UnitSystem");
                Assert.AreEqual(CharacterPortraits.FarY, portraits.View(0).transform.position.y, 10f);
                portraits.Tick(0.016f);
                yield return new WaitForEndOfFrame();
                Color32[] pixels = Read(texture);
                for (int cell = 0; cell < CharacterGridModel.SlotsPerPage; cell++)
                    Assert.AreEqual(cell == 0 || cell == 7, Drawn(pixels, texture, portraits.CellRect(cell)), "desenho na célula " + cell);

                Assert.That(() => portraits.Tick(0.016f), Is.Not.AllocatingGCMemory());

                int held = source.HeldCount;
                portraits.Clear(7);
                Assert.Less(source.HeldCount, held, "o Clear solta os assets da célula");
                Assert.IsFalse(portraits.View(7).Loaded);
                Assert.Greater(source.HeldCount, 0, "a célula 0 segue carregada");

                portraits.Dispose();
                Assert.AreEqual(0, source.HeldCount, "handles soltos");
                Assert.IsNull(portraits.Texture);
                Assert.IsFalse(texture.IsCreated(), "textura liberada");
                portraits.Dispose();
                yield return null;
                Assert.IsTrue(camera == null, "câmera destruída");
                Assert.IsTrue(texture == null, "textura destruída");
            }
            finally
            {
                portraits.Dispose();
                source.Dispose();
            }
        }

        static Color32[] Read(RenderTexture texture)
        {
            var readable = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            readable.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = previous;
            Color32[] pixels = readable.GetPixels32();
            Object.Destroy(readable);
            return pixels;
        }

        // A célula tem origem em cima; os pixels lidos, embaixo.
        static bool Drawn(Color32[] pixels, RenderTexture texture, Rect cell)
        {
            for (int y = (int)cell.yMin; y < (int)cell.yMax; y++)
                for (int x = (int)cell.xMin; x < (int)cell.xMax; x++)
                    if (pixels[(texture.height - 1 - y) * texture.width + x].a > 8) return true;
            return false;
        }

        // Do login até a seleção, com 2 páginas de slots e o PIN resolvido.
        IEnumerator EnterSelection(params CharInfo[] characters)
        {
            yield return EnterSelectionBeforePin(characters);
            _client.Deliver(PinPassed());
            yield return Frames();
        }

        // A mesma entrada, ainda sem o estado do PIN.
        IEnumerator EnterSelectionBeforePin(params CharInfo[] characters)
        {
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected();
            _client.Deliver(AcceptLoginWithOneServer());
            _flow.SelectServer(0);
            _client.RaiseConnected();
            _client.Deliver(SlotsInfo(30));
            _client.Deliver(CharacterList(characters));
            yield return Frames();
            AssertScreen(FlowState.CharSelection, FrontScreen.Characters);
        }

        static CharInfo Character(int id, short slot, string name) =>
            new CharInfo { CharId = id, Slot = slot, Name = new FixedString32Bytes(name) };

        static CHARACTER_SLOTS_INFO SlotsInfo(byte slots)
        {
            var payload = new byte[25];
            payload[0] = slots;
            payload[3] = slots;
            payload[4] = slots;
            return new CHARACTER_SLOTS_INFO(payload);
        }

        // 23 bytes de cabeçalho e um registro por personagem.
        static CHARACTER_DATA CharacterList(CharInfo[] characters)
        {
            var payload = new byte[23 + characters.Length * CharInfo.WireSize];
            var writer = new PacketWriter(payload.AsSpan(23));
            foreach (CharInfo character in characters) character.Write(ref writer);
            return new CHARACTER_DATA(payload);
        }

        // Uma página da lista: só os registros.
        static CHARACTER_PAGE_DATA CharacterPage(params CharInfo[] characters)
        {
            var payload = new byte[characters.Length * CharInfo.WireSize];
            var writer = new PacketWriter(payload);
            foreach (CharInfo character in characters) character.Write(ref writer);
            return new CHARACTER_PAGE_DATA(payload);
        }

        // O último envio: ID e os slots de origem e destino.
        void AssertMovePacket(ushort from, ushort to)
        {
            byte[] packet = _client.Sent[_client.Sent.Count - 1];
            Assert.AreEqual(PacketIds.CHARACTER_SLOT_MOVE, BitConverter.ToUInt16(packet, 0));
            Assert.AreEqual(from, BitConverter.ToUInt16(packet, 2), "origem");
            Assert.AreEqual(to, BitConverter.ToUInt16(packet, 4), "destino");
        }

        static void AssertSelected(VisualElement view, int cell, string page)
        {
            Assert.AreEqual(page, view.Q<Label>("page").text);
            List<VisualElement> selected = view.Query(className: "front-chars__slot--selected").ToList();
            Assert.AreEqual(1, selected.Count, "slots selecionados");
            Assert.AreEqual("slot-" + cell, selected[0].name);
        }

        static void AssertPanel(VisualElement view, params string[] expected)
        {
            string[] rows = { "map", "job", "level", "exp", "hp", "sp", "str", "agi", "vit", "int", "dex", "luk" };
            VisualElement panel = view.Q("panel");
            for (int i = 0; i < rows.Length; i++)
                Assert.AreEqual(expected[i], panel.Q("row-" + rows[i]).Q<Label>(rows[i]).text, rows[i]);
        }

        // O botão j mostra o dígito que o servidor põe na posição j.
        static void AssertKeypad(VisualElement pin, uint seed)
        {
            var table = new byte[10];
            PinScramble.Permutation(seed, table);
            for (int i = 0; i < table.Length; i++)
                Assert.AreEqual(table[i].ToString(), pin.Q<Button>("key-" + i).text, "botão " + i);
        }

        // Aperta os botões que mostram os dígitos e devolve as posições deles.
        static string TypeDigits(VisualElement pin, string digits)
        {
            var positions = new char[digits.Length];
            for (int i = 0; i < digits.Length; i++)
                for (int j = 0; j < 10; j++)
                {
                    var key = pin.Q<Button>("key-" + j);
                    if (key.text != digits[i].ToString()) continue;
                    positions[i] = (char)('0' + j);
                    Press(key);
                    break;
                }

            return new string(positions);
        }

        // Asteriscos nos três campos do PIN.
        static int FilledMarkers(VisualElement pin) =>
            pin.Q<Label>("password").text.Length + pin.Q<Label>("new").text.Length + pin.Q<Label>("repeat").text.Length;

        // O último envio: ID, conta e as posições em ASCII.
        void AssertPinPacket(ushort id, string positions)
        {
            byte[] packet = _client.Sent[_client.Sent.Count - 1];
            Assert.AreEqual(id, BitConverter.ToUInt16(packet, 0));
            Assert.AreEqual(AccountId, BitConverter.ToInt32(packet, 2));
            Assert.AreEqual(positions, System.Text.Encoding.ASCII.GetString(packet, 6, packet.Length - 6));
        }

        // O último envio: ID do pacote e do personagem.
        void AssertDeletePacket(ushort id, int charId)
        {
            byte[] packet = _client.Sent[_client.Sent.Count - 1];
            Assert.AreEqual(id, BitConverter.ToUInt16(packet, 0));
            Assert.AreEqual(charId, BitConverter.ToInt32(packet, 2));
        }

        static CHARACTER_DELETE_RESERVED DeleteReserved(int charId, int result, int seconds)
        {
            var payload = new byte[CHARACTER_DELETE_RESERVED.Size - 2];
            BitConverter.GetBytes(charId).CopyTo(payload, 0);
            BitConverter.GetBytes(result).CopyTo(payload, 4);
            BitConverter.GetBytes(seconds).CopyTo(payload, 8);
            return new CHARACTER_DELETE_RESERVED(payload);
        }

        static CHARACTER_DELETE_CANCELLED DeleteCancelled(int charId, int result)
        {
            var payload = new byte[CHARACTER_DELETE_CANCELLED.Size - 2];
            BitConverter.GetBytes(charId).CopyTo(payload, 0);
            BitConverter.GetBytes(result).CopyTo(payload, 4);
            return new CHARACTER_DELETE_CANCELLED(payload);
        }

        static CHARACTER_DELETE_ACCEPTED DeleteAccepted(int charId, int result)
        {
            var payload = new byte[CHARACTER_DELETE_ACCEPTED.Size - 2];
            BitConverter.GetBytes(charId).CopyTo(payload, 0);
            BitConverter.GetBytes(result).CopyTo(payload, 4);
            return new CHARACTER_DELETE_ACCEPTED(payload);
        }

        // Um clique do mouse; o segundo de um duplo clique vem com clickCount 2.
        static void Click(VisualElement element, int clickCount)
        {
            var mouse = new Event
            {
                type = EventType.MouseDown, button = 0, clickCount = clickCount, mousePosition = element.worldBound.center,
            };
            using (PointerDownEvent down = PointerDownEvent.GetPooled(mouse))
            {
                down.target = element;
                element.SendEvent(down);
            }

            mouse.type = EventType.MouseUp;
            using (PointerUpEvent up = PointerUpEvent.GetPooled(mouse))
            {
                up.target = element;
                element.SendEvent(up);
            }
        }

        // Toques do som de botão; o centro falso também registra o preload.
        int Clicks() => _sounds.Calls.FindAll(call => call.Kind == SoundCallKind.PlayUi && call.Cue == _click).Count;

        List<VisualElement> Dialogs() => _root.ModalLayer.Query(className: "ui-dialog").ToList();

        void AssertSingleNotice(string text)
        {
            List<VisualElement> dialogs = Dialogs();
            Assert.AreEqual(1, dialogs.Count, "avisos abertos");
            Assert.AreEqual(text, dialogs[0].Q<Label>(className: "ui-dialog__text").text);
        }

        // O OK do aviso leva ao login, sem falha e sem diálogo.
        IEnumerator Confirm()
        {
            Press(Dialogs()[0].Q<Button>());
            yield return Frames();
            AssertScreen(FlowState.Idle, FrontScreen.Login);
            Assert.IsNull(_flow.Failure);
            CollectionAssert.IsEmpty(Dialogs(), "diálogo depois da confirmação");
        }

        IEnumerator EnterGame()
        {
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected();
            _client.Deliver(AcceptLoginWithOneServer());
            _flow.SelectServer(0);
            _client.RaiseConnected();
            _client.Deliver(EmptyCharacterList());
            _client.Deliver(PinPassed());
            Assert.IsTrue(_flow.SelectCharacter(0));
            _client.Deliver(MapAccepted());
            _client.RaiseConnected();
            _client.Deliver(AuthenticationAccepted());
            _flow.MapLoaded();
            _mapReady = true;
            yield return Frames();
            AssertScreen(FlowState.InGame, FrontScreen.None);
        }

        IEnumerator LogInWithServers()
        {
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected();
            _client.Deliver(AcceptLogin(
                Server("Midgard", 6121, userCount: 0, state: 0, property: 0),
                Server("Asgard", 6122, userCount: 3, state: 1, property: 0),
                Server("Alfheim", 6123, userCount: 1, state: 0, property: 1),
                Server("Vanaheim", 6124, userCount: 4, state: 0, property: 0)));
            // A lista precisa de um layout para criar as linhas.
            yield return Frames(5);
        }

        static VisualElement Row(VisualElement view, string name)
        {
            VisualElement row = view.Query(className: "front-servers__row").ToList()
                .Find(candidate => candidate.Q<Label>("name").text == name);
            Assert.IsNotNull(row, "linha de " + name);
            return row;
        }

        static void AssertRow(VisualElement view, string name, string novelty, string status)
        {
            VisualElement row = Row(view, name);
            Assert.AreEqual(novelty, row.Q<Label>("new").text, name);
            Assert.AreEqual(status, row.Q<Label>("status").text, name);
        }

        // A ativação por teclado (Enter) que os controles do UI Toolkit recebem.
        static void Press(VisualElement element)
        {
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = element;
                element.SendEvent(submit);
            }
        }

        // Como no mouse: o primeiro clique seleciona a linha e o segundo a escolhe.
        static void DoubleClick(VisualElement element)
        {
            Click(element, 1);
            Click(element, 2);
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

        internal static ACCEPT_LOGIN AcceptLoginWithOneServer() =>AcceptLogin(Server("Midgard", 6121, 0, 0, 0));

        // Os servidores vêm depois dos 60 bytes fixos.
        static ACCEPT_LOGIN AcceptLogin(params byte[][] servers)
        {
            const int FixedBytes = 60;
            var payload = new byte[FixedBytes + servers.Length * ServerEndpoint.WireSize];
            BitConverter.GetBytes(AccountId).CopyTo(payload, 4);
            for (int i = 0; i < servers.Length; i++)
                servers[i].CopyTo(payload, FixedBytes + i * ServerEndpoint.WireSize);
            return new ACCEPT_LOGIN(payload);
        }

        // Uma entrada: IP, porta, nome (20 bytes), lotação, novidade e tipo; o resto é zero.
        static byte[] Server(string name, ushort port, ushort userCount, ushort state, ushort property)
        {
            var entry = new byte[ServerEndpoint.WireSize];
            new byte[] { 127, 0, 0, 1 }.CopyTo(entry, 0);
            BitConverter.GetBytes(port).CopyTo(entry, 4);
            System.Text.Encoding.ASCII.GetBytes(name).CopyTo(entry, 6);
            BitConverter.GetBytes(userCount).CopyTo(entry, 26);
            BitConverter.GetBytes(state).CopyTo(entry, 28);
            BitConverter.GetBytes(property).CopyTo(entry, 30);
            return entry;
        }

        // Só o cabeçalho, sem personagens.
        internal static CHARACTER_DATA EmptyCharacterList() => new CHARACTER_DATA(new byte[23]);

        // Estado 0: PIN aceito, comandos da seleção liberados.
        internal static PINCODE_LOGINSTATE PinPassed() => PinPacket(0, 0);

        // Seed, conta e estado.
        static PINCODE_LOGINSTATE PinPacket(short state, uint seed)
        {
            var payload = new byte[10];
            BitConverter.GetBytes(seed).CopyTo(payload, 0);
            BitConverter.GetBytes(AccountId).CopyTo(payload, 4);
            BitConverter.GetBytes(state).CopyTo(payload, 8);
            return new PINCODE_LOGINSTATE(payload);
        }

        static MAP_ENTER_REQUEST_ACCEPTED MapAccepted() => MapAccepted("prontera");

        // Um teste do fluxo pelo prefab escolhe um mapa sem cena registrada, para não carregar o mapa de verdade.
        internal static MAP_ENTER_REQUEST_ACCEPTED MapAccepted(string map)
        {
            var payload = new byte[MAP_ENTER_REQUEST_ACCEPTED.Size - 2];
            System.Text.Encoding.ASCII.GetBytes(map).CopyTo(payload, 4);
            new byte[] { 127, 0, 0, 1 }.CopyTo(payload, 20);
            BitConverter.GetBytes((ushort)5121).CopyTo(payload, 24);
            return new MAP_ENTER_REQUEST_ACCEPTED(payload);
        }

        internal static AUTHENTICATION_ACCEPTED AuthenticationAccepted()
            => new AUTHENTICATION_ACCEPTED(new byte[] { 0x04, 0x03, 0x02, 0x01, 0x25, 0x8C, 0x84, 0x05, 0x05, 0x00, 0x00 });
    }
}
