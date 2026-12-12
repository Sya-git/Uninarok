using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Uma linha do modo lista da janela de skills (SPEC-0019 FR-9; PLAN-0019 4.9): ícone com o fundo do hover, botão <c>Lv UP</c>,
    /// <c>+N</c>, nome, <c>Nv :N</c> ou <c>◄ Nv : escolhido / aprendido ►</c> e, à direita, <c>Passiva</c> ou <c>Sp : N</c>.
    /// Os elementos nascem uma vez (pool por aba); <see cref="Bind"/> só escreve o que mudou, e os textos vêm das tabelas
    /// de strings da vista: nada se aloca por frame. Os eventos são os da célula da grade (clique, duplo clique, setas, hover).
    /// </summary>
    public sealed class SkillRowView : VisualElement
    {
        const string LevelPrefix = "Nv :";
        const string LevelPrefixSpaced = "Nv : ";
        const string PassiveText = "Passiva";

        readonly SkillWindowView _owner;
        readonly SkillWindowSkin _skin;
        readonly SkillTab _tab;
        readonly VisualElement _back;
        readonly VisualElement _icon;
        readonly Label _need;
        readonly Label _pending;
        readonly LevelUpButton _levelUp;
        readonly Label _name;
        readonly VisualElement _levels;
        readonly Label _arrowLeft;
        readonly Label _prefix;
        readonly Label _chosen;
        readonly Label _slash;
        readonly Label _arrowRight;
        readonly Label _info;
        readonly SkillDragPayload _dragPayload = new SkillDragPayload();

        bool _pressedControl;
        SkillCell _shown;
        bool _hasShown;
        int _cell = -1;
        Sprite _shownSprite;
        bool _leftEnabled, _rightEnabled;

        internal SkillRowView(SkillWindowView owner, SkillWindowSkin skin, SkillTab tab)
        {
            _owner = owner;
            _skin = skin;
            _tab = tab;
            AddToClassList("skill-row");

            _back = Part("skill-row__back", new VisualElement());
            _icon = Part("skill-row__icon", new VisualElement());
            _icon.style.display = DisplayStyle.None;
            _need = Part("skill-row__need", new Label());
            _pending = Part("skill-row__pending", new Label());
            // O Lv UP recebe o ponteiro (estados da imagem); o clique sobe até a linha, que faz o mesmo da grade: model.Click.
            _levelUp = new LevelUpButton(skin);
            Add(_levelUp);
            _name = Part("skill-row__name", new Label());

            _levels = Part("skill-row__levels", new VisualElement());
            _arrowLeft = Arrow(skin != null ? skin.ArrowLeft : null, "◄");
            _prefix = Level("skill-row__level");
            _chosen = Level("skill-row__level");
            _slash = Level("skill-row__level");
            _arrowRight = Arrow(skin != null ? skin.ArrowRight : null, "►");
            _levels.Add(_arrowLeft);
            _levels.Add(_prefix);
            _levels.Add(_chosen);
            _levels.Add(_slash);
            _levels.Add(_arrowRight);
            _info = Part("skill-row__info", new Label());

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

        // ---- para os testes ----

        internal Label NameLabel => _name;
        internal VisualElement Back => _back;
        internal VisualElement Icon => _icon;
        internal VisualElement LevelUp => _levelUp;
        internal Label PendingLabel => _pending;
        internal Label NeedLabel => _need;
        internal Label InfoLabel => _info;
        internal Label LeftArrow => _arrowLeft;
        internal Label RightArrow => _arrowRight;
        internal Label ChosenLabel => _chosen;
        internal int Cell => _cell;
        internal int SkillId => _hasShown ? _shown.SkillId : 0;

        /// <summary>O texto do nível como na captura: <c>Nv :9</c> ou <c>Nv : 5 / 5</c> (sem as setas); vazio sem nível.</summary>
        internal string LevelText => _levels.style.display == DisplayStyle.None ? string.Empty : _prefix.text + _chosen.text + _slash.text;

        T Part<T>(string cls, T element) where T : VisualElement
        {
            element.AddToClassList(cls);
            element.pickingMode = PickingMode.Ignore;
            Add(element);
            return element;
        }

        static Label Level(string cls)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(cls);
            return label;
        }

        // A seta usa a imagem do cliente; sem ela, o triângulo em texto.
        static Label Arrow(Sprite sprite, string fallback)
        {
            var arrow = new Label();
            arrow.AddToClassList("skill-arrow");
            if (sprite != null) arrow.style.backgroundImage = new StyleBackground(sprite);
            else arrow.text = fallback;
            return arrow;
        }

        /// <summary>Põe a linha do modelo (a célula <paramref name="cell"/> da aba). Só escreve nos elementos o que mudou.</summary>
        public void Bind(SkillWindowModel model, SkillTab tab, int cell)
        {
            ref readonly SkillCell c = ref model.Cell(tab, cell);
            bool has = c.SkillId != 0;
            Sprite icon = has ? _owner.IconOf(c.SkillId) : null;
            bool canLeft = model.CanStep(tab, cell, -1), canRight = model.CanStep(tab, cell, 1);

            if (_hasShown && _cell == cell && Same(in _shown, in c) && ReferenceEquals(_shownSprite, icon)
                && _leftEnabled == canLeft && _rightEnabled == canRight) return;

            bool newSkill = !_hasShown || _shown.SkillId != c.SkillId;
            _cell = cell;
            _shown = c;
            _hasShown = true;
            _leftEnabled = canLeft;
            _rightEnabled = canRight;

            if (newSkill) _name.text = has ? _owner.NameOf(c.SkillId) : string.Empty;
            SetClass(_name, "skill-row__name--unlearned", c.Learned == 0);

            SetClass(this, "skill-row--blue", c.Look == SkillCellLook.Blue);
            SetClass(this, "skill-row--red", c.Look == SkillCellLook.Red);
            _back.style.display = c.Look != SkillCellLook.Plain ? DisplayStyle.Flex : DisplayStyle.None;

            bool hasIcon = has && icon != null;
            if (!ReferenceEquals(_shownSprite, icon))
            {
                _shownSprite = icon;
                _icon.style.display = hasIcon ? DisplayStyle.Flex : DisplayStyle.None;
                _icon.style.backgroundImage = hasIcon ? new StyleBackground(icon) : new StyleBackground();
            }
            SetClass(_icon, "skill-row__icon--unlearned", has && c.Learned == 0);

            SetText(_pending, c.Pending > 0 ? SkillWindowView.Plus(c.Pending) : string.Empty);
            SetText(_need, c.NeedLevel > 0 ? SkillWindowView.Number(c.NeedLevel) : string.Empty);
            SetDisplay(_levelUp, has && c.Raisable);

            // 2ª linha, só com nível aprendido: Nv :N, ou ◄ Nv : escolhido / aprendido ► com níveis separados.
            bool learned = has && c.Learned > 0;
            bool separate = learned && c.SeparateLevels;
            SetDisplay(_levels, learned);
            SetDisplay(_arrowLeft, separate);
            SetDisplay(_arrowRight, separate);
            SetDisplay(_slash, separate);
            if (learned)
            {
                SetText(_prefix, separate ? LevelPrefixSpaced : LevelPrefix);
                SetText(_chosen, SkillWindowView.Number(separate ? c.Chosen : c.Learned));
                SetClass(_chosen, "skill-row__chosen--lower", separate && c.Chosen < c.Learned);
                SetText(_slash, separate ? SkillWindowView.Slash(c.Learned) : string.Empty);
                SetClass(_arrowLeft, "skill-arrow--disabled", !canLeft);
                SetClass(_arrowRight, "skill-arrow--disabled", !canRight);
            }

            // À direita: Passiva ou o SP do nível escolhido (vazio sem dado).
            string info = !learned ? string.Empty : c.Target == SkillTarget.Passive ? PassiveText : c.Sp >= 0 ? SkillWindowView.SpText(c.Sp) : string.Empty;
            SetText(_info, info);
        }

        static bool Same(in SkillCell a, in SkillCell b) =>
            a.SkillId == b.SkillId && a.Learned == b.Learned && a.Chosen == b.Chosen && a.Pending == b.Pending
            && a.NeedLevel == b.NeedLevel && a.Look == b.Look && a.SeparateLevels == b.SeparateLevels
            && a.Sp == b.Sp && a.Target == b.Target && a.Raisable == b.Raisable;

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

        // ---- eventos (os mesmos da célula da grade) ----

        void OnClick(ClickEvent evt)
        {
            if (evt.button != 0 || _cell < 0) return;
            _owner.CellClicked(_tab, _cell, evt.clickCount);
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.button == 1 && SkillId != 0) _owner.CellRightClicked(SkillId);
        }

        void OnEnter(PointerEnterEvent evt)
        {
            if (_cell >= 0) _owner.CellEntered(_tab, _cell, evt.position);
        }

        void OnMove(PointerMoveEvent evt) => _owner.CellMoved(evt.position);

        void OnLeave(PointerLeaveEvent evt)
        {
            if (_cell >= 0) _owner.CellLeft(_tab, _cell);
        }

        void OnLeftClick(ClickEvent evt)
        {
            evt.StopPropagation();
            if (evt.button == 0 && _cell >= 0) _owner.CellStepped(_tab, _cell, -1);
        }

        void OnRightClick(ClickEvent evt)
        {
            evt.StopPropagation();
            if (evt.button == 0 && _cell >= 0) _owner.CellStepped(_tab, _cell, 1);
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

        /// <summary>O botão <c>Lv UP</c> (skill_up_a/b/c: normal, ponteiro em cima, pressionado); sem as imagens, um quadro com o texto.</summary>
        sealed class LevelUpButton : VisualElement
        {
            readonly Sprite _normal, _over, _pressed;
            bool _isOver, _down;

            public LevelUpButton(SkillWindowSkin skin)
            {
                AddToClassList("skill-row__levelup");
                _normal = skin != null ? skin.LevelUp : null;
                _over = skin != null && skin.LevelUpOver != null ? skin.LevelUpOver : _normal;
                _pressed = skin != null && skin.LevelUpPressed != null ? skin.LevelUpPressed : _normal;
                style.display = DisplayStyle.None;
                if (_normal == null)
                {
                    AddToClassList("skill-row__levelup--text");
                    var label = new Label("Lv UP") { pickingMode = PickingMode.Ignore };
                    label.AddToClassList("skill-row__levelup-label");
                    Add(label);
                }
                RegisterCallback<PointerEnterEvent>(_ => { _isOver = true; Paint(); });
                RegisterCallback<PointerLeaveEvent>(_ => { _isOver = false; _down = false; Paint(); });
                RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _down = true; Paint(); } });
                RegisterCallback<PointerUpEvent>(_ => { _down = false; Paint(); });
                Paint();
            }

            void Paint()
            {
                if (_normal == null) return;
                Sprite s = _down ? _pressed : _isOver ? _over : _normal;
                style.backgroundImage = new StyleBackground(s);
            }
        }
    }
}
