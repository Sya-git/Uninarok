using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela Bônus de Equip (SPEC-0027 FR-12 a FR-14; PLAN-0027 4.7, D18), só layout: oito abas verticais e uma lista sempre
    /// vazia. A hierarquia vem de EquipBonusWindow.uxml; peça de skin nula: o estilo simples de Equipment.uss. Quem a põe no
    /// gerenciador de janelas, abre e fecha é o dono; a posição é lembrada pela base. Thread principal.
    /// </summary>
    public sealed class EquipBonusView : IDisposable
    {
        public const string WindowId = "equipment.bonus";
        public const int TabCount = 8;   // Tud, Atb, Bon, Bat, Efe, Raç, Hab, Etc

        const string BodyPlainClass = "equipbonus-body--plain";
        const string TabPlainClass = "equipbonus-tab--plain";
        const string HandlePlainClass = "equipbonus-resize--plain";
        const string TabOnClass = "tab--on";
        const string TabOffClass = "tab--off";

        const float TabHeight = 34f;        // .equipbonus-tab em Equipment.uss
        const float PlainTitleHeight = 20f; // .ui-window__title em Window.uss

        readonly UiRoot _root;
        readonly EquipBonusSkin _skin;
        readonly IEquipBonusPrefs _prefs;
        readonly VisualElement[] _tabs = new VisualElement[TabCount];
        readonly VisualElement _handle;
        readonly UiResizer _resizer;

        Vector2Int _size;
        bool _sizeChanged;   // o arrasto mudou o tamanho e ele ainda não foi gravado

        public EquipBonusView(UiRoot root, EquipBonusSkin skin, UiSkin uiSkin, StyleSheet style,
            VisualTreeAsset windowTree, IEquipBonusPrefs prefs)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (windowTree == null) throw new ArgumentNullException(nameof(windowTree));
            _root = root;
            _skin = skin;
            _prefs = prefs ?? throw new ArgumentNullException(nameof(prefs));
            WarnMissing(skin);

            Window = new UiWindow(WindowId, "Bônus de Equip", uiSkin) { ShowMinimize = false };
            Window.AddToClassList("equipbonus-window");
            if (style != null) Window.styleSheets.Add(style);

            VisualElement body = windowTree.CloneTree().Q("equipbonus-body");
            Window.Content.Add(body);

            if (skin != null && skin.Background != null)
            {
                body.RemoveFromClassList(BodyPlainClass);
                body.style.backgroundImage = new StyleBackground(skin.Background);
            }

            for (int i = 0; i < TabCount; i++) InitTab(body, i);
            SelectTab(0);

            // Sempre vazia (FR-13): é o contêiner da lista futura (PLAN-0027 D7).
            ListView list = body.Q<ListView>("equipbonus-list");
            list.makeItem = () => new Label();
            list.itemsSource = new List<string>();

            _handle = body.Q("equipbonus-resize");
            if (skin != null && skin.ResizeHandle != null)
            {
                _handle.RemoveFromClassList(HandlePlainClass);
                _handle.style.backgroundImage = new StyleBackground(skin.ResizeHandle);
            }

            // Sem tamanho lembrado: o do fundo, mas com altura para as oito abas inteiras, que é também a mínima (D18).
            bool hasBackground = skin != null && skin.Background != null;
            int width = hasBackground ? Mathf.RoundToInt(skin.Background.rect.width) : PlayerPrefsEquipBonusPrefs.MinWidth;
            int tabsHeight = Mathf.CeilToInt(TitleHeight(uiSkin) + TabCount * TabHeight);
            int height = hasBackground ? Mathf.Max(Mathf.RoundToInt(skin.Background.rect.height), tabsHeight) : tabsHeight;

            var min = new Vector2Int(PlayerPrefsEquipBonusPrefs.MinWidth,
                Mathf.Max(PlayerPrefsEquipBonusPrefs.MinHeight, height));
            var max = new Vector2Int(PlayerPrefsEquipBonusPrefs.MaxWidth, PlayerPrefsEquipBonusPrefs.MaxHeight);

            int savedWidth = prefs.Width;
            int savedHeight = prefs.Height;
            ApplySize(new Vector2Int(
                savedWidth > 0 ? Mathf.Clamp(savedWidth, min.x, max.x) : width,
                savedHeight > 0 ? Mathf.Clamp(savedHeight, min.y, max.y) : height));

            _resizer = new UiResizer(Vector2.one, min, max, () => _size, OnResized);
            _handle.AddManipulator(_resizer);
            // Grava só no fim do arrasto, e não a cada pixel.
            _handle.RegisterCallback<PointerUpEvent>(_ => SaveSize());
            _handle.RegisterCallback<PointerCaptureOutEvent>(_ => SaveSize());
        }

        public UiWindow Window { get; }

        /// <summary>0 = Tud; não é lembrada.</summary>
        public int SelectedTab { get; private set; }

        public void SelectTab(int tab)
        {
            if (tab < 0 || tab >= TabCount) throw new ArgumentOutOfRangeException(nameof(tab));
            SelectedTab = tab;
            for (int i = 0; i < TabCount; i++) ApplyTab(i);
        }

        public void Dispose()
        {
            _handle.RemoveManipulator(_resizer);
            _root.Windows?.Close(Window);
            Window.RemoveFromHierarchy();
        }

        void InitTab(VisualElement body, int index)
        {
            VisualElement tab = body.Q("tab-" + index);
            _tabs[index] = tab;
            if (HasTabImages(_skin, index)) tab.RemoveFromClassList(TabPlainClass);
            tab.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0) SelectTab(index);
            });
        }

        void ApplyTab(int index)
        {
            bool on = index == SelectedTab;
            VisualElement tab = _tabs[index];
            tab.EnableInClassList(TabOnClass, on);
            tab.EnableInClassList(TabOffClass, !on);
            if (HasTabImages(_skin, index))
                tab.style.backgroundImage = new StyleBackground(on ? _skin.TabOn[index] : _skin.TabOff[index]);
        }

        void OnResized(Vector2Int size)
        {
            ApplySize(size);
            _sizeChanged = true;
        }

        void ApplySize(Vector2Int size)
        {
            _size = size;
            Window.style.width = size.x;
            Window.style.height = size.y;
        }

        void SaveSize()
        {
            if (!_sizeChanged) return;
            _sizeChanged = false;
            _prefs.Width = _size.x;
            _prefs.Height = _size.y;
        }

        // A barra de título com imagens tem a altura da peça do meio (UiSkin.ApplyStrip).
        static float TitleHeight(UiSkin skin) =>
            skin != null && skin.TitleLeft != null && skin.TitleMid != null && skin.TitleRight != null
                ? skin.TitleMid.rect.height
                : PlainTitleHeight;

        static bool HasTabImages(EquipBonusSkin skin, int index) =>
            skin != null && skin.TabOn[index] != null && skin.TabOff[index] != null;

        static void WarnMissing(EquipBonusSkin skin)
        {
            if (skin == null || skin.Background == null) Warn("bg");
            for (int i = 0; i < TabCount; i++)
                if (!HasTabImages(skin, i)) Warn("tab-" + i);
            if (skin == null || skin.ResizeHandle == null) Warn("btn_comparison_resize");
        }

        static void Warn(string source) =>
            Debug.LogWarning($"[EquipBonus] Imagem ausente: {source}. Usando o estilo simples.");
    }
}
