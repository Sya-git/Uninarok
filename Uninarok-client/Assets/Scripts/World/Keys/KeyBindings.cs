using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Uninarok.World
{
    // SPEC-0024 FR-15 a FR-17 (plano §4.8, D4): as teclas de atalho do jogador. Cada ação de KeyActions tem uma combinação
    // (tecla + Alt/Ctrl); o que difere do padrão é gravado na hora em IKeyBindingsPrefs, como JSON.
    public sealed class KeyBindings
    {
        [Serializable]
        sealed class Entry
        {
            public int a;       // id da ação
            public string k;    // Key guardado pelo nome
            public bool alt, ctrl;
        }

        [Serializable]
        sealed class Overrides
        {
            public List<Entry> entries = new List<Entry>();
        }

        readonly IKeyBindingsPrefs prefs;
        readonly IKeyboardState keyboard;
        readonly KeyChord[] chords = new KeyChord[KeyActions.Count];
        readonly string[] labels = new string[KeyActions.Count];

        public KeyBindings(IKeyBindingsPrefs prefs, IKeyboardState keyboard)
        {
            this.prefs = prefs;
            this.keyboard = keyboard;
            for (int i = 0; i < chords.Length; i++) chords[i] = KeyActions.Default(i);
            Load();
            for (int i = 0; i < labels.Length; i++) labels[i] = chords[i].ToString();
        }

        // Sobe a cada mudança; as vistas comparam para saber se redesenham.
        public int Version { get; private set; }
        public event Action Changed;

        public KeyChord Chord(int action) => chords[action];

        // "Alt+A", "F12", "1", "—" (sem tecla). Texto em cache: não aloca por chamada.
        public string Label(int action) => labels[action];

        // Tecla apertada neste frame e Alt/Ctrl exatamente como a combinação. Ctrl+Alt (AltGr) não casa com atalho de Alt.
        // Shift é ignorado no casamento.
        public bool WasPressed(int action)
        {
            KeyChord c = chords[action];
            if (c.IsNone) return false;
            return keyboard.WasPressedThisFrame(c.Key) && keyboard.Alt == c.Alt && keyboard.Ctrl == c.Ctrl;
        }

        // D4: Esc, Enter, NumpadEnter, Space, Up, Down (conversa de NPC), teclas só de modificador, Tab, PrintScreen, F11.
        // Shift em qualquer combinação também é recusado (a combinação nem tem Shift: ver TryCapture).
        public static bool IsReserved(in KeyChord chord)
        {
            switch (chord.Key)
            {
                case Key.Escape:
                case Key.Enter:
                case Key.NumpadEnter:
                case Key.Space:
                case Key.UpArrow:
                case Key.DownArrow:
                case Key.Tab:
                case Key.PrintScreen:
                case Key.F11:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftMeta:
                case Key.RightMeta:
                    return true;
            }
            return false;
        }

        // Ação (diferente de except) que já usa a combinação.
        public bool TryFindOwner(in KeyChord chord, int except, out int other)
        {
            other = -1;
            if (chord.IsNone) return false;
            for (int i = 0; i < chords.Length; i++)
            {
                if (i == except || chords[i] != chord) continue;
                other = i;
                return true;
            }
            return false;
        }

        public KeyAssign Assign(int action, in KeyChord chord, bool takeFromOther = false)
        {
            if (IsReserved(chord)) return KeyAssign.Reserved;

            if (TryFindOwner(chord, action, out int other))
            {
                if (!takeFromOther) return KeyAssign.NeedsConfirmation;
                chords[other] = KeyChord.None;
                labels[other] = chords[other].ToString();
            }

            chords[action] = chord;
            labels[action] = chord.ToString();
            Commit();
            return KeyAssign.Assigned;
        }

        // FR-13: devolve as ações da aba aos padrões; as outras abas ficam como estão.
        public void Reset(KeyTab tab)
        {
            bool changed = false;
            for (int i = 0; i < chords.Length; i++)
            {
                if (KeyActions.Tab(i) != tab) continue;
                KeyChord def = KeyActions.Default(i);
                if (chords[i] == def) continue;
                chords[i] = def;
                labels[i] = def.ToString();
                changed = true;
            }
            if (changed) Commit();
        }

        // FR-16: lê o teclado. A primeira tecla de ação apertada neste frame vira a combinação, com Alt/Ctrl do momento.
        // Shift apertado ou tecla reservada (Esc incluso) devolve false: quem chama cancela com Esc por conta própria.
        public bool TryCapture(out KeyChord chord)
        {
            chord = KeyChord.None;
            if (!keyboard.TryReadPressed(out Key key)) return false;
            if (keyboard.Shift) return false;
            var c = new KeyChord(key, keyboard.Alt, keyboard.Ctrl);
            if (IsReserved(c)) return false;
            chord = c;
            return true;
        }

        void Commit()
        {
            Version++;
            Save();
            Changed?.Invoke();
        }

        void Save()
        {
            var data = new Overrides();
            for (int i = 0; i < chords.Length; i++)
            {
                if (chords[i] == KeyActions.Default(i)) continue;
                data.entries.Add(new Entry { a = i, k = chords[i].Key.ToString(), alt = chords[i].Alt, ctrl = chords[i].Ctrl });
            }
            prefs.Overrides = data.entries.Count == 0 ? "" : JsonUtility.ToJson(data);
        }

        void Load()
        {
            string json = prefs.Overrides;
            if (string.IsNullOrEmpty(json)) return;

            Overrides data;
            try
            {
                data = JsonUtility.FromJson<Overrides>(json);
            }
            catch (Exception)
            {
                data = null;
            }
            if (data == null || data.entries == null)
            {
                Debug.LogWarning("[World] key bindings are unreadable: using the defaults");
                return;
            }

            foreach (Entry e in data.entries)
            {
                if (e == null || e.a < 0 || e.a >= chords.Length || !Enum.TryParse(e.k, out Key key)) continue;
                var c = new KeyChord(key, e.alt, e.ctrl);
                if (IsReserved(c)) continue;
                chords[e.a] = c;
            }
        }
    }
}
