using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Uma célula da grade de skills (SPEC-0019 FR-1, FR-3, FR-4, FR-6; PLAN-0019 4.5): nome, fundo, ícone, <c>+N</c>, nível exigido
    /// e nível aprendido ou <c>◄ escolhido / aprendido ►</c>. Os elementos nascem uma vez (pool); <see cref="Bind"/> só escreve o que mudou.
    /// Os elementos vêm de SkillCell.uxml; os eventos são métodos registrados uma vez em <see cref="Init"/>: nada se aloca por frame.
    /// </summary>
    [UxmlElement]
    public sealed partial class SkillCellView : VisualElement
    {
        SkillWindowView _owner;
        SkillWindowSkin _skin;
        SkillTab _tab;
        Label _name;
        VisualElement _back;
        VisualElement _icon;
        Label _pending;
        Label _need;
        Label _arrowLeft;
        Label _chosen;
        Label _slash;
        Label _learned;
        Label _arrowRight;
        int _index;
        readonly SkillDragPayload _dragPayload = new SkillDragPayload();

        bool _pressedControl;
        SkillCell _shown;
        bool _hasShown;
        int _shownIcon = -1;   // 0 = sem ícone, 1 = com ícone
        Sprite _shownSprite;

        /// <summary>Liga os elementos do template, põe as peças da skin e registra os eventos; uma vez, logo depois de clonar.</summary>
        internal void Init(SkillWindowView owner, SkillWindowSkin skin, SkillTab tab, int index)
        {
            _owner = owner;
            _skin = skin;
            _tab = tab;
            _index = index;

            _back = this.Q("skill-cell-back");
            if (skin != null && skin.EmptyCell != null) this.Q("skill-cell-empty").style.backgroundImage = new StyleBackground(skin.EmptyCell);
            _icon = this.Q("skill-cell-icon");
            _name = this.Q<Label>("skill-cell-name");
            _pending = this.Q<Label>("skill-cell-pending");
            _need = this.Q<Label>("skill-cell-need");
            _chosen = this.Q<Label>("skill-cell-chosen");
            _slash = this.Q<Label>("skill-cell-slash");
            _learned = this.Q<Label>("skill-cell-learned");
            _arrowLeft = this.Q<Label>("skill-cell-arrow-left");
            _arrowRight = this.Q<Label>("skill-cell-arrow-right");
            SetImage(_arrowLeft, skin != null ? skin.ArrowLeft : null);
            SetImage(_arrowRight, skin != null ? skin.ArrowRight : null);

            _arrowLeft.RegisterCallback<ClickEvent>(OnLeftClick);
            _arrowRight.RegisterCallback<ClickEvent>(OnRightClick);
            _arrowLeft.RegisterCallback<PointerEnterEvent>(OnLeftEnter);
            _arrowLeft.RegisterCallback<PointerLeaveEvent>(OnLeftLeave);
            _arrowRight.RegisterCallback<PointerEnterEvent>(OnRightEnter);
            _arrowRight.RegisterCallback<PointerLeaveEvent>(OnRightLeave);

            RegisterCallback<ClickEvent>(OnClick);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerEnterEvent>(OnEnter);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerLeaveEvent>(OnLeave);

            // SPEC-0020 FR-4: origem do arrasto para a barra. O aperto numa seta ou botão (único filho que pega o ponteiro)
            // não arrasta a skill: segue como clique dele.
            RegisterCallback<PointerDownEvent>(evt => _pressedControl = evt.target != this, TrickleDown.TrickleDown);
            owner.Drag?.MakeDraggable(this, BeginDrag);
        }

        (Sprite icon, object payload) BeginDrag() =>
            _pressedControl ? default : SkillWindowView.DragOf(_dragPayload, in _shown, _shownSprite);

        internal Label NameLabel => _name;
        internal VisualElement Back => _back;
        internal VisualElement Icon => _icon;
        internal Label PendingLabel => _pending;
        internal Label NeedLabel => _need;
        internal Label LearnedLabel => _learned;
        internal Label ChosenLabel => _chosen;
        internal Label LeftArrow => _arrowLeft;
        internal Label RightArrow => _arrowRight;
        internal int Index => _index;
        internal SkillTab Tab => _tab;
        internal int SkillId => _hasShown ? _shown.SkillId : 0;

        // A seta usa a imagem do cliente, que já traz o triângulo; sem ela fica o texto do .uxml.
        static void SetImage(Label arrow, Sprite sprite)
        {
            if (sprite == null) return;
            arrow.style.backgroundImage = new StyleBackground(sprite);
            arrow.text = string.Empty;
        }

        /// <summary>Põe a célula do modelo. Só escreve nos elementos o que mudou desde a última vez.</summary>
        internal void Bind(in SkillCell cell, string name, Sprite icon, bool canLeft, bool canRight)
        {
            bool same = _hasShown && SameCell(_shown, cell) && ReferenceEquals(_shownSprite, icon);
            if (same && _leftEnabled == canLeft && _rightEnabled == canRight) return;

            bool newSkill = !_hasShown || _shown.SkillId != cell.SkillId;
            _shown = cell;
            _hasShown = true;
            _leftEnabled = canLeft;
            _rightEnabled = canRight;

            bool has = cell.SkillId != 0;
            if (newSkill) _name.text = has ? name : string.Empty;

            SetClass(this, "skill-cell--blue", cell.Look == SkillCellLook.Blue);
            SetClass(this, "skill-cell--red", cell.Look == SkillCellLook.Red);
            SetBack(cell.Look != SkillCellLook.Plain);

            int hasIcon = has && icon != null ? 1 : 0;
            if (hasIcon != _shownIcon || !ReferenceEquals(_shownSprite, icon))
            {
                _shownIcon = hasIcon;
                _shownSprite = icon;
                _icon.style.display = hasIcon == 1 ? DisplayStyle.Flex : DisplayStyle.None;
                _icon.style.backgroundImage = hasIcon == 1 ? new StyleBackground(icon) : new StyleBackground();
            }
            SetClass(_icon, "skill-cell__icon--unlearned", has && cell.Learned == 0);

            SetText(_pending, cell.Pending > 0 ? SkillWindowView.Plus(cell.Pending) : string.Empty);
            SetText(_need, cell.NeedLevel > 0 ? SkillWindowView.Number(cell.NeedLevel) : string.Empty);

            // Abaixo do ícone: sem níveis separados, só o aprendido (vazio se 0); com eles e aprendido, ◄ escolhido / aprendido ►.
            bool separate = has && cell.SeparateLevels && cell.Learned > 0;
            SetDisplay(_arrowLeft, separate);
            SetDisplay(_arrowRight, separate);
            SetDisplay(_chosen, separate);
            SetDisplay(_slash, separate);
            if (separate)
            {
                SetText(_chosen, SkillWindowView.Number(cell.Chosen));
                SetClass(_chosen, "skill-cell__chosen--lower", cell.Chosen < cell.Learned);
                SetClass(_arrowLeft, "skill-arrow--disabled", !canLeft);
                SetClass(_arrowRight, "skill-arrow--disabled", !canRight);
            }
            SetText(_learned, has && cell.Learned > 0 ? SkillWindowView.Number(cell.Learned) : string.Empty);
        }

        bool _leftEnabled, _rightEnabled;

        void SetBack(bool visible) => _back.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        static void SetText(Label label, string text)
        {
            if (!ReferenceEquals(label.text, text) && label.text != text) label.text = text;
        }

        static void SetClass(VisualElement element, string cls, bool on)
        {
            if (element.ClassListContains(cls) != on) element.EnableInClassList(cls, on);
        }

        static void SetDisplay(VisualElement element, bool on)
        {
            DisplayStyle want = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != want) element.style.display = want;
        }

        static bool SameCell(in SkillCell a, in SkillCell b) =>
            a.SkillId == b.SkillId && a.Learned == b.Learned && a.Chosen == b.Chosen && a.Pending == b.Pending
            && a.NeedLevel == b.NeedLevel && a.Look == b.Look && a.SeparateLevels == b.SeparateLevels;

        // ---- eventos ----

        void OnClick(ClickEvent evt)
        {
            if (evt.button != 0) return;
            _owner.CellClicked(_tab, _index, evt.clickCount);
        }

        // Botão direito: só o gancho (a janela de descrição é da T4.9).
        void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.button == 1 && SkillId != 0) _owner.CellRightClicked(SkillId);
        }

        void OnEnter(PointerEnterEvent evt) => _owner.CellEntered(_tab, _index, evt.position);
        void OnMove(PointerMoveEvent evt) => _owner.CellMoved(evt.position);
        void OnLeave(PointerLeaveEvent evt) => _owner.CellLeft(_tab, _index);

        void OnLeftClick(ClickEvent evt)
        {
            evt.StopPropagation();
            if (evt.button == 0) _owner.CellStepped(_tab, _index, -1);
        }

        void OnRightClick(ClickEvent evt)
        {
            evt.StopPropagation();
            if (evt.button == 0) _owner.CellStepped(_tab, _index, 1);
        }

        // Ponteiro em cima: arw_right_on; a esquerda é a mesma imagem espelhada (USS).
        void OnLeftEnter(PointerEnterEvent evt) => Over(_arrowLeft, _skin != null ? _skin.ArrowRightOn : null, true);
        void OnLeftLeave(PointerLeaveEvent evt) => Over(_arrowLeft, _skin != null ? _skin.ArrowLeft : null, false);
        void OnRightEnter(PointerEnterEvent evt) => Over(_arrowRight, _skin != null ? _skin.ArrowRightOn : null, false);
        void OnRightLeave(PointerLeaveEvent evt) => Over(_arrowRight, _skin != null ? _skin.ArrowRight : null, false);

        static void Over(Label arrow, Sprite sprite, bool mirrored)
        {
            if (sprite != null) arrow.style.backgroundImage = new StyleBackground(sprite);
            arrow.EnableInClassList("skill-arrow--left-on", mirrored);
        }
    }
}
