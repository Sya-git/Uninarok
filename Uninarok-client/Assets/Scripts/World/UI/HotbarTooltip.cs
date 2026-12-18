using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// O tooltip da barra de atalhos (SPEC-0020 FR-12; PLAN-0020 4.7 e D11; itens: SPEC-0026 FR-20): um só <see cref="Label"/> de até três linhas na
    /// camada acima das janelas, junto do cursor e dentro da tela. O texto só é montado no <c>Show</c> do slot da barra; o
    /// inventário (SPEC-0026 FR-8) reaproveita o posicionamento com o texto pronto. O Label vem de HotbarTooltip.uxml.
    /// </summary>
    public sealed class HotbarTooltip
    {
        const float OffsetX = 12f, OffsetY = 16f, Gap = 4f;

        readonly VisualElement _overlay;
        readonly Label _label;
        Vector2 _pointer;   // no painel

        /// <param name="label">a instância de HotbarTooltip.uxml na árvore da tela; passa para a <paramref name="overlay"/></param>
        public HotbarTooltip(Label label, VisualElement overlay)
        {
            _label = label ?? throw new ArgumentNullException(nameof(label));
            _overlay = overlay ?? throw new ArgumentNullException(nameof(overlay));
            _label.style.display = DisplayStyle.None;
            // O tamanho só existe depois do layout: a posição é refeita com ele.
            _label.RegisterCallback<GeometryChangedEvent>(_ => Place());
            overlay.Add(_label);
        }

        internal Label Label => _label;

        /// <param name="key">o rótulo da tecla do slot (<c>KeyBindings.Label</c>); nulo: sem linha de tecla (extras)</param>
        public void Show(string key, in HotbarSlot slot, string name, Vector2 panelPosition) =>
            Show(Text(key, in slot, name), panelPosition);

        /// <summary>Um texto pronto junto do ponto do painel; nulo: esconde.</summary>
        public void Show(string text, Vector2 panelPosition)
        {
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

        // Atalho, nome e nível com SP (skill) ou quantidade (item); nulo: nada a mostrar (slot extra vazio). Skill não aprendida:
        // sem a linha do nível.
        static string Text(string key, in HotbarSlot slot, string name)
        {
            if (slot.SkillId == 0 && slot.ItemId == 0) return key;   // vazio

            // Sem atalho (extras) ou sem nome (dados de item ainda não carregados), a linha não existe.
            string text = key == null ? name : name == null ? key : key + "\n" + name;
            if (slot.ItemId != 0)
            {
                string quantity = "Quantidade: " + SkillWindowView.Number(slot.Amount);
                return text == null ? quantity : text + "\n" + quantity;
            }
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
