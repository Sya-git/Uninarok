using System;

namespace Uninarok.UI
{
    // SPEC-0023 FR-11, FR-16; PLAN-0023 4.6. Teclado capturado e pilha do Enter. Implementação na T2.2.
    public sealed class UiKeyboard
    {
        // frameCount: frame atual; textFieldFocused: há campo de texto focado.
        internal UiKeyboard(Func<int> frameCount, Func<bool> textFieldFocused) => throw new NotImplementedException();

        public bool Captured => throw new NotImplementedException();

        public UiEscapeStack Submit => throw new NotImplementedException();

        public IDisposable Capture() => throw new NotImplementedException();
    }
}
