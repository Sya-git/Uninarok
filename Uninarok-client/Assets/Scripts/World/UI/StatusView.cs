using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela Atributos na tela (SPEC-0027 FR-1, FR-8, FR-9, FR-11, FR-20; PLAN-0027 4.9). Desenha o
    /// <see cref="StatusWindowModel"/> e avisa por evento os pedidos. A hierarquia vem de StatusWindow.uxml; peça de skin nula:
    /// o estilo simples de Status.uss. Thread principal.
    /// </summary>
    public sealed class StatusView
    {
        public const string WindowId = "status";

        const string PlainBackgroundClass = "status-background--plain";
        const string ExpandedBackgroundClass = "status-background--expanded";
        const string SkinnedRaiseClass = "status-raise--skinned";
        const int AttributeCount = 6;

        static readonly string[] AttributeNames = { "str", "agi", "vit", "int", "dex", "luk" };

        // Posições em _values/_shown: os três textos de cada atributo e depois os de combate.
        const int ValueAt = 0, BonusAt = AttributeCount, CostAt = 2 * AttributeCount, AtkAt = 3 * AttributeCount,
            MatkAt = AtkAt + 1, DefAt = AtkAt + 2, MdefAt = AtkAt + 3, HitAt = AtkAt + 4, FleeAt = AtkAt + 5,
            CriticalAt = AtkAt + 6, AspdAt = AtkAt + 7, PointsAt = AtkAt + 8, TextCount = AtkAt + 9;

        readonly StatusSkin _skin;
        readonly Label[] _texts = new Label[TextCount];
        readonly long[] _shown = new long[TextCount];   // o que cada texto mostra; só formata de novo quando muda
        readonly RaiseButton[] _raise = new RaiseButton[AttributeCount];
        readonly VisualElement _background, _background0, _guildRow, _talentsArea, _talentsLabel;
        readonly Button _talentsToggle;
        readonly Label _guildText;

        StatusWindowModel _model;
        OwnStatus _status;
        OwnAttributes _attributes;
        string _guild = string.Empty;

        int _guildVersion, _shownStatusVersion, _shownAttributesVersion, _shownGuildVersion;

        public StatusView(UiRoot root, StatusSkin skin, StyleSheet style, VisualTreeAsset windowTree)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (windowTree == null) throw new ArgumentNullException(nameof(windowTree));
            _skin = skin;
            WarnMissing(skin);

            Window = new UiWindow(WindowId, "Atributos", root.Skin) { ShowMinimize = true };
            Window.AddToClassList("status-window");
            if (style != null) Window.styleSheets.Add(style);
            Window.MinimizeClicked += OnMinimize;

            VisualElement body = windowTree.CloneTree().Q("status-body");
            Window.Content.Add(body);

            _background = body.Q("status-background");
            _background0 = body.Q("status-background0");
            ApplySprite(_background0, skin != null ? skin.Background0 : null);

            for (int i = 0; i < AttributeCount; i++)
            {
                string attribute = AttributeNames[i];
                _texts[ValueAt + i] = body.Q<Label>("value-" + attribute);
                _texts[BonusAt + i] = body.Q<Label>("bonus-" + attribute);
                _texts[CostAt + i] = body.Q<Label>("cost-" + attribute);

                var kind = (AttributeKind)i;
                Button button = body.Q<Button>("raise-" + attribute);
                button.clicked += () => RaiseRequested?.Invoke(kind);
                _raise[i] = new RaiseButton(button, skin);
            }

            _texts[AtkAt] = body.Q<Label>("combat-atk");
            _texts[MatkAt] = body.Q<Label>("combat-matk");
            _texts[DefAt] = body.Q<Label>("combat-def");
            _texts[MdefAt] = body.Q<Label>("combat-mdef");
            _texts[HitAt] = body.Q<Label>("combat-hit");
            _texts[FleeAt] = body.Q<Label>("combat-flee");
            _texts[CriticalAt] = body.Q<Label>("combat-critical");
            _texts[AspdAt] = body.Q<Label>("combat-aspd");
            _texts[PointsAt] = body.Q<Label>("status-points");
            _guildRow = body.Q("status-guild-row");
            _guildText = body.Q<Label>("status-guild");

            _talentsLabel = body.Q("talents-label");
            _talentsToggle = body.Q<Button>("talents-toggle");
            _talentsArea = body.Q("talents-area");
            _talentsToggle.clicked += OnToggleTalents;
        }

        public UiWindow Window { get; }

        public void Bind(StatusWindowModel model, OwnStatus status, OwnAttributes attributes)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _status = status ?? throw new ArgumentNullException(nameof(status));
            _attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            _shownStatusVersion = _shownAttributesVersion = _shownGuildVersion = -1;
            for (int i = 0; i < TextCount; i++) _shown[i] = long.MinValue;

            Window.Collapsed = model.Collapsed;
            ApplyTalents();
            Refresh();
        }

        /// <summary>Guild do próprio personagem; vazio esconde a linha.</summary>
        public void SetGuild(string name)
        {
            name ??= string.Empty;
            if (name == _guild) return;
            _guild = name;
            _guildVersion++;
        }

        /// <summary>Redesenha o que mudou de versão (senão, só compara inteiros).</summary>
        public void Refresh()
        {
            if (_model == null) return;

            if (_guildVersion != _shownGuildVersion)
            {
                _shownGuildVersion = _guildVersion;
                _guildText.text = _guild;
                Show(_guildRow, _guild.Length > 0);
            }

            if (_status.Version == _shownStatusVersion && _attributes.Version == _shownAttributesVersion) return;
            _shownStatusVersion = _status.Version;
            _shownAttributesVersion = _attributes.Version;
            DrawAttributes();
            DrawCombat();
        }

        /// <summary>Botão <c>+</c> de um atributo (FR-8).</summary>
        public event Action<AttributeKind> RaiseRequested;

        // ---- para os testes ----

        internal Label ValueText(AttributeKind kind) => _texts[ValueAt + (int)kind];
        internal Label BonusText(AttributeKind kind) => _texts[BonusAt + (int)kind];
        internal Label CostText(AttributeKind kind) => _texts[CostAt + (int)kind];
        internal Label AtkText => _texts[AtkAt];
        internal Label MatkText => _texts[MatkAt];
        internal Label DefText => _texts[DefAt];
        internal Label MdefText => _texts[MdefAt];
        internal Label HitText => _texts[HitAt];
        internal Label FleeText => _texts[FleeAt];
        internal Label CriticalText => _texts[CriticalAt];
        internal Label AspdText => _texts[AspdAt];
        internal Label PointsText => _texts[PointsAt];
        internal Label GuildText => _guildText;

        // ---- desenho ----

        void DrawAttributes()
        {
            for (int i = 0; i < AttributeCount; i++)
            {
                var kind = (AttributeKind)i;
                SetNumber(ValueAt + i, _attributes.Base(kind));
                SetBonus(BonusAt + i, _attributes.Bonus(kind));
                SetNumber(CostAt + i, _attributes.Cost(kind));
                _raise[i].SetEnabled(_attributes.CanRaise(kind));
            }
        }

        void DrawCombat()
        {
            SetPair(AtkAt, _status.Atk1, _status.Atk2);
            SetPair(MatkAt, _status.Matk1, _status.Matk2);
            SetPair(DefAt, _status.Def1, _status.Def2);
            SetPair(MdefAt, _status.Mdef1, _status.Mdef2);
            SetNumber(HitAt, _status.Hit);
            SetPair(FleeAt, _status.Flee1, _status.Flee2);
            SetNumber(CriticalAt, _status.Critical);
            SetNumber(AspdAt, StatusFormat.Aspd(_status.Aspd));
            SetNumber(PointsAt, _status.StatusPoints);
        }

        void SetNumber(int at, int value)
        {
            if (Changed(at, value)) _texts[at].text = value.ToString();
        }

        // Com sinal, para não se confundir com o valor ao lado.
        void SetBonus(int at, int value)
        {
            if (Changed(at, value)) _texts[at].text = value < 0 ? value.ToString() : "+" + value;
        }

        void SetPair(int at, int left, int right)
        {
            if (Changed(at, ((long)left << 32) | (uint)right)) _texts[at].text = StatusFormat.Pair(left, right);
        }

        bool Changed(int at, long value)
        {
            if (_shown[at] == value) return false;
            _shown[at] = value;
            return true;
        }

        // A seção Talentos e o fundo que a acompanha (FR-20).
        void ApplyTalents()
        {
            bool expanded = _model.TalentsExpanded;
            Show(_talentsLabel, _model.TalentsEnabled);
            Show(_talentsToggle, _model.TalentsEnabled);
            Show(_talentsArea, expanded);

            Sprite sprite = _skin == null ? null : expanded ? _skin.ExpandedBackground : _skin.Background;
            _background.EnableInClassList(PlainBackgroundClass, sprite == null);
            _background.EnableInClassList(ExpandedBackgroundClass, expanded);
            ApplySprite(_background, sprite);
        }

        // Com imagem, o elemento toma o tamanho dela; sem, vale o do uss.
        static void ApplySprite(VisualElement element, Sprite sprite)
        {
            element.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground();
            element.style.width = sprite != null ? sprite.rect.width : new StyleLength(StyleKeyword.Null);
            element.style.height = sprite != null ? sprite.rect.height : new StyleLength(StyleKeyword.Null);
        }

        static void Show(VisualElement element, bool shown) =>
            element.style.display = shown ? new StyleEnum<DisplayStyle>(StyleKeyword.Null) : DisplayStyle.None;

        // Um LogWarning por peça ausente, uma vez por janela (ela nasce uma vez).
        static void WarnMissing(StatusSkin skin)
        {
            bool has = skin != null;
            Warn(has ? skin.Background : null, "w_statwin_bg");
            Warn(has ? skin.Background0 : null, "statwin0_bg");
            Warn(has ? skin.ExpandedBackground : null, "w_ex_statwin_bg");
            Warn(has ? skin.PlusNormal : null, "btn_plus_normal");
            Warn(has ? skin.PlusOver : null, "btn_plus_over");
            Warn(has ? skin.PlusPress : null, "btn_plus_press");
            Warn(has ? skin.PlusDisable : null, "btn_plus_disable");
        }

        static void Warn(Sprite piece, string source)
        {
            if (piece == null) Debug.LogWarning($"[StatusSkin] Imagem ausente: {source}. Usando o estilo simples.");
        }

        // ---- eventos da janela ----

        void OnMinimize()
        {
            if (_model == null) return;
            _model.ToggleCollapsed();
            Window.Collapsed = _model.Collapsed;
        }

        void OnToggleTalents()
        {
            if (_model == null) return;
            _model.ToggleTalents();
            ApplyTalents();
        }

        // O botão + com as quatro imagens btn_plus_*; sem a normal, fica o estilo do uss. O UiSkin.ApplyStates não serve:
        // não tem a imagem de desativado.
        sealed class RaiseButton
        {
            readonly Button _button;
            readonly Sprite _normal, _over, _press, _disable;
            bool _hover, _down;

            public RaiseButton(Button button, StatusSkin skin)
            {
                _button = button;
                if (skin == null || skin.PlusNormal == null) return;
                _normal = skin.PlusNormal;
                _over = skin.PlusOver != null ? skin.PlusOver : _normal;
                _press = skin.PlusPress != null ? skin.PlusPress : _over;
                _disable = skin.PlusDisable != null ? skin.PlusDisable : _normal;

                button.AddToClassList(SkinnedRaiseClass);
                button.style.width = _normal.rect.width;
                button.style.height = _normal.rect.height;
                button.RegisterCallback<PointerEnterEvent>(_ => { _hover = true; Draw(); });
                button.RegisterCallback<PointerLeaveEvent>(_ => { _hover = false; Draw(); });
                // Trickle down: o Clickable do botão interrompe a propagação no próprio elemento.
                button.RegisterCallback<PointerDownEvent>(evt => { _down = evt.button == 0; Draw(); },
                    TrickleDown.TrickleDown);
                button.RegisterCallback<PointerUpEvent>(_ => { _down = false; Draw(); }, TrickleDown.TrickleDown);
                button.RegisterCallback<PointerCaptureOutEvent>(_ => { _down = false; Draw(); });
                Draw();
            }

            public void SetEnabled(bool enabled)
            {
                _button.SetEnabled(enabled);
                // Desativado não recebe o PointerUp.
                if (!enabled) _down = false;
                Draw();
            }

            void Draw()
            {
                if (_normal == null) return;
                Sprite sprite = !_button.enabledSelf ? _disable : _down ? _press : _hover ? _over : _normal;
                _button.style.backgroundImage = new StyleBackground(sprite);
            }
        }
    }
}
