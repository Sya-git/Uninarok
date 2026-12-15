using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// O botão <c>Lv UP</c> da linha da lista (SPEC-0019 FR-9; skill_up_a/b/c: normal, ponteiro em cima, pressionado), declarado
    /// em SkillRow.uxml. Sem as imagens, fica o quadro com o texto do .uxml.
    /// </summary>
    [UxmlElement]
    public sealed partial class SkillLevelUpButton : VisualElement
    {
        Sprite _normal, _over, _pressed;
        bool _isOver, _down;

        public SkillLevelUpButton()
        {
            RegisterCallback<PointerEnterEvent>(_ => { _isOver = true; Paint(); });
            RegisterCallback<PointerLeaveEvent>(_ => { _isOver = false; _down = false; Paint(); });
            RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _down = true; Paint(); } });
            RegisterCallback<PointerUpEvent>(_ => { _down = false; Paint(); });
        }

        /// <summary>Põe as imagens da skin e tira o texto que elas substituem; uma vez, logo depois de clonar.</summary>
        internal void Init(SkillWindowSkin skin)
        {
            _normal = skin != null ? skin.LevelUp : null;
            if (_normal == null) return;
            _over = skin.LevelUpOver != null ? skin.LevelUpOver : _normal;
            _pressed = skin.LevelUpPressed != null ? skin.LevelUpPressed : _normal;
            RemoveFromClassList("skill-row__levelup--text");
            this.Q(className: "skill-row__levelup-label")?.RemoveFromHierarchy();
            Paint();
        }

        void Paint()
        {
            if (_normal == null) return;
            style.backgroundImage = new StyleBackground(_down ? _pressed : _isOver ? _over : _normal);
        }
    }
}
