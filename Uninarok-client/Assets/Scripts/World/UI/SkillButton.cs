using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Botão de texto da janela de skills, em três partes (esquerda, meio, direita) por estado (SPEC-0019 FR-3), declarado em
    /// SkillWindow.uxml. Sem as imagens, fica o quadro desenhado do USS.
    /// </summary>
    [UxmlElement]
    public sealed partial class SkillButton : VisualElement
    {
        Sprite[][] _states;   // normal, ponteiro em cima, pressionado, desabilitado
        VisualElement[] _pieces;
        Action _clicked;
        bool _over, _down, _enabled = true;

        public SkillButton()
        {
            RegisterCallback<PointerEnterEvent>(_ => { _over = true; Paint(); });
            RegisterCallback<PointerLeaveEvent>(_ => { _over = false; _down = false; Paint(); });
            RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _down = true; Paint(); } });
            RegisterCallback<PointerUpEvent>(_ => { _down = false; Paint(); });
            RegisterCallback<ClickEvent>(e => { if (e.button == 0 && _enabled) _clicked?.Invoke(); });
        }

        /// <summary>Liga o clique e põe as imagens da skin; uma vez, logo depois de clonar.</summary>
        internal void Init(SkillWindowSkin skin, Action clicked)
        {
            _clicked = clicked;
            _pieces = this.Query(className: "skill-button__piece").ToList().ToArray();
            if (skin != null && Complete(skin.ButtonNormal))
            {
                _states = new[] { skin.ButtonNormal, Or(skin.ButtonOver, skin.ButtonNormal), Or(skin.ButtonPressed, skin.ButtonNormal), Or(skin.ButtonDisabled, skin.ButtonNormal) };
                AddToClassList("skill-button--skinned");
            }
            else
            {
                foreach (VisualElement piece in _pieces) piece.RemoveFromHierarchy();
            }
            Paint();
        }

        internal bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                EnableInClassList("skill-button--disabled", !value);
                Paint();
            }
        }

        static bool Complete(Sprite[] s) => s != null && s.Length >= 3 && s[0] != null && s[1] != null && s[2] != null;
        static Sprite[] Or(Sprite[] s, Sprite[] fallback) => Complete(s) ? s : fallback;

        void Paint()
        {
            if (_states == null) return;
            Sprite[] set = !_enabled ? _states[3] : _down ? _states[2] : _over ? _states[1] : _states[0];
            for (int i = 0; i < 3; i++)
            {
                _pieces[i].style.backgroundImage = new StyleBackground(set[i]);
                if (i != 1) _pieces[i].style.width = set[i].rect.width;
            }
        }
    }
}
