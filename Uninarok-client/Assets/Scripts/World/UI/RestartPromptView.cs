using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    /// <summary>
    /// O menu do jogo e o aviso de morte na tela (SPEC-0011 FR-8; SPEC-0024 FR-2, FR-3, FR-4, FR-6, FR-7; PLAN-0024 4.6): uma janela de
    /// UI Toolkit (<c>RestartPrompt.uxml</c>) mostrada enquanto <see cref="RestartPrompt.Visible"/>. Vivo, mostra as janelas de opções,
    /// selecionar personagem, sair e continuar; morto, soma voltar ao ponto de retorno e, com item, ressuscitar. O estado vai em classes
    /// USS da janela, trocadas só quando muda. O Esc abre e fecha por <see cref="TryEscape"/> (o <c>UiWorldBinder</c> lê a tecla). Em toda build.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class RestartPromptView : MonoBehaviour
    {
        const string AliveClass = "restart-prompt--alive", DeadClass = "restart-prompt--dead", TokenClass = "restart-prompt--token";
        internal const string AliveTitle = "Configurações do jogo", DeadTitle = "Você morreu";

        public WorldBootstrap World;

        UIDocument _document;
        VisualElement _window;
        Label _title;
        Button _savePoint, _resurrect, _charSelect, _quit, _close;
        Button _openGame, _openVideo, _openAudio, _openKeys;
        bool _shown, _dead, _token, _styled;

        internal Func<RestartPrompt> Prompt { get; set; }

        /// <summary>Janela de opções pedida pelos botões <c>open-game</c>, <c>open-video</c>, <c>open-audio</c> e <c>open-keys</c> (o nome do botão); quem abre a janela liga aqui (T4.7).</summary>
        public event Action<string> OpenOptionsRequested;

        internal Button SavePoint => _savePoint;
        internal Button CloseButton => _close;
        internal VisualElement Window => _window;

        /// <summary>Whether the window is shown.</summary>
        public bool Shown => _shown;

        void OnEnable()
        {
            Prompt ??= () => World != null && World.Session != null ? World.Session.Restart : null;
            _document = GetComponent<UIDocument>();
            var root = _document.rootVisualElement;
            _window = root?.Q<VisualElement>("restart-prompt");
            _title = root?.Q<Label>("restart-title");
            _openGame = Bind(root, "open-game", OnOpenGame);
            _openVideo = Bind(root, "open-video", OnOpenVideo);
            _openAudio = Bind(root, "open-audio", OnOpenAudio);
            _openKeys = Bind(root, "open-keys", OnOpenKeys);
            _savePoint = Bind(root, "save-point", OnSavePoint);
            _resurrect = Bind(root, "resurrect", OnResurrect);
            _charSelect = Bind(root, "char-select", OnCharSelect);
            _quit = Bind(root, "quit", OnQuit);
            _close = Bind(root, "close", OnClose);
            _shown = true;
            _styled = false;
            Show(false);
        }

        void OnDisable()
        {
            Unbind(_openGame, OnOpenGame);
            Unbind(_openVideo, OnOpenVideo);
            Unbind(_openAudio, OnOpenAudio);
            Unbind(_openKeys, OnOpenKeys);
            Unbind(_savePoint, OnSavePoint);
            Unbind(_resurrect, OnResurrect);
            Unbind(_charSelect, OnCharSelect);
            Unbind(_quit, OnQuit);
            Unbind(_close, OnClose);
        }

        static Button Bind(VisualElement root, string name, Action onClick)
        {
            var button = root?.Q<Button>(name);
            if (button != null) button.clicked += onClick;
            return button;
        }

        static void Unbind(Button button, Action onClick)
        {
            if (button != null) button.clicked -= onClick;
        }

        void OnOpenGame() => OpenOptionsRequested?.Invoke("open-game");

        void OnOpenVideo() => OpenOptionsRequested?.Invoke("open-video");

        void OnOpenAudio() => OpenOptionsRequested?.Invoke("open-audio");

        void OnOpenKeys() => OpenOptionsRequested?.Invoke("open-keys");

        void OnSavePoint() => Prompt?.Invoke()?.ReturnToSavePoint();

        void OnResurrect() => Prompt?.Invoke()?.ResurrectInPlace();

        // Selecionar personagem e sair: o pedido vai ao fluxo; o menu fecha (o jogo segue até o servidor responder).
        void OnCharSelect()
        {
            Leave?.RequestCharacterSelect();
            CloseAny();
        }

        void OnQuit()
        {
            Leave?.RequestQuit();
            CloseAny();
        }

        // Continuar: fecha o menu vivo ou o aviso de morte.
        void OnClose() => CloseAny();

        OwnLeave Leave => World != null && World.Session != null ? World.Session.Leave : null;

        void CloseAny()
        {
            var prompt = Prompt?.Invoke();
            if (prompt == null) return;
            prompt.CloseMenu();
            prompt.Close();
        }

        // SPEC-0018 FR-3: o Esc abre ou fecha o aviso; false quando nada mudou (esperando a resposta).
        public bool TryEscape()
        {
            var prompt = Prompt?.Invoke();
            if (prompt == null) return false;
            bool wasVisible = prompt.Visible;
            prompt.ToggleByEscape();
            return prompt.Visible != wasVisible;
        }

        void Update()
        {
            var prompt = Prompt?.Invoke();
            bool visible = prompt != null && prompt.Visible;
            if (visible) Style(prompt.IsDead, prompt.CanResurrect);
            Show(visible);
        }

        // Troca as classes e o título só quando o estado muda; sem alocação por quadro.
        void Style(bool dead, bool token)
        {
            if (_window == null || (_styled && dead == _dead && token == _token)) return;
            if (!_styled || dead != _dead)
            {
                _window.EnableInClassList(DeadClass, dead);
                _window.EnableInClassList(AliveClass, !dead);
                if (_title != null) _title.text = dead ? DeadTitle : AliveTitle;
            }
            if (!_styled || token != _token) _window.EnableInClassList(TokenClass, token);
            _dead = dead;
            _token = token;
            _styled = true;
        }

        void Show(bool open)
        {
            if (open == _shown || _window == null) return;
            _shown = open;
            _window.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
