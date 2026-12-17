using UnityEngine.InputSystem;

namespace Uninarok.World
{
    // Teclado visto pelas teclas de atalho (plano §4.8): Keyboard.current por trás em jogo, falso nos testes.
    public interface IKeyboardState
    {
        bool WasPressedThisFrame(Key key);
        bool IsDown(Key key);
        bool Alt { get; }
        bool Ctrl { get; }
        bool Shift { get; }

        // A primeira tecla de ação (não modificadora) apertada neste frame.
        bool TryReadPressed(out Key key);
    }
}
