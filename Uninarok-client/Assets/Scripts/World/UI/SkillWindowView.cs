using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela de skills em grade (SPEC-0019 FR-1 a FR-7; PLAN-0019 4.5): abas verticais, grade de 7 colunas em pool por aba, rodapé
    /// com os pontos, Aplicar e Resetar, e um tooltip de um só <see cref="Label"/>. Só desenha o <see cref="SkillWindowModel"/> e repassa
    /// os eventos a ele. Thread principal. As células e os rótulos nascem uma vez; <see cref="Refresh"/> só escreve o que mudou.
    /// O modo lista (FR-9, <see cref="Mode"/>) usa as mesmas abas, rodapé e eventos, com <see cref="SkillRowView"/> no lugar das células.
    /// A hierarquia vem de SkillWindow.uxml, SkillCell.uxml e SkillRow.uxml.
    /// </summary>
    public sealed class SkillWindowView
    {
        public const string WindowId = "skills";

        const float TooltipOffsetX = 12f, TooltipOffsetY = 16f;

        sealed class TabPool
        {
            public Tab Tab;
            public ScrollView Scroll;       // a grade
            public ScrollView ListScroll;   // a lista (FR-9)
            public readonly List<SkillCellView> Cells = new List<SkillCellView>(64);
            public readonly List<SkillRowView> Rows = new List<SkillRowView>(64);
        }

        readonly SkillWindowSkin _skin;
        readonly VisualTreeAsset _cellTree, _rowTree;
        readonly SkillIconCache _icons;
        readonly Func<int, string> _names;
        readonly TabView _tabs;
        readonly TabPool[] _pools = new TabPool[3];
        readonly Label _tooltip;
        readonly Label _prefix, _remaining, _pendingText, _total;
        readonly SkillButton _apply, _reset;

        readonly UiIconDrag _drag;

        SkillWindowModel _model;
        SkillWindowMode _mode;
        int _shownVersion = -1, _shownIconVersion = -1;
        bool _tabsReady;

        public SkillWindowView(UiSkin skin, SkillWindowSkin skillSkin, StyleSheet style, VisualTreeAsset windowTree,
            VisualTreeAsset cellTree, VisualTreeAsset rowTree, SkillIconCache icons, Func<int, string> names, UiIconDrag drag = null)
        {
            if (windowTree == null) throw new ArgumentNullException(nameof(windowTree));
            if (cellTree == null) throw new ArgumentNullException(nameof(cellTree));
            if (rowTree == null) throw new ArgumentNullException(nameof(rowTree));
            _drag = drag;
            _skin = skillSkin;
            _cellTree = cellTree;
            _rowTree = rowTree;
            _icons = icons;
            _names = names ?? throw new ArgumentNullException(nameof(names));

            Window = new UiWindow(WindowId, "Habilidades", skin);
            Window.AddToClassList("skill-window");
            if (style != null) Window.styleSheets.Add(style);

            TemplateContainer template = windowTree.CloneTree();
            // Bordas laterais de 3 px (cinza, branco, cinza) do corpo, que o cliente original desenha em código; ficam sob o conteúdo.
            LeftBorder = template.Q("skill-border-left");
            RightBorder = template.Q("skill-border-right");
            _tabs = template.Q<TabView>("skill-tabs");
            // FR-8: o personagem sentado no canto inferior esquerdo; quem o desenha é o SkillWindowPortrait (PLAN-0019 4.8).
            PortraitImage = template.Q<Image>("skill-portrait");
            PortraitImage.scaleMode = ScaleMode.StretchToFill;
            _tooltip = template.Q<Label>("skill-tooltip");
            // O rodapé é o da base (a imagem skill_botbar); os controles ficam por cima dela.
            VisualElement bar = template.Q("skill-footer");

            Window.Content.Add(LeftBorder);
            Window.Content.Add(RightBorder);
            Window.Content.Add(_tabs);
            Window.Content.Add(PortraitImage);
            Window.Content.Add(_tooltip);
            Window.Q("window-footer").Add(bar);

            InitPool(SkillTab.First);
            InitPool(SkillTab.Second);
            InitPool(SkillTab.Etc);
            _tabs.activeTabChanged += OnActiveTabChanged;
            // T7.2: os cabeçalhos ficam fora da borda esquerda; reparentados para a janela, saem da área do TabView (que cortava x < 0).
            TabHeaders = _tabs.Q(className: "unity-tab-view__header-container");
            TabHeaders.AddToClassList("skill-tab-headers");
            Window.Add(TabHeaders);

            _prefix = bar.Q<Label>("skill-points-prefix");
            _remaining = bar.Q<Label>("skill-points-remaining");
            _pendingText = bar.Q<Label>("skill-points-pending");
            _total = bar.Q<Label>("skill-points-total");
            _apply = bar.Q<SkillButton>("skill-apply");
            _reset = bar.Q<SkillButton>("skill-reset");
            _apply.Init(skillSkin, OnApply);
            _reset.Init(skillSkin, OnReset);
            _apply.Enabled = false;
            _reset.Enabled = false;
        }

        public UiWindow Window { get; }

        /// <summary>O arrasto das células e linhas para a barra de atalhos (SPEC-0020 FR-4); nulo: nada arrasta.</summary>
        internal UiIconDrag Drag => _drag;

        // O begin de uma célula ou linha (PLAN-0020 4.5): sem skill ou sem ícone não há o que arrastar (PLAN-0018 4.6).
        internal static (Sprite icon, object payload) DragOf(SkillDragPayload payload, in SkillCell cell, Sprite icon)
        {
            if (cell.SkillId == 0 || icon == null) return default;
            payload.SkillId = cell.SkillId;
            payload.Level = cell.SeparateLevels ? cell.Chosen : cell.Learned;
            return (icon, payload);
        }

        /// <summary>O contêiner dos cabeçalhos das abas, filho direto da janela (T7.2).</summary>
        internal VisualElement TabHeaders { get; }

        internal VisualElement LeftBorder { get; }
        internal VisualElement RightBorder { get; }

        /// <summary>FR-8: onde o personagem da janela é mostrado (a área de 56 × 80, embaixo à esquerda).</summary>
        public Image PortraitImage { get; }

        /// <summary>
        /// FR-9: grade ou lista. A lista troca a grade pelo <see cref="ScrollView"/> de linhas, estreita a janela (o canto superior
        /// esquerdo fica; a base reaplica o Clamp) e esconde o personagem. Pendentes, hover, rodapé e abas são os mesmos.
        /// </summary>
        public SkillWindowMode Mode
        {
            get => _mode;
            set
            {
                if (_mode == value) return;
                _mode = value;
                ApplyMode();
            }
        }

        /// <summary>FR-6: o botão direito sobre uma skill (a janela de descrição é da T4.9).</summary>
        public event Action<int> SkillRightClicked;

        // ---- para os testes ----

        internal string PointsText => _remaining.text + _pendingText.text + _total.text;
        internal string PointsLabel => _prefix.text;
        internal Label Tooltip => _tooltip;
        internal VisualElement ApplyButton => _apply;
        internal VisualElement ResetButton => _reset;
        internal bool ApplyEnabled => _apply.Enabled;
        internal bool ResetEnabled => _reset.Enabled;
        internal SkillTab ActiveTab => (SkillTab)Math.Max(0, _tabs.selectedTabIndex);
        internal VisualElement TabHeader(SkillTab tab) => _pools[(int)tab].Tab.tabHeader;
        internal SkillCellView CellAt(SkillTab tab, int index) => _pools[(int)tab].Cells[index];
        internal int CellsIn(SkillTab tab) => _pools[(int)tab].Cells.Count;
        internal SkillRowView RowAt(SkillTab tab, int index) => _pools[(int)tab].Rows[index];
        internal int RowsIn(SkillTab tab) => _pools[(int)tab].Rows.Count;
        internal ScrollView GridScroll(SkillTab tab) => _pools[(int)tab].Scroll;
        internal ScrollView ListScroll(SkillTab tab) => _pools[(int)tab].ListScroll;

        // ---- números e textos, de tabelas feitas sob demanda (cada valor se aloca uma vez) ----

        static readonly string[] Sps = new string[1000];
        internal static string SpText(int n) => Cached(Sps, n, static v => "Sp : " + v);

        static readonly string[] Numbers = new string[1000];
        static readonly string[] Pluses = new string[1000];
        static readonly string[] Parens = new string[1000];
        static readonly string[] Slashes = new string[1000];

        internal static string Number(int n) => Cached(Numbers, n, static v => v.ToString());
        internal static string Plus(int n) => Cached(Pluses, n, static v => "+" + v);
        internal static string Paren(int n) => Cached(Parens, n, static v => "(" + v + ")");
        internal static string Slash(int n) => Cached(Slashes, n, static v => " / " + v);

        static string Cached(string[] table, int n, Func<int, string> make)
        {
            if (n < 0 || n >= table.Length) return make(n < 0 ? 0 : n);
            return table[n] ??= make(n);
        }

        // ---- montagem ----

        void InitPool(SkillTab tab)
        {
            var pool = new TabPool { Tab = _tabs.Q<Tab>("skill-tab-" + tab) };
            pool.Tab.tabHeader.AddToClassList("skill-tab");
            pool.Scroll = pool.Tab.Q<ScrollView>("skill-grid-" + tab);
            // A lista (FR-9): rolagem vertical com a barra sempre visível, desenhada em USS.
            pool.ListScroll = pool.Tab.Q<ScrollView>("skill-list-" + tab);
            StyleScroller(pool.ListScroll.verticalScroller);
            _pools[(int)tab] = pool;
        }

        // A barra da lista é desenhada em USS (D40, SkillWindow.uss): trilho cinza claro e polegar azul claro; sem as peças scroll0*.
        static void StyleScroller(Scroller scroller) => scroller.AddToClassList("skill-scroller");

        // Escondido, ou o valor do USS (sem o inline).
        static StyleEnum<DisplayStyle> HiddenOrDefault(bool hidden) =>
            hidden ? new StyleEnum<DisplayStyle>(DisplayStyle.None) : new StyleEnum<DisplayStyle>(StyleKeyword.Null);

        void ApplyMode()
        {
            bool list = _mode == SkillWindowMode.List;
            Window.EnableInClassList("skill-window--list", list);
            // O personagem só aparece na grade (decisão do responsável, PLAN-0019 D28).
            PortraitImage.style.display = HiddenOrDefault(list);
            _tooltip.style.display = DisplayStyle.None;
            for (int i = 0; i < _pools.Length; i++)
            {
                _pools[i].Scroll.style.display = HiddenOrDefault(list);
                _pools[i].ListScroll.style.display = list ? DisplayStyle.Flex : DisplayStyle.None;
            }
            _shownVersion = -1;   // redesenha no modo novo
            Refresh();
        }

        public void Bind(SkillWindowModel model)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _shownVersion = -1;
            Refresh();
        }

        /// <summary>Abre a aba (a da classe atual, a cada abertura do binder).</summary>
        public void ShowTab(SkillTab tab)
        {
            if (_model != null && !_model.HasTab(tab)) tab = SkillTab.First;
            if (_tabs.selectedTabIndex != (int)tab) _tabs.selectedTabIndex = (int)tab;
            MarkSelected();
        }

        void OnActiveTabChanged(Tab previous, Tab current) => MarkSelected();

        void MarkSelected()
        {
            int active = _tabs.selectedTabIndex;
            for (int i = 0; i < _pools.Length; i++)
                _pools[i].Tab.tabHeader.EnableInClassList("skill-tab--selected", i == active);
        }

        // ---- desenho ----

        /// <summary>Redesenha se a versão do modelo ou a dos ícones mudou (senão, nada).</summary>
        public void Refresh()
        {
            if (_model == null) return;
            int iconVersion = _icons != null ? _icons.Version : 0;
            if (_model.Version == _shownVersion && iconVersion == _shownIconVersion) return;
            _shownVersion = _model.Version;
            _shownIconVersion = iconVersion;

            for (int t = 0; t < _pools.Length; t++)
            {
                var tab = (SkillTab)t;
                TabPool pool = _pools[t];
                bool has = _model.HasTab(tab);
                pool.Tab.tabHeader.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
                pool.Tab.tabHeader.EnableInClassList("skill-tab--missing", has && _model.TabMissing(tab));
                if (!has) continue;
                if (_mode == SkillWindowMode.List) BindRows(tab, pool);
                else BindTab(tab, pool);
            }
            if (_tabs.selectedTabIndex < 0 || !_model.HasTab((SkillTab)_tabs.selectedTabIndex)) ShowTab(SkillTab.First);
            else if (!_tabsReady) MarkSelected();
            _tabsReady = true;

            BindFooter();
        }

        void BindTab(SkillTab tab, TabPool pool)
        {
            int count = _model.CellCount(tab);
            // O pool só muda quando o número de células muda.
            while (pool.Cells.Count < count)
            {
                SkillCellView cell = _cellTree.CloneTree().Q<SkillCellView>();
                cell.Init(this, _skin, tab, pool.Cells.Count);
                pool.Cells.Add(cell);
                pool.Scroll.contentContainer.Add(cell);
            }
            for (int i = pool.Cells.Count - 1; i >= count; i--)
            {
                pool.Cells[i].RemoveFromHierarchy();
                pool.Cells.RemoveAt(i);
            }

            for (int i = 0; i < count; i++)
            {
                ref readonly SkillCell c = ref _model.Cell(tab, i);
                Sprite icon = null;
                string name = null;
                if (c.SkillId != 0)
                {
                    if (_icons != null) _icons.TryGet(c.SkillId, out icon);
                    name = _names(c.SkillId);
                }
                pool.Cells[i].Bind(in c, name, icon, _model.CanStep(tab, i, -1), _model.CanStep(tab, i, 1));
            }
        }

        // FR-9: uma linha por skill da aba (RowCount); o pool só muda quando o número de linhas muda.
        void BindRows(SkillTab tab, TabPool pool)
        {
            int count = _model.RowCount(tab);
            while (pool.Rows.Count < count)
            {
                SkillRowView row = _rowTree.CloneTree().Q<SkillRowView>();
                row.Init(this, _skin, tab);
                pool.Rows.Add(row);
                pool.ListScroll.contentContainer.Add(row);
            }
            for (int i = pool.Rows.Count - 1; i >= count; i--)
            {
                pool.Rows[i].RemoveFromHierarchy();
                pool.Rows.RemoveAt(i);
            }
            for (int i = 0; i < count; i++) pool.Rows[i].Bind(_model, tab, _model.RowCell(tab, i));
        }

        internal string NameOf(int skillId) => _names(skillId);

        internal Sprite IconOf(int skillId)
        {
            Sprite icon = null;
            _icons?.TryGet(skillId, out icon);
            return icon;
        }

        // Sem pendentes: "Pontos de Habilidade: N". Com pendentes: "restantes(pendentes) / total", os pendentes em vermelho (FR-3).
        void BindFooter()
        {
            int pending = _model.PendingTotal;
            if (pending > 0)
            {
                SetText(_remaining, Number(_model.Remaining));
                SetText(_pendingText, Paren(pending));
                SetText(_total, Slash(_model.SkillPoints));
            }
            else
            {
                SetText(_remaining, Number(_model.SkillPoints));
                SetText(_pendingText, string.Empty);
                SetText(_total, string.Empty);
            }
            _apply.Enabled = _model.CanApply;
            _reset.Enabled = pending > 0 && !_model.Applying;
        }

        static void SetText(Label label, string text)
        {
            if (label.text != text) label.text = text;
        }

        // ---- eventos das células e dos botões ----

        internal void CellClicked(SkillTab tab, int index, int clickCount)
        {
            if (_model == null) return;
            _model.Click(tab, index);
            if (clickCount == 2) _model.Use(tab, index);   // FR-5: os dois cliques somam; o segundo também usa
            Refresh();
        }

        internal void CellStepped(SkillTab tab, int index, int delta)
        {
            if (_model == null) return;
            _model.Step(tab, index, delta);
            Refresh();
        }

        internal void CellRightClicked(int skillId) => SkillRightClicked?.Invoke(skillId);

        internal void CellEntered(SkillTab tab, int index, Vector3 position)
        {
            if (_model == null) return;
            _model.Hover(tab, index);
            int id = _model.Cell(tab, index).SkillId;   // do modelo: vale para a célula da grade e para a linha da lista
            if (id != 0)
            {
                string name = _names(id);
                if (_tooltip.text != name) _tooltip.text = name;
                MoveTooltip(position);
                _tooltip.style.display = DisplayStyle.Flex;
            }
            Refresh();
        }

        internal void CellMoved(Vector3 position)
        {
            if (_tooltip.style.display == DisplayStyle.Flex) MoveTooltip(position);
        }

        internal void CellLeft(SkillTab tab, int index)
        {
            if (_model == null) return;
            _tooltip.style.display = DisplayStyle.None;
            _model.Hover(tab, -1);
            Refresh();
        }

        void MoveTooltip(Vector3 panelPosition)
        {
            Vector2 local = Window.Content.WorldToLocal(panelPosition);
            _tooltip.style.left = local.x + TooltipOffsetX;
            _tooltip.style.top = local.y + TooltipOffsetY;
        }

        void OnApply()
        {
            if (_model == null || !_model.CanApply) return;
            _model.Apply();
            Refresh();
        }

        void OnReset()
        {
            if (_model == null || !_reset.Enabled) return;
            _model.ResetPending();
            Refresh();
        }
    }
}
