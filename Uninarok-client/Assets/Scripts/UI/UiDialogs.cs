using System;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0023 FR-16, FR-18; PLAN-0023 4.6. Caixas de diálogo modais. Implementação na T2.3.
    public sealed class UiDialogs
    {
        // layer: onde os diálogos empilham (ModalLayer); frameCount: frame atual.
        internal UiDialogs(VisualElement layer, UiKeyboard keyboard, Func<int> frameCount) =>
            throw new NotImplementedException();

        public bool IsOpen => throw new NotImplementedException();

        public bool BlocksInput => throw new NotImplementedException();

        public void Message(string text, Action ok = null) => throw new NotImplementedException();

        public void Confirm(string text, Action ok, Action cancel = null) => throw new NotImplementedException();

        public void Input(string prompt, bool password, int maxLength, Action<string> ok, Action cancel = null) =>
            throw new NotImplementedException();

        public bool TryEscape() => throw new NotImplementedException();

        public void CloseAll() => throw new NotImplementedException();
    }
}
