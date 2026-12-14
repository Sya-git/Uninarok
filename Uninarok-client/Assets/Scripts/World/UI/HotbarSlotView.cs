using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Um slot da barra de atalhos (SPEC-0020 FR-3; PLAN-0020 4.4, 4.6): ícone, os véus de delay e de cooldown (dois elementos que
    /// se somam) e o nível da skill ou a quantidade do item (SPEC-0026 FR-19). Os elementos nascem uma vez; <see cref="Bind"/> só escreve o que mudou.
    /// </summary>
    public sealed class HotbarSlotView : VisualElement
    {
        readonly VisualElement _icon;
        readonly VisualElement _delay;
        readonly VisualElement _cooldown;
        readonly Label _level;
        Sprite _shownSprite;

        internal HotbarSlotView(int index, Action<int> clicked, Action<int> rightPressed,
            Action<int, Vector2> entered, Action left)
        {
            Index = index;
            name = "hotbar-slot-" + index;
            AddToClassList("hotbar-slot");

            _icon = Part("hotbar-slot__icon", new VisualElement());
            _delay = Part("hotbar-slot__delay", new VisualElement());
            _cooldown = Part("hotbar-slot__cooldown", new VisualElement());
            _level = Part("hotbar-slot__level", new Label());
            _icon.style.display = DisplayStyle.None;
            _delay.style.display = DisplayStyle.None;
            _cooldown.style.display = DisplayStyle.None;

            RegisterCallback<ClickEvent>(evt => { if (evt.button == 0) clicked(Index); });
            RegisterCallback<PointerDownEvent>(evt => { if (evt.button == 1) rightPressed(Index); });
            // Ponteiro capturado: há um arrasto em curso, sem tooltip (PLAN-0020 4.7). O pressedButtons do PointerEnter não serve: no
            // arrasto ele chega zerado.
            RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (panel.GetCapturingElement(evt.pointerId) == null) entered(Index, evt.position);
            });
            RegisterCallback<PointerLeaveEvent>(_ => left());
        }

        internal int Index { get; }
        internal VisualElement Icon => _icon;
        internal VisualElement DelayVeil => _delay;
        internal VisualElement CooldownVeil => _cooldown;
        internal Label LevelLabel => _level;

        T Part<T>(string cls, T element) where T : VisualElement
        {
            element.AddToClassList(cls);
            element.pickingMode = PickingMode.Ignore;
            Add(element);
            return element;
        }

        /// <summary>Põe o estado do slot; <paramref name="icon"/> nulo: a skill ou o item ainda não tem ícone carregado.</summary>
        internal void Bind(in HotbarSlot slot, Sprite icon)
        {
            if (slot.Look == HotbarSlotLook.Empty) icon = null;
            if (!ReferenceEquals(icon, _shownSprite))
            {
                _shownSprite = icon;
                _icon.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground();
            }
            SetDisplay(_icon, icon != null);
            // FR-3: skill não mais aprendida em cinza, sem nível (o mesmo tratamento da janela de skills, PLAN-0019 D16); o item
            // que acabou também fica cinza, com 0 (SPEC-0026 FR-19).
            _icon.EnableInClassList("hotbar-slot__icon--unlearned",
                slot.Look == HotbarSlotLook.NotLearned || slot.Look == HotbarSlotLook.ItemMissing);
            SetDisplay(_delay, slot.GlobalDelay);
            SetDisplay(_cooldown, slot.Cooldown);

            string level = slot.Look == HotbarSlotLook.Ready ? SkillWindowView.Number(slot.Level)
                : slot.ItemId != 0 ? SkillWindowView.Number(slot.Amount) : string.Empty;
            if (_level.text != level) _level.text = level;
        }

        static void SetDisplay(VisualElement element, bool on)
        {
            DisplayStyle want = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != want) element.style.display = want;
        }
    }
}
