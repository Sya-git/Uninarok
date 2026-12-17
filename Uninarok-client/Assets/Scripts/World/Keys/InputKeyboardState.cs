using UnityEngine.InputSystem;

namespace Uninarok.World
{
    // O teclado real das teclas de atalho (plano §4.8): lê Keyboard.current a cada chamada, sem alocar. Sem teclado, tudo falso.
    public sealed class InputKeyboardState : IKeyboardState
    {
        public bool WasPressedThisFrame(Key key)
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard[key].wasPressedThisFrame;
        }

        public bool IsDown(Key key)
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard[key].isPressed;
        }

        public bool Alt => Keyboard.current != null && Keyboard.current.altKey.isPressed;
        public bool Ctrl => Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;
        public bool Shift => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;

        // Por índice, sem enumerador. Teclas só de modificador (Shift, Ctrl, Alt, Meta) não contam.
        public bool TryReadPressed(out Key key)
        {
            key = Key.None;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;

            var all = keyboard.allKeys;
            for (int i = 0; i < all.Count; i++)
            {
                UnityEngine.InputSystem.Controls.KeyControl control = all[i];
                if (!control.wasPressedThisFrame) continue;
                switch (control.keyCode)
                {
                    case Key.LeftShift:
                    case Key.RightShift:
                    case Key.LeftCtrl:
                    case Key.RightCtrl:
                    case Key.LeftAlt:
                    case Key.RightAlt:
                    case Key.LeftMeta:
                    case Key.RightMeta:
                    case Key.None:
                        continue;
                }
                key = control.keyCode;
                return true;
            }
            return false;
        }
    }
}
