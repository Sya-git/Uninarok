using System;
using UnityEngine.InputSystem;

namespace Uninarok.World
{
    // Combinação de tecla de atalho (SPEC-0024 FR-15, plano §4.8): uma tecla de ação mais Alt e Ctrl. Shift nunca faz parte (D4).
    // Key.None é "sem tecla" (ação desligada depois de perder a combinação para outra).
    public readonly struct KeyChord : IEquatable<KeyChord>
    {
        public readonly Key Key;
        public readonly bool Alt, Ctrl;

        public KeyChord(Key key, bool alt = false, bool ctrl = false)
        {
            Key = key;
            Alt = alt;
            Ctrl = ctrl;
        }

        public static KeyChord None => default;

        public bool IsNone => Key == Key.None;

        public bool Equals(KeyChord other) => Key == other.Key && Alt == other.Alt && Ctrl == other.Ctrl;
        public override bool Equals(object obj) => obj is KeyChord other && Equals(other);
        public override int GetHashCode() => ((int)Key << 2) | (Alt ? 2 : 0) | (Ctrl ? 1 : 0);
        public static bool operator ==(KeyChord a, KeyChord b) => a.Equals(b);
        public static bool operator !=(KeyChord a, KeyChord b) => !a.Equals(b);

        // Rótulo de tela: "Alt+A", "Ctrl+E", "F12", "1", ","; "—" quando sem tecla. Aloca: quem chama em quadro guarda em cache.
        public override string ToString()
        {
            if (Key == Key.None) return "—";
            string name = KeyName(Key);
            if (Alt && Ctrl) return "Ctrl+Alt+" + name;
            if (Alt) return "Alt+" + name;
            if (Ctrl) return "Ctrl+" + name;
            return name;
        }

        static string KeyName(Key key)
        {
            switch (key)
            {
                case Key.Comma: return ",";
                case Key.Period: return ".";
                case Key.Slash: return "/";
                case Key.Semicolon: return ";";
                case Key.Minus: return "-";
                case Key.Equals: return "=";
            }
            string s = key.ToString();
            if (s.Length == 6 && s.StartsWith("Digit", StringComparison.Ordinal)) return s.Substring(5);
            return s;
        }
    }

    public enum KeyTab : byte { Bars, Interface, Emotes }

    public enum KeyAssign : byte { Assigned, Reserved, NeedsConfirmation }
}
