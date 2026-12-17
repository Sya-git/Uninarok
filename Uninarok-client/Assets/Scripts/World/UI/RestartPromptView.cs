using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    /// <summary>
    /// The death prompt on the screen (SPEC-0011 FR-8; PLAN-0011 4.11, D8): a UI Toolkit window (<c>RestartPrompt.uxml</c>) with
    /// two buttons, "return to save point" and close, shown while <see cref="RestartPrompt.IsOpen"/>. Esc toggles it while dead,
    /// through <see cref="TryEscape"/> (the <c>UiWorldBinder</c> reads the key). In every build.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class RestartPromptView : MonoBehaviour
    {
        public WorldBootstrap World;

        UIDocument _document;
        VisualElement _window;
        Button _savePoint, _close;
        bool _shown;

        internal Func<RestartPrompt> Prompt { get; set; }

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
            _savePoint = root?.Q<Button>("save-point");
            _close = root?.Q<Button>("close");
            if (_savePoint != null) _savePoint.clicked += OnSavePoint;
            if (_close != null) _close.clicked += OnClose;
            _shown = true;
            Show(false);
        }

        void OnDisable()
        {
            if (_savePoint != null) _savePoint.clicked -= OnSavePoint;
            if (_close != null) _close.clicked -= OnClose;
        }

        void OnSavePoint() => Prompt?.Invoke()?.ReturnToSavePoint();

        void OnClose() => Prompt?.Invoke()?.Close();

        // SPEC-0018 FR-3: o Esc abre ou fecha o aviso; false quando nada mudou (vivo, ou esperando a resposta).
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
            Show(prompt != null && prompt.IsOpen);
        }

        void Show(bool open)
        {
            if (open == _shown || _window == null) return;
            _shown = open;
            _window.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
