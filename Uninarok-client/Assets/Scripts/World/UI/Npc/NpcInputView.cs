using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-6, FR-10; PLAN-0028 4.5. A entrada da conversa: o campo do número ou do texto pedido pelo NPC e o botão
    // OK. Arrastável pelo fundo e pela borda, sem título nem X, com a posição lembrada. Enquanto aberta, segura o teclado
    // (os atalhos não respondem ao que se digita). Só repassa o valor confirmado: o Enter é do NpcDialogBinder. Thread
    // principal.
    internal sealed class NpcInputView
    {
        internal const string PositionId = "NpcDialog.Input";
        internal const int NumberMaxLength = 10;
        internal const int TextMaxLength = 70;

        // Onde a caixa começa sem posição lembrada, em unidades do painel: a do menu, que nunca está aberto junto.
        static readonly Vector2 DefaultPosition = new Vector2(40f, 240f);

        readonly UiKeyboard _keyboard;
        readonly VisualElement _box;
        readonly TextField _field;
        readonly NpcButton _ok;
        NpcPrompt _prompt;
        IDisposable _capture;

        // layer: a UiRoot.HudLayer; positions: UiRoot.Positions; keyboard: UiRoot.Keyboard. skin e styles podem ser nulos.
        public NpcInputView(VisualElement layer, IWindowPositionStore positions, UiKeyboard keyboard, NpcSkin skin,
            StyleSheet styles)
        {
            _keyboard = keyboard;
            _box = new VisualElement { name = "npc-input-box" };
            _box.AddToClassList("npc-box");
            _box.AddToClassList("npc-input-box");
            _box.AddToClassList("ui-blocks-world");
            if (styles != null) _box.styleSheets.Add(styles);
            _box.style.display = DisplayStyle.None;

            _field = new TextField { name = "npc-input" };
            _field.AddToClassList("npc-input-box__field");
            _field.RegisterValueChangedCallback(OnValueChanged);
            _box.Add(_field);

            // A linha do botão não pega o ponteiro: o vazio dela é o fundo da caixa, que arrasta.
            var footer = new VisualElement { name = "npc-input-footer", pickingMode = PickingMode.Ignore };
            footer.AddToClassList("npc-box__footer");
            _box.Add(footer);

            _ok = new NpcButton("npc-input-ok", "OK", skin != null ? skin.OkNormal : null,
                skin != null ? skin.OkOver : null, skin != null ? skin.OkPressed : null, Confirm);
            footer.Add(_ok);

            layer.Add(_box);
            _box.AddManipulator(new UiDragMover(_box, PositionId, positions, DefaultPosition));
        }

        public event Action<int> NumberEntered;
        public event Action<string> TextEntered;

        internal VisualElement Box => _box;
        internal TextField Field => _field;
        internal VisualElement OkButton => _ok;

        // Number e Text abrem a caixa; qualquer outro pedido (inclusive o do fim da conversa) a fecha e solta o teclado.
        // O mesmo pedido mantém o que já foi digitado: o modelo também avisa mudanças que não são da entrada.
        public void Refresh(NpcPrompt prompt)
        {
            if (prompt != NpcPrompt.Number && prompt != NpcPrompt.Text) prompt = NpcPrompt.None;
            if (prompt == _prompt) return;

            _prompt = prompt;
            _field.SetValueWithoutNotify(string.Empty);
            if (prompt == NpcPrompt.None)
            {
                // Sem o Blur, o campo escondido continuaria focado e o UiKeyboard, capturado.
                _field.Blur();
                _box.style.display = DisplayStyle.None;
                _capture?.Dispose();
                _capture = null;
                return;
            }

            _field.maxLength = prompt == NpcPrompt.Number ? NumberMaxLength : TextMaxLength;
            _box.style.display = DisplayStyle.Flex;
            _capture ??= _keyboard.Capture();
            _field.Focus();
        }

        // OK (e o Enter): entrega o valor digitado; vazio não envia. O número acima de int.MaxValue é limitado a ele.
        public void Confirm()
        {
            string value = _field.value;
            if (value.Length == 0) return;

            if (_prompt == NpcPrompt.Number) NumberEntered?.Invoke((int)Math.Min(long.Parse(value), int.MaxValue));
            else if (_prompt == NpcPrompt.Text) TextEntered?.Invoke(value);
        }

        // No número, o que não é dígito sai do campo, também quando vem colado.
        void OnValueChanged(ChangeEvent<string> e)
        {
            if (_prompt != NpcPrompt.Number) return;

            string digits = Digits(e.newValue);
            if (digits == e.newValue) return;

            int cursor = Mathf.Clamp(_field.cursorIndex - (e.newValue.Length - digits.Length), 0, digits.Length);
            _field.SetValueWithoutNotify(digits);
            _field.SelectRange(cursor, cursor);
        }

        // Só os dígitos ASCII, até NumberMaxLength.
        static string Digits(string value)
        {
            Span<char> digits = stackalloc char[NumberMaxLength];
            int count = 0;
            for (int i = 0; i < value.Length && count < NumberMaxLength; i++)
                if (value[i] >= '0' && value[i] <= '9') digits[count++] = value[i];
            return new string(digits.Slice(0, count));
        }
    }
}
