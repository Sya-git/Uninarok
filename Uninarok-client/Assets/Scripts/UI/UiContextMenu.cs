using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    /// <summary>Uma opção do <see cref="UiContextMenu"/>.</summary>
    public readonly struct UiMenuItem
    {
        public UiMenuItem(string text, Action run, bool isChecked = false, bool enabled = true, bool isSelected = false)
        {
            Text = text;
            Run = run;
            IsChecked = isChecked;
            Enabled = enabled;
            IsSelected = isSelected;
        }

        internal string Text { get; }
        internal Action Run { get; }
        internal bool IsChecked { get; }
        internal bool Enabled { get; }
        /// <summary>A opção que vale agora numa lista de valores: sai com o fundo destacado.</summary>
        internal bool IsSelected { get; }
    }

    // SPEC-0022 FR-6, FR-35, FR-36; PLAN-0022 4.6. O menu de contexto, um só por vez, no Overlay do UiRoot. Atrás dele fica um
    // fundo transparente de tela inteira: o clique fora só fecha o menu. A moldura vem de Assets/UI/Window/ContextMenu.uxml e o estilo de
    // Assets/UI/Window.uss, posto num ancestral. Thread principal.
    [AutoStaticsCleanup]
    public static partial class UiContextMenu
    {
        static VisualElement s_overlay;
        // Assets/UI/Window/ContextMenu.uxml.
        static VisualTreeAsset s_template;
        // Nulos com o menu fechado.
        static VisualElement s_backdrop;
        static VisualElement s_menu;
        static int s_closedFrame = -1;

        // O aperto que fecha o menu ainda pode ser lido neste frame por quem lê o mouse direto (o mundo e a câmera), já sem o
        // fundo na tela: o UiRoot.IsOverUi vale até o fim do frame.
        internal static bool ClosedThisFrame => s_closedFrame == Time.frameCount;

        /// <summary>Abre em <paramref name="panelPosition"/> (coordenadas do painel), puxado para dentro da tela.</summary>
        public static void Show(Vector2 panelPosition, IReadOnlyList<UiMenuItem> items) => Open(panelPosition, items, false, 0f);

        /// <summary>
        /// A lista de um campo na beira de baixo da tela: a base dela fica em <paramref name="panelPosition"/>, com pelo menos
        /// <paramref name="minWidth"/> de largura.
        /// </summary>
        public static void ShowAbove(Vector2 panelPosition, float minWidth, IReadOnlyList<UiMenuItem> items) =>
            Open(panelPosition, items, true, minWidth);

        static void Open(Vector2 panelPosition, IReadOnlyList<UiMenuItem> items, bool above, float minWidth)
        {
            Hide();
            if (s_overlay == null || s_template == null || items == null || items.Count == 0) return;

            TemplateContainer template = s_template.CloneTree();
            VisualElement backdrop = template.Q("context-menu-backdrop");
            backdrop.RegisterCallback<PointerDownEvent>(evt =>
            {
                evt.StopPropagation();
                Hide();
            });

            VisualElement menu = template.Q("context-menu");
            for (int i = 0; i < items.Count; i++) menu.Add(CreateItem(items[i]));

            Vector2 at = s_overlay.WorldToLocal(panelPosition);
            menu.style.left = at.x;
            menu.style.top = at.y;
            if (minWidth > 0f) menu.style.minWidth = minWidth;
            // O tamanho só existe depois do layout.
            VisualElement overlay = s_overlay;
            menu.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                Vector2 wanted = above ? new Vector2(at.x, at.y - menu.layout.height) : at;
                Vector2 inside = UiWindowManager.Clamp(wanted, menu.layout.size, overlay.layout.size);
                menu.style.left = inside.x;
                menu.style.top = inside.y;
            });

            overlay.Add(backdrop);
            overlay.Add(menu);
            s_backdrop = backdrop;
            s_menu = menu;
        }

        public static void Hide()
        {
            if (s_menu == null) return;

            s_menu.RemoveFromHierarchy();
            s_backdrop.RemoveFromHierarchy();
            s_menu = null;
            s_backdrop = null;
            s_closedFrame = Time.frameCount;
        }

        // O Esc: false quando não há menu aberto.
        internal static bool TryEscape()
        {
            if (s_menu == null) return false;

            Hide();
            return true;
        }

        internal static void Attach(VisualElement overlay, VisualTreeAsset template)
        {
            Hide();
            s_overlay = overlay;
            s_template = template != null ? template : throw new ArgumentNullException(nameof(template));
        }

        internal static void Detach(VisualElement overlay)
        {
            if (s_overlay != overlay) return;

            Hide();
            s_overlay = null;
            s_template = null;
        }

        // Sem foco, para não tirar o de um campo de texto. Sem rich text: a opção pode trazer nome vindo do servidor.
        static Button CreateItem(UiMenuItem item)
        {
            Action run = item.Run;
            var button = new Button(() =>
            {
                // Fechado antes da ação, que pode abrir outro menu.
                Hide();
                run?.Invoke();
            }) { text = item.Text, focusable = false, enableRichText = false };
            button.AddToClassList("ui-context-menu__item");
            if (item.IsChecked) button.AddToClassList("ui-context-menu__item--checked");
            if (item.IsSelected) button.AddToClassList("ui-context-menu__item--selected");
            button.SetEnabled(item.Enabled);
            return button;
        }
    }
}
