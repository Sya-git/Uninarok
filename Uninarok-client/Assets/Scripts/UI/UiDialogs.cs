using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0023 FR-16, FR-18; PLAN-0023 4.6. Caixas de diálogo modais; só a do topo responde. O estilo vem de
    // Assets/UI/Window.uss, posto num ancestral.
    public sealed class UiDialogs
    {
        // Enter: o diálogo passa na frente de todos.
        const int SubmitPriority = 0;

        readonly VisualElement _layer;
        readonly UiKeyboard _keyboard;
        readonly Func<int> _frameCount;
        readonly VisualTreeAsset _template;
        readonly List<Dialog> _open = new List<Dialog>();
        int _closedFrame = -1;

        // layer: onde os diálogos empilham (ModalLayer); frameCount: frame atual; template: Assets/UI/Window/Dialog.uxml.
        internal UiDialogs(VisualElement layer, UiKeyboard keyboard, Func<int> frameCount, VisualTreeAsset template)
        {
            _layer = layer;
            _template = template != null ? template : throw new ArgumentNullException(nameof(template));
            _keyboard = keyboard;
            _frameCount = frameCount;
            keyboard.Submit.Register(SubmitPriority, () => Answer(true));
        }

        // SPEC-0023 FR-21: clique num botão de diálogo (não vale para Enter e Esc). Quem toca o som é quem assina: este
        // assembly não referencia o de áudio.
        public event Action ButtonClicked;

        public bool IsOpen => _open.Count > 0;

        // O fechamento vale até o fim do frame, para a tecla que fechou o diálogo não acionar outra coisa.
        public bool BlocksInput => IsOpen || _closedFrame == _frameCount();

        public void Message(string text, Action ok = null)
        {
            // Com um botão só, o Esc vale como o OK: o aviso de queda sempre leva ao login (FR-18).
            var dialog = new Dialog { Ok = ok, Cancel = ok };
            Build(dialog, text);
            AddButton(dialog, "OK", true);
            Open(dialog);
        }

        public void Confirm(string text, Action ok, Action cancel = null)
        {
            var dialog = new Dialog { Ok = ok, Cancel = cancel };
            Build(dialog, text);
            AddButton(dialog, "OK", true);
            AddButton(dialog, "Cancelar", false);
            Open(dialog);
        }

        public void Input(string prompt, bool password, int maxLength, Action<string> ok, Action cancel = null)
        {
            var dialog = new Dialog { OkText = ok, Cancel = cancel };
            OpenField(dialog, prompt, new TextField { isPasswordField = password, maxLength = maxLength });
        }

        // SPEC-0026 FR-11; PLAN-0026 4.5. Quantidade já preenchida com o total; confirma com o valor preso em 1..max.
        // SPEC-0029 FR-4; PLAN-0029 4.7. initial (null = max) é o valor com que o campo nasce, preso em 1..max.
        // SPEC-0029 FR-4: label (nome do item) troca o título "Quantidade" e dá a caixa pequena da loja, com o valor selecionado;
        // showCancel falso deixa só o OK (o Esc continua cancelando). Sem os dois, nada muda.
        public void Amount(int max, Action<int> ok, Action cancel, int? initial = null, string label = null, bool showCancel = true)
        {
            var dialog = new Dialog
            {
                // Vazio e 0 não confirmam: o diálogo continua aberto.
                CanAccept = text => ParseAmount(text) > 0,
                OkText = text => ok?.Invoke((int)Math.Min(ParseAmount(text), max)),
                Cancel = cancel,
            };
            // 10 dígitos: acima de max o valor é preso, não cortado, e ainda cabe num long.
            var field = new TextField { maxLength = 10 };
            int start = initial.HasValue ? Math.Max(1, Math.Min(initial.Value, max)) : max;
            field.SetValueWithoutNotify(start.ToString(CultureInfo.InvariantCulture));
            field.RegisterValueChangedCallback(evt => KeepDigits(field, evt.newValue));
            bool compact = label != null;
            if (compact) field.selectAllOnFocus = true;
            OpenField(dialog, compact ? label : "Quantidade", field, showCancel, compact);
        }

        public bool TryEscape() => Answer(false);

        // SPEC-0024 plano §9: identifica o diálogo do topo (null sem diálogo), para quem precisa saber se o seu ainda é o topo.
        public object Top => _open.Count > 0 ? _open[_open.Count - 1] : null;

        // Fecha o diálogo identificado por Top, esteja onde estiver na pilha, sem chamar callbacks. Ignora um que já fechou.
        public void Dismiss(object handle)
        {
            if (handle is Dialog dialog && _open.Contains(dialog))
            {
                Close(dialog);
                FocusTop();
            }
        }

        // Sem chamar callbacks: usado quando a sessão que abriu os diálogos acabou.
        public void CloseAll()
        {
            while (IsOpen) Close(_open[_open.Count - 1]);
        }

        // Responde o diálogo do topo; false se não há diálogo.
        bool Answer(bool accepted)
        {
            if (!IsOpen) return false;

            Dialog dialog = _open[_open.Count - 1];
            // Lido antes de fechar, que zera o campo.
            string text = dialog.Field?.value;
            // Resposta recusada ainda consome a tecla.
            if (accepted && dialog.CanAccept != null && !dialog.CanAccept(text)) return true;
            // Fechado antes do callback, que pode abrir outro diálogo.
            Close(dialog);
            FocusTop();

            if (!accepted) dialog.Cancel?.Invoke();
            else if (dialog.Field != null) dialog.OkText?.Invoke(text);
            else dialog.Ok?.Invoke();
            return true;
        }

        void OpenField(Dialog dialog, string prompt, TextField field, bool showCancel = true, bool compact = false)
        {
            Build(dialog, prompt);
            dialog.Field = field;
            field.AddToClassList("ui-dialog__field");
            if (compact) dialog.Box.AddToClassList("ui-dialog__box--compact");
            dialog.Box.Insert(1, field);
            AddButton(dialog, "OK", true);
            if (showCancel) AddButton(dialog, "Cancelar", false);
            Open(dialog);
        }

        // -1 se o texto não é um número só de dígitos.
        static long ParseAmount(string text) =>
            long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long value) ? value : -1;

        static void KeepDigits(TextField field, string text)
        {
            var digits = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c >= '0' && c <= '9') digits.Append(c);
            }

            if (digits.Length != text.Length) field.SetValueWithoutNotify(digits.ToString());
        }

        void Open(Dialog dialog)
        {
            dialog.Capture = _keyboard.Capture();
            _open.Add(dialog);
            _layer.Add(dialog.Root);
            FocusTop();
        }

        void Close(Dialog dialog)
        {
            // FR-16: o campo não fica com o texto digitado.
            dialog.Field?.SetValueWithoutNotify(string.Empty);
            _open.Remove(dialog);
            dialog.Root.RemoveFromHierarchy();
            dialog.Capture.Dispose();
            _closedFrame = _frameCount();
        }

        // Tira o foco do que está atrás: sem isso, a digitação continuaria indo para lá.
        void FocusTop()
        {
            if (!IsOpen) return;

            Dialog dialog = _open[_open.Count - 1];
            if (dialog.Field != null) dialog.Field.Focus();
            else dialog.Box.Focus();
        }

        // A raiz (Dialog.uxml) cobre a camada inteira e pega o ponteiro: nada atrás do diálogo recebe clique.
        void Build(Dialog dialog, string text)
        {
            dialog.Root = _template.CloneTree().Q("dialog");
            // O Tab não leva o foco para fora do diálogo.
            dialog.Root.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                evt.StopPropagation();
                dialog.Root.focusController?.IgnoreEvent(evt);
            }, TrickleDown.TrickleDown);

            dialog.Box = dialog.Root.Q("dialog-box");
            dialog.Box.Q<Label>("dialog-text").text = text;
            dialog.Buttons = dialog.Box.Q("dialog-buttons");
        }

        // Sem foco: o Enter chega só pela pilha do Submit, e não também como clique do botão focado.
        // Sem skin: a imagem de btn_close traz o próprio texto.
        void AddButton(Dialog dialog, string text, bool accepted)
        {
            var button = new Button(() =>
            {
                ButtonClicked?.Invoke();
                Answer(accepted);
            }) { text = text, focusable = false };
            UiSkin.ApplyButton(button, null);
            dialog.Buttons.Add(button);
        }

        sealed class Dialog
        {
            public VisualElement Root;
            public VisualElement Box;
            public VisualElement Buttons;
            public TextField Field;
            public Action Ok;
            public Action<string> OkText;
            public Func<string, bool> CanAccept;
            public Action Cancel;
            public IDisposable Capture;
        }
    }
}
