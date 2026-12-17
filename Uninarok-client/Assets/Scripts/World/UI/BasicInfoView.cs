using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela de informações básicas e o menu na tela (SPEC-0025 FR-1, FR-3 a FR-7, FR-9; PLAN-0025 4.4): um bloco da
    /// <see cref="UiRoot.HudLayer"/>, fora do <see cref="UiWindowManager"/> (o Esc não o fecha). Desenha o
    /// <see cref="BasicInfoModel"/>, o <see cref="OwnStatus"/> e a identidade, e avisa por evento os pedidos. A hierarquia vem
    /// de BasicInfo.uxml; peça de skin nula: o estilo simples de BasicInfo.uss. Sem mudança, <see cref="Refresh"/> só compara
    /// inteiros e booleanos. Thread principal.
    /// </summary>
    public sealed class BasicInfoView
    {
        public const string PositionId = "basic-info";

        const string FullTitle = "Informações básicas";
        const string HiddenClass = "basic-info__hidden";
        const string LowClass = "basic-info__fill--low";
        const string PlainFillClass = "basic-info__fill--plain";
        const string OrangeClass = "basic-info__weight--orange";
        const string RedClass = "basic-info__weight--red";
        const string AlertClass = "menu-button--alert";

        // Os nomes dos botões no UXML, no índice do valor de GameMenuButton.
        static readonly string[] ButtonNames =
        {
            "status", "equipment", "inventory", "skills", "party",
            "guild", "quests", "map", "navigation", "options",
            "bank", "replay", "mail", "achievements", "tips",
            "cash-shop", "shortcuts", "attendance", "adventurer-agency", "reputation",
            "probabilities",
        };

        readonly BasicInfoSkin _skin;
        readonly VisualElement _block, _compact, _full, _menu;
        readonly Label _title, _line1, _line2, _name, _class;
        readonly Label _hpValue, _hpPercent, _spValue, _spPercent, _baseLevel, _jobLevel, _weight, _zeny;
        readonly Bar _hpBar, _spBar, _baseBar, _jobBar;
        readonly Button _arrow;
        readonly ImageButton _arrowImages;
        readonly Button[] _menuButtons = new Button[GameMenuButtons.Count];
        readonly ImageButton[] _menuImages = new ImageButton[GameMenuButtons.Count];   // nulo: botão sem imagem
        readonly HotbarTooltip _tooltip;

        BasicInfoModel _model;
        OwnStatus _status;
        OwnInventory _inventory;

        string _identityName = string.Empty, _identityClass = string.Empty;
        bool _identityChanged;

        // O que está na tela; o texto só é montado de novo quando o valor muda.
        int _shownCompact, _shownMenuOpen, _shownStatusVersion, _shownOverweight, _shownAlerts;   // um bit por botão
        long _shownHp, _shownMaxHp, _shownSp, _shownMaxSp, _shownWeight, _shownMaxWeight, _shownZeny;
        int _shownBaseLevel, _shownJobLevel, _shownBaseExp, _shownJobExp;

        /// <summary>O bloco da janela e dos menus em coordenadas do painel (SPEC-0031 FR-27).</summary>
        internal Rect Block => _block.worldBound;

        public BasicInfoView(UiRoot root, BasicInfoSkin skin, StyleSheet style, VisualTreeAsset tree)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (tree == null) throw new ArgumentNullException(nameof(tree));
            _skin = skin;
            if (skin == null) Debug.LogWarning("[BasicInfoSkin] Skin ausente. Usando o estilo simples.");

            TemplateContainer template = tree.CloneTree();
            _block = template.Q("basic-info");
            // O <Style> do UXML fica no contêiner do CloneTree, que não vai para a tela.
            if (style != null) _block.styleSheets.Add(style);
            _block.AddToClassList(HiddenClass);

            _compact = _block.Q("compact");
            _full = _block.Q("full");
            _menu = _block.Q("menu");
            _title = _block.Q<Label>("title-text");
            _line1 = _block.Q<Label>("compact-line1");
            _line2 = _block.Q<Label>("compact-line2");
            _name = _block.Q<Label>("name");
            _class = _block.Q<Label>("class-name");
            _hpValue = _block.Q<Label>("hp-value");
            _hpPercent = _block.Q<Label>("hp-percent");
            _spValue = _block.Q<Label>("sp-value");
            _spPercent = _block.Q<Label>("sp-percent");
            _baseLevel = _block.Q<Label>("base-level");
            _jobLevel = _block.Q<Label>("job-level");
            _weight = _block.Q<Label>("weight");
            _zeny = _block.Q<Label>("zeny");

            _hpBar = new Bar(_block, "hp", skin);
            _spBar = new Bar(_block, "sp", skin);
            _baseBar = new Bar(_block, "base-exp", skin);
            _jobBar = new Bar(_block, "job-exp", skin);

            ApplyBackground(_compact, "basic-info__compact--plain", skin != null ? skin.CompactBackground : null);
            ApplyBackground(_full, "basic-info__full--plain", skin != null ? skin.Background : null);
            ApplyBackground(_menu, "basic-info__menu--plain", skin != null ? skin.MenuBackground : null);

            VisualElement title = _block.Q("title");
            Button minimize = title.Q<Button>("minimize");
            minimize.clicked += () => CompactToggleRequested?.Invoke();
            SkinTitle(title, minimize, root.Skin);
            // FR-2: duplo clique na própria barra; o botão de minimizar é outro alvo.
            title.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0 && evt.clickCount == 2 && evt.target == title) CompactToggleRequested?.Invoke();
            });

            _arrow = _block.Q<Button>("menu-arrow");
            _arrow.clicked += () => MenuToggleRequested?.Invoke();
            if (HasArrowImages(skin))
            {
                _arrow.RemoveFromClassList("basic-info__arrow--plain");
                _arrow.text = string.Empty;
                _arrowImages = new ImageButton(_arrow);
            }

            // FR-8: o UI Toolkit em execução não desenha o tooltip: o texto do botão vai no mesmo Label da barra.
            _tooltip = new HotbarTooltip(template.Q<Label>("hotbar-tooltip"), root.Overlay);
            if (style != null) _tooltip.Label.styleSheets.Add(style);

            for (int i = 0; i < GameMenuButtons.Count; i++)
            {
                var kind = (GameMenuButton)i;
                Button button = _menu.Q<Button>("menu-" + ButtonNames[i]);
                button.clicked += () => ButtonClicked?.Invoke(kind);
                _menuImages[i] = SkinButton(button, skin, i);
                _menuButtons[i] = button;
                SetShortcut(kind, null);
                button.RegisterCallback<PointerEnterEvent>(evt => _tooltip.Show(button.tooltip, evt.position));
                button.RegisterCallback<PointerMoveEvent>(evt => _tooltip.Show(button.tooltip, evt.position));
                button.RegisterCallback<PointerLeaveEvent>(_ => _tooltip.Hide());
            }

            root.HudLayer.Add(_block);
            // FR-1: o título é a alça, o bloco inteiro anda; canto superior esquerdo sem posição lembrada.
            title.AddManipulator(new UiDragMover(_block, PositionId, root.Positions, Vector2.zero));
        }

        /// <summary>Botão de minimizar do título ou duplo clique nele (FR-2).</summary>
        public event Action CompactToggleRequested;

        /// <summary>A seta do menu (FR-7).</summary>
        public event Action MenuToggleRequested;

        /// <summary>Um dos botões do menu (FR-8).</summary>
        public event Action<GameMenuButton> ButtonClicked;

        public void Bind(BasicInfoModel model, OwnStatus status, OwnInventory inventory)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _status = status ?? throw new ArgumentNullException(nameof(status));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

            _shownCompact = _shownMenuOpen = _shownStatusVersion = _shownOverweight = _shownAlerts = -1;
            _shownHp = _shownMaxHp = _shownSp = _shownMaxSp = _shownWeight = _shownMaxWeight = _shownZeny = long.MinValue;
            _shownBaseLevel = _shownJobLevel = _shownBaseExp = _shownJobExp = int.MinValue;
            _identityChanged = true;
            Refresh();
        }

        /// <summary>Nome do personagem e da classe (FR-3, FR-4).</summary>
        public void SetIdentity(string name, string className)
        {
            name ??= string.Empty;
            className ??= string.Empty;
            if (name == _identityName && className == _identityClass) return;

            _identityName = name;
            _identityClass = className;
            _identityChanged = true;
            _name.text = name;
            _class.text = className;
        }

        /// <summary>O texto do tooltip do botão: o nome e, se houver, o atalho (FR-8).</summary>
        internal void SetShortcut(GameMenuButton button, string shortcut)
        {
            string title = GameMenuButtons.Title(button);
            _menuButtons[(int)button].tooltip = shortcut == null ? title : $"{title} ({shortcut})";
        }

        internal Label Tooltip => _tooltip.Label;

        /// <summary>Tira o bloco e o tooltip da tela: quem os criou foi destruído.</summary>
        internal void Remove()
        {
            _block.RemoveFromHierarchy();
            _tooltip.Label.RemoveFromHierarchy();
        }

        /// <summary>A janela só aparece no jogo (FR-1).</summary>
        public void SetVisible(bool inGame)
        {
            _block.EnableInClassList(HiddenClass, !inGame);
            if (!inGame) _tooltip.Hide();   // sumiu com o ponteiro parado num botão: não há PointerLeave
        }

        /// <summary>Regrava só o que mudou (FR-5).</summary>
        public void Refresh()
        {
            if (_model == null) return;

            int compact = _model.Compact ? 1 : 0;
            bool formChanged = compact != _shownCompact;
            if (formChanged)
            {
                _shownCompact = compact;
                _compact.EnableInClassList(HiddenClass, !_model.Compact);
                _full.EnableInClassList(HiddenClass, _model.Compact);
            }

            int menuOpen = _model.MenuOpen ? 1 : 0;
            if (menuOpen != _shownMenuOpen)
            {
                _shownMenuOpen = menuOpen;
                ApplyMenu(_model.MenuOpen);
            }

            DrawAlerts();

            bool identityChanged = _identityChanged;
            _identityChanged = false;
            if (formChanged || identityChanged) _title.text = _model.Compact ? _identityName : FullTitle;

            bool statusChanged = _status.Version != _shownStatusVersion;
            if (statusChanged || _inventory.OverweightPercent != _shownOverweight) DrawWeightColour();
            if (!statusChanged && !identityChanged) return;
            _shownStatusVersion = _status.Version;

            DrawValues(identityChanged);
        }

        // ---- desenho ----

        void DrawValues(bool identityChanged)
        {
            bool hp = _status.Hp != _shownHp || _status.MaxHp != _shownMaxHp;
            if (hp)
            {
                _shownHp = _status.Hp;
                _shownMaxHp = _status.MaxHp;
                DrawBar(_hpBar, _hpValue, _hpPercent, _status.Hp, _status.MaxHp);
            }

            bool sp = _status.Sp != _shownSp || _status.MaxSp != _shownMaxSp;
            if (sp)
            {
                _shownSp = _status.Sp;
                _shownMaxSp = _status.MaxSp;
                DrawBar(_spBar, _spValue, _spPercent, _status.Sp, _status.MaxSp);
            }

            if (hp || sp) _line2.text = $"HP. {_status.Hp} / {_status.MaxHp} | SP. {_status.Sp} / {_status.MaxSp}";

            // FR-3, FR-4: sem próximo nível, 0%.
            int baseExp = BasicInfoFormat.Percent(_status.BaseExp, _status.NextBaseExp);
            int jobExp = BasicInfoFormat.Percent(_status.JobExp, _status.NextJobExp);
            bool line1 = identityChanged;

            if (_status.BaseLevel != _shownBaseLevel)
            {
                _shownBaseLevel = _status.BaseLevel;
                _baseLevel.text = $"Nv. {_status.BaseLevel}";
                line1 = true;
            }

            if (_status.JobLevel != _shownJobLevel)
            {
                _shownJobLevel = _status.JobLevel;
                _jobLevel.text = $"Nv. {_status.JobLevel}";
                line1 = true;
            }

            if (baseExp != _shownBaseExp)
            {
                _shownBaseExp = baseExp;
                _baseBar.SetPercent(baseExp);
                line1 = true;
            }

            if (jobExp != _shownJobExp)
            {
                _shownJobExp = jobExp;
                _jobBar.SetPercent(jobExp);
            }

            if (line1)
                _line1.text = $"Nv. {_status.BaseLevel} / {_identityClass} / Nv. {_status.JobLevel} / Exp. {baseExp} %";

            if (_status.Weight != _shownWeight || _status.MaxWeight != _shownMaxWeight)
            {
                _shownWeight = _status.Weight;
                _shownMaxWeight = _status.MaxWeight;
                _weight.text = "Peso: " + BasicInfoFormat.Weight(_status.Weight, _status.MaxWeight);
            }

            if (_status.Zeny != _shownZeny)
            {
                _shownZeny = _status.Zeny;
                _zeny.text = "Zeny: " + BasicInfoFormat.Thousands(_status.Zeny);
            }
        }

        // FR-6: a barra baixa fica vermelha.
        static void DrawBar(Bar bar, Label value, Label percent, long current, long max)
        {
            int filled = BasicInfoFormat.Percent(current, max);
            value.text = $"{current} / {max}";
            percent.text = $"{filled}%";
            bar.SetPercent(filled);
            bar.SetLow(BasicInfoFormat.IsLow(current, max));
        }

        // FR-6: o limite de "pesado" chega num pacote separado dos valores.
        void DrawWeightColour()
        {
            _shownOverweight = _inventory.OverweightPercent;
            OwnStatus.WeightColour colour = _status.WeightColourFor(_shownOverweight);
            _weight.EnableInClassList(OrangeClass, colour == OwnStatus.WeightColour.Orange);
            _weight.EnableInClassList(RedClass, colour == OwnStatus.WeightColour.Red);
        }

        // FR-9: a marca de item novo não passa pela versão do OwnStatus, então os avisos são comparados a cada quadro.
        void DrawAlerts()
        {
            int alerts = 0;
            for (int i = 0; i < GameMenuButtons.Count; i++)
                if (GameMenuButtons.HasAlert((GameMenuButton)i, _status.StatusPoints, _status.SkillPoints, _model.NewItem))
                    alerts |= 1 << i;

            if (alerts == _shownAlerts) return;
            _shownAlerts = alerts;
            for (int i = 0; i < GameMenuButtons.Count; i++) DrawAlert(i, (alerts & (1 << i)) != 0);
        }

        // Com a imagem "_new" na skin, ela troca a do botão; sem ela, a classe do uss.
        void DrawAlert(int index, bool alert)
        {
            ImageButton images = _menuImages[index];
            if (images == null || _skin.Buttons[index].Alert == null)
            {
                _menuButtons[index].EnableInClassList(AlertClass, alert);
                return;
            }

            BasicInfoSkin.ButtonPieces pieces = _skin.Buttons[index];
            if (alert) images.SetImages(pieces.Alert, null, pieces.AlertPress);
            else images.SetImages(pieces.Normal, null, pieces.Press);
        }

        void ApplyMenu(bool open)
        {
            _menu.EnableInClassList(HiddenClass, !open);
            if (!open) _tooltip.Hide();
            if (_arrowImages == null)
            {
                _arrow.text = open ? "▲" : "▼";
                return;
            }

            BasicInfoSkin.ArrowPieces arrow = open ? _skin.MenuArrowClose : _skin.MenuArrow;
            _arrowImages.SetImages(arrow.Normal, arrow.Over, arrow.Press);
        }

        // ---- montagem ----

        static bool HasArrowImages(BasicInfoSkin skin) =>
            skin != null && skin.MenuArrow.Normal != null && skin.MenuArrowClose.Normal != null;

        // Os painéis já têm no uss o tamanho das imagens.
        static void ApplyBackground(VisualElement element, string plainClass, Sprite sprite)
        {
            if (sprite == null) return;
            element.RemoveFromClassList(plainClass);
            element.style.backgroundImage = new StyleBackground(sprite);
        }

        // A barra de título e o botão de minimizar são os das janelas (UiSkin).
        static void SkinTitle(VisualElement title, Button minimize, UiSkin skin)
        {
            if (skin == null) return;

            if (skin.TitleLeft != null && skin.TitleMid != null && skin.TitleRight != null)
            {
                title.RemoveFromClassList("basic-info__title--plain");
                UiSkin.ApplyStrip(title, "basic-info__title--skinned", skin.TitleLeft, skin.TitleMid, skin.TitleRight);
            }

            UiSkin.ApplyStates(minimize, "basic-info__minimize--skinned", skin.MinimizeNormal, skin.MinimizeHover, null);
        }

        static ImageButton SkinButton(Button button, BasicInfoSkin skin, int index)
        {
            if (skin == null || skin.Buttons == null || index >= skin.Buttons.Length) return null;
            BasicInfoSkin.ButtonPieces pieces = skin.Buttons[index];
            if (pieces.Normal == null) return null;

            button.RemoveFromClassList("menu-button--plain");
            button.AddToClassList("menu-button--skinned");
            var images = new ImageButton(button);
            images.SetImages(pieces.Normal, null, pieces.Press);
            return images;
        }

        // Troca a imagem conforme o ponteiro, e as imagens podem mudar depois (o UiSkin.ApplyStates fixa as três).
        sealed class ImageButton
        {
            readonly Button _button;
            Sprite _normal, _over, _press;
            bool _hover, _down;

            public ImageButton(Button button)
            {
                _button = button;
                button.RegisterCallback<PointerEnterEvent>(_ => { _hover = true; Draw(); });
                button.RegisterCallback<PointerLeaveEvent>(_ => { _hover = false; Draw(); });
                // Trickle down: o Clickable do botão interrompe a propagação no próprio elemento.
                button.RegisterCallback<PointerDownEvent>(evt => { _down = evt.button == 0; Draw(); },
                    TrickleDown.TrickleDown);
                button.RegisterCallback<PointerUpEvent>(_ => { _down = false; Draw(); }, TrickleDown.TrickleDown);
                button.RegisterCallback<PointerCaptureOutEvent>(_ => { _down = false; Draw(); });
            }

            // over e press ausentes caem na imagem anterior.
            public void SetImages(Sprite normal, Sprite over, Sprite press)
            {
                _normal = normal;
                _over = over != null ? over : normal;
                _press = press != null ? press : _over;
                Draw();
            }

            void Draw() => _button.style.backgroundImage = new StyleBackground(_down ? _press : _hover ? _over : _normal);
        }

        // Uma barra: o preenchimento em três peças (gzeblue, ou gzered quando baixa) e, no EXP, o trilho (gze_bg), que o
        // fundo não desenha. Sem as três peças, fica a cor do uss.
        sealed class Bar
        {
            readonly VisualElement _fill;
            readonly BasicInfoSkin _skin;
            int _low = -1;

            public Bar(VisualElement block, string name, BasicInfoSkin skin)
            {
                _skin = skin;
                VisualElement bar = block.Q(name + "-bar");
                _fill = bar.Q(name + "-fill");

                // HP e SP não têm peças de trilho no UXML.
                VisualElement track = bar.Q(name + "-track");
                if (track != null && skin != null && ApplyPieces(track, skin.BarTrack))
                    bar.RemoveFromClassList("basic-info__exp-bar--plain");

                SetLow(false);
            }

            public void SetPercent(int percent) => _fill.style.width = Length.Percent(percent);

            public void SetLow(bool low)
            {
                int value = low ? 1 : 0;
                if (value == _low) return;
                _low = value;

                _fill.EnableInClassList(LowClass, low);
                bool skinned = _skin != null && ApplyPieces(_fill, low ? _skin.LowBar : _skin.Bar);
                _fill.EnableInClassList(PlainFillClass, !skinned);
            }

            // Falta alguma peça: nenhuma imagem (false).
            static bool ApplyPieces(VisualElement host, in BasicInfoSkin.BarPieces pieces)
            {
                VisualElement left = host.Q(className: "basic-info__piece--left");
                VisualElement mid = host.Q(className: "basic-info__piece--mid");
                VisualElement right = host.Q(className: "basic-info__piece--right");
                bool complete = pieces.Left != null && pieces.Mid != null && pieces.Right != null;

                left.style.backgroundImage = complete ? new StyleBackground(pieces.Left) : new StyleBackground();
                mid.style.backgroundImage = complete ? new StyleBackground(pieces.Mid) : new StyleBackground();
                right.style.backgroundImage = complete ? new StyleBackground(pieces.Right) : new StyleBackground();
                if (!complete) return false;

                left.style.width = pieces.Left.rect.width;
                mid.style.left = pieces.Left.rect.width;
                mid.style.right = pieces.Right.rect.width;
                right.style.width = pieces.Right.rect.width;
                return true;
            }
        }
    }
}
