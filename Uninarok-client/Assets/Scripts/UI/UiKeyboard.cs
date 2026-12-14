using System;

namespace Uninarok.UI
{
    // SPEC-0023 FR-11, FR-16; PLAN-0023 4.6. Teclado capturado e pilha do Enter.
    public sealed class UiKeyboard
    {
        readonly Func<int> _frameCount;
        readonly Func<bool> _textFieldFocused;
        int _captures;
        int _releasedFrame = -1;

        // frameCount: frame atual; textFieldFocused: há campo de texto focado.
        internal UiKeyboard(Func<int> frameCount, Func<bool> textFieldFocused)
        {
            _frameCount = frameCount;
            _textFieldFocused = textFieldFocused;
        }

        // A liberação vale até o fim do frame, para a tecla que fechou quem capturava não acionar outra coisa.
        public bool Captured => Held || _releasedFrame == _frameCount() || _textFieldFocused();

        // SPEC-0022 FR-33: só a captura; um campo de texto focado não conta.
        public bool Held => _captures > 0;

        // Enter: diálogo 0, NPC 10, chat 20, linha de dev 30.
        public UiEscapeStack Submit { get; } = new UiEscapeStack();

        public IDisposable Capture()
        {
            _captures++;
            return new Handle(this);
        }

        void Release()
        {
            _captures--;
            _releasedFrame = _frameCount();
        }

        sealed class Handle : IDisposable
        {
            UiKeyboard _owner;

            public Handle(UiKeyboard owner) => _owner = owner;

            // Liberar de novo não solta a captura de outro.
            public void Dispose()
            {
                _owner?.Release();
                _owner = null;
            }
        }
    }
}
