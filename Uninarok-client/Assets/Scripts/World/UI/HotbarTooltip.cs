using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// O tooltip da barra de atalhos (SPEC-0020 FR-12; PLAN-0020 4.7 e D11): um só <see cref="Label"/> de até três linhas na
    /// camada acima das janelas, junto do cursor e dentro da tela. O texto só é montado no <see cref="Show"/>.
    /// </summary>
    public sealed class HotbarTooltip
    {
        const float OffsetX = 12f, OffsetY = 16f, Gap = 4f;

        readonly VisualElement _overlay;
        readonly Label _label;
        Vector2 _pointer;   // no painel

        public HotbarTooltip(VisualElement overlay)
        {
            _overlay = overlay ?? throw new ArgumentNullException(nameof(overlay));
            _label = new Label { name = "hotbar-tooltip", pickingMode = PickingMode.Ignore, enableRichText = false };
            _label.AddToClassList("hotbar-tooltip");
            _label.style.display = DisplayStyle.None;
            // O tamanho só existe depois do layout: a posição é refeita com ele.
            _label.RegisterCallback<GeometryChangedEvent>(_ => Place());
            overlay.Add(_label);
        }

        internal Label Label => _label;

        public void Show(int index, in HotbarSlot slot, string name, Vector2 panelPosition)
        {
            string text = Text(HotbarModel.KeyLabel(index), in slot, name);
            if (text == null)
            {
                Hide();
                return;
            }

            _label.text = text;
            _pointer = panelPosition;
            _label.style.display = DisplayStyle.Flex;
            Place();
        }

        public void Hide() => _label.style.display = DisplayStyle.None;

        // Atalho, nome completo e nível com SP; nulo: nada a mostrar (slot extra vazio). Skill não aprendida: sem a linha do nível.
        static string Text(string key, in HotbarSlot slot, string name)
        {
            if (slot.Look == HotbarSlotLook.Empty) return key;

            string text = key == null ? name : key + "\n" + name;
            if (slot.Look != HotbarSlotLook.Ready) return text;

            text += "\nUse Lv " + SkillWindowView.Number(slot.Level);
            return slot.Sp < 0 ? text : text + " (Sp.: " + SkillWindowView.Number(slot.Sp) + ")";
        }

        // Abaixo e à direita do cursor; sem espaço embaixo, acima dele; nunca para fora da tela.
        void Place()
        {
            Vector2 at = _overlay.WorldToLocal(_pointer);
            Vector2 size = _label.layout.size;
            Vector2 area = _overlay.layout.size;
            float x = at.x + OffsetX;
            float y = at.y + OffsetY;
            // Comparações com NaN (sem layout ainda) são falsas.
            if (x + size.x > area.x) x = Mathf.Max(0f, area.x - size.x);
            if (y + size.y > area.y) y = Mathf.Max(0f, at.y - size.y - Gap);
            _label.style.left = x;
            _label.style.top = y;
        }
    }
}
