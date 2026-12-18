using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-15 a FR-17 (plano §4.8, §6): as teclas de atalho. Escritos antes do código (T5.1); T5.2 e T5.3
    // trocaram os corpos ignorados pelos reais.
    public sealed class KeyBindingsTests
    {
        // Padrões de hoje, lidos de WorldInputActions.inputactions e dos binders (ChatBinder, OwnInput). Formato do rótulo:
        // "Alt+A", "Ctrl+E", "F12", "1". A tabela de KeyActions.Default tem de ser igual a esta, linha a linha.
        // Barra: 36 slots em quatro fileiras, 1 a 9, Q a O, A a L, Z a ponto (SPEC-0020 FR-1), sem modificador.
        static readonly string[] BarSlotDefaults =
        {
            "1", "2", "3", "4", "5", "6", "7", "8", "9",
            "Q", "W", "E", "R", "T", "Y", "U", "I", "O",
            "A", "S", "D", "F", "G", "H", "J", "K", "L",
            "Z", "X", "C", "V", "B", "N", "M", ",", ".",
        };

        // F1 a F9 (HotbarFunction) e F12 (HotbarCycle, BarCycle).
        static readonly string[] BarFunctionDefaults = { "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9" };

        // Janelas e ações do personagem (aba Interface). Options é novo (FR-18): Alt+O.
        static readonly (string Action, string Chord)[] InterfaceDefaults =
        {
            ("BarCycle", "F12"),
            ("Status", "Alt+A"),
            ("Equipment", "Alt+Q"),
            ("Inventory", "Alt+E"),
            ("InventoryAlt", "Ctrl+E"),
            ("Skills", "Alt+S"),
            ("Party", "Alt+Z"),
            ("Friends", "Alt+H"),
            ("PartyConfig", "Alt+P"),
            ("BasicInfo", "Alt+V"),
            ("Options", "Alt+O"),
            ("Sit", "Insert"),
            ("ChatHeight", "F10"),
            ("ChatHide", "Alt+F10"),
            ("ChatPageUp", "PageUp"),
            ("ChatPageDown", "PageDown"),
        };

        // Aba Emotes: Alt+L, Alt+M, Alt+C e Alt+1 a Alt+0 (macros 0..9).
        static readonly (string Action, string Chord)[] EmoteDefaults =
        {
            ("EmoteList", "Alt+L"),
            ("Macros", "Alt+M"),
            ("RoomCreate", "Alt+C"),
            ("Macro0", "Alt+1"), ("Macro1", "Alt+2"), ("Macro2", "Alt+3"), ("Macro3", "Alt+4"), ("Macro4", "Alt+5"),
            ("Macro5", "Alt+6"), ("Macro6", "Alt+7"), ("Macro7", "Alt+8"), ("Macro8", "Alt+9"), ("Macro9", "Alt+0"),
        };

        // Nome da ação da tabela acima para o id de KeyActions.
        static int IdOf(string name)
        {
            switch (name)
            {
                case "BarCycle": return KeyActions.BarCycle;
                case "Status": return KeyActions.Status;
                case "Equipment": return KeyActions.Equipment;
                case "Inventory": return KeyActions.Inventory;
                case "InventoryAlt": return KeyActions.InventoryAlt;
                case "Skills": return KeyActions.Skills;
                case "Party": return KeyActions.Party;
                case "Friends": return KeyActions.Friends;
                case "PartyConfig": return KeyActions.PartyConfig;
                case "BasicInfo": return KeyActions.BasicInfo;
                case "Options": return KeyActions.Options;
                case "Sit": return KeyActions.Sit;
                case "ChatHeight": return KeyActions.ChatHeight;
                case "ChatHide": return KeyActions.ChatHide;
                case "ChatPageUp": return KeyActions.ChatPageUp;
                case "ChatPageDown": return KeyActions.ChatPageDown;
                case "EmoteList": return KeyActions.EmoteList;
                case "Macros": return KeyActions.Macros;
                case "RoomCreate": return KeyActions.RoomCreate;
            }
            if (name.StartsWith("Macro")) return KeyActions.Macro(int.Parse(name.Substring(5)));
            throw new System.ArgumentException(name);
        }

        [Test]
        public void Padroes_IguaisAosDeHoje_TabelaFixa()
        {
            Assert.That(BarSlotDefaults.Length, Is.EqualTo(36));
            Assert.That(BarFunctionDefaults.Length, Is.EqualTo(9));
            Assert.That(InterfaceDefaults.Length, Is.EqualTo(16));
            Assert.That(EmoteDefaults.Length, Is.EqualTo(13));
            Assert.That(KeyActions.Count, Is.EqualTo(36 + 9 + 16 + 13));

            var seen = new HashSet<int>();
            void Check(int id, string chord, KeyTab tab)
            {
                Assert.That(seen.Add(id), Is.True, "id repetido: " + id);
                Assert.That(KeyActions.Default(id).ToString(), Is.EqualTo(chord), KeyActions.Title(id));
                Assert.That(KeyActions.Tab(id), Is.EqualTo(tab), KeyActions.Title(id));
            }

            for (int i = 0; i < BarSlotDefaults.Length; i++) Check(KeyActions.BarSlot(i), BarSlotDefaults[i], KeyTab.Bars);
            for (int i = 0; i < BarFunctionDefaults.Length; i++) Check(KeyActions.BarFunction(i), BarFunctionDefaults[i], KeyTab.Bars);
            foreach (var (action, chord) in InterfaceDefaults) Check(IdOf(action), chord, KeyTab.Interface);
            foreach (var (action, chord) in EmoteDefaults) Check(IdOf(action), chord, KeyTab.Emotes);

            // Todo id de 0 a Count-1 está coberto pela tabela, cada aba com o tamanho dela.
            Assert.That(seen.Count, Is.EqualTo(KeyActions.Count));
            int bars = 0, ui = 0, emotes = 0;
            for (int id = 0; id < KeyActions.Count; id++)
            {
                Assert.That(seen.Contains(id), Is.True, "id sem linha na tabela: " + id);
                switch (KeyActions.Tab(id))
                {
                    case KeyTab.Bars: bars++; break;
                    case KeyTab.Interface: ui++; break;
                    default: emotes++; break;
                }
            }
            Assert.That(bars, Is.EqualTo(45));
            Assert.That(ui, Is.EqualTo(16));
            Assert.That(emotes, Is.EqualTo(13));

            // Nenhum padrão repete combinação (senão a troca de teclas já nasceria em conflito).
            var chords = new HashSet<KeyChord>();
            for (int id = 0; id < KeyActions.Count; id++)
                Assert.That(chords.Add(KeyActions.Default(id)), Is.True, "padrão repetido: " + KeyActions.Title(id));
        }

        // Teclado falso: o que o teste marca como apertado neste frame.
        sealed class FakeKeyboard : IKeyboardState
        {
            public readonly HashSet<Key> Pressed = new HashSet<Key>();
            public bool Alt { get; set; }
            public bool Ctrl { get; set; }
            public bool Shift { get; set; }

            public bool WasPressedThisFrame(Key key) => Pressed.Contains(key);
            public bool IsDown(Key key) => Pressed.Contains(key);

            public bool TryReadPressed(out Key key)
            {
                foreach (Key k in Pressed)
                {
                    key = k;
                    return true;
                }
                key = Key.None;
                return false;
            }

            public void Press(Key key, bool alt = false, bool ctrl = false, bool shift = false)
            {
                Pressed.Clear();
                Pressed.Add(key);
                Alt = alt;
                Ctrl = ctrl;
                Shift = shift;
            }
        }

        sealed class FakePrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        static KeyBindings Make(out FakeKeyboard kb, out FakePrefs prefs)
        {
            kb = new FakeKeyboard();
            prefs = new FakePrefs();
            return new KeyBindings(prefs, kb);
        }

        [Test]
        public void WasPressed_AltExato_NaoDisparaComCtrlNemSemAlt()
        {
            var keys = Make(out var kb, out _);
            kb.Press(Key.A, alt: true);
            Assert.That(keys.WasPressed(KeyActions.Status), Is.True);
            kb.Press(Key.A);
            Assert.That(keys.WasPressed(KeyActions.Status), Is.False, "A sozinho");
            kb.Press(Key.A, ctrl: true);
            Assert.That(keys.WasPressed(KeyActions.Status), Is.False, "Ctrl+A");
            kb.Press(Key.A, alt: true, ctrl: true);
            Assert.That(keys.WasPressed(KeyActions.Status), Is.False, "Alt+Ctrl+A");
            kb.Press(Key.A, alt: true, shift: true);
            Assert.That(keys.WasPressed(KeyActions.Status), Is.True, "Shift é ignorado");
            kb.Pressed.Clear();
            kb.Alt = true;
            Assert.That(keys.WasPressed(KeyActions.Status), Is.False, "tecla não apertada neste frame");
        }

        [Test]
        public void WasPressed_CtrlExato_NaoDisparaComAltNemSemCtrl()
        {
            var keys = Make(out var kb, out _);
            kb.Press(Key.E, ctrl: true);
            Assert.That(keys.WasPressed(KeyActions.InventoryAlt), Is.True);
            Assert.That(keys.WasPressed(KeyActions.Inventory), Is.False);
            Assert.That(keys.WasPressed(KeyActions.BarSlot(11)), Is.False, "slot E exige nenhum modificador");
            kb.Press(Key.E, alt: true);
            Assert.That(keys.WasPressed(KeyActions.Inventory), Is.True);
            Assert.That(keys.WasPressed(KeyActions.InventoryAlt), Is.False);
            kb.Press(Key.E);
            Assert.That(keys.WasPressed(KeyActions.BarSlot(11)), Is.True);
            Assert.That(keys.WasPressed(KeyActions.InventoryAlt), Is.False);
        }

        [Test]
        public void WasPressed_AltGr_DescartadoEmAtalhoDeAlt()
        {
            var keys = Make(out var kb, out _);
            kb.Press(Key.Q, alt: true, ctrl: true);   // AltGr chega como Ctrl+Alt
            Assert.That(keys.WasPressed(KeyActions.Equipment), Is.False);
            Assert.That(keys.WasPressed(KeyActions.Macro(0)), Is.False);
            kb.Press(Key.Digit1, alt: true, ctrl: true);
            Assert.That(keys.WasPressed(KeyActions.Macro(0)), Is.False);
            kb.Press(Key.Digit1, alt: true);
            Assert.That(keys.WasPressed(KeyActions.Macro(0)), Is.True);
        }

        [Test]
        public void IsReserved_RecusaEsc_EnterShiftEModificadoresSozinhos()
        {
            Key[] reserved =
            {
                Key.Escape, Key.Enter, Key.NumpadEnter, Key.Space, Key.UpArrow, Key.DownArrow, Key.Tab, Key.PrintScreen, Key.F11,
                Key.LeftShift, Key.RightShift, Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.RightAlt,
            };
            foreach (Key k in reserved)
            {
                Assert.That(KeyBindings.IsReserved(new KeyChord(k)), Is.True, k.ToString());
                Assert.That(KeyBindings.IsReserved(new KeyChord(k, alt: true)), Is.True, "Alt+" + k);
            }
            Assert.That(KeyBindings.IsReserved(new KeyChord(Key.A, alt: true)), Is.False);
            Assert.That(KeyBindings.IsReserved(new KeyChord(Key.F12)), Is.False);

            var keys = Make(out _, out var prefs);
            var before = keys.Chord(KeyActions.Status);
            int version = keys.Version;
            Assert.That(keys.Assign(KeyActions.Status, new KeyChord(Key.Escape)), Is.EqualTo(KeyAssign.Reserved));
            Assert.That(keys.Assign(KeyActions.Status, new KeyChord(Key.Enter, alt: true)), Is.EqualTo(KeyAssign.Reserved));
            Assert.That(keys.Chord(KeyActions.Status), Is.EqualTo(before));
            Assert.That(keys.Version, Is.EqualTo(version));
            Assert.That(prefs.Overrides, Is.Empty);
        }

        [Test]
        public void Assign_ConflitoPedeConfirmacao_ETomarDeixaAOutraSemTecla()
        {
            var keys = Make(out _, out _);
            var alvo = KeyActions.Default(KeyActions.Skills);   // Alt+S
            int version = keys.Version;

            Assert.That(keys.Assign(KeyActions.Status, alvo), Is.EqualTo(KeyAssign.NeedsConfirmation));
            Assert.That(keys.Chord(KeyActions.Status), Is.EqualTo(KeyActions.Default(KeyActions.Status)));
            Assert.That(keys.Chord(KeyActions.Skills), Is.EqualTo(alvo));
            Assert.That(keys.Version, Is.EqualTo(version));
            Assert.That(keys.TryFindOwner(alvo, KeyActions.Status, out int owner), Is.True);
            Assert.That(owner, Is.EqualTo(KeyActions.Skills));

            Assert.That(keys.Assign(KeyActions.Status, alvo, takeFromOther: true), Is.EqualTo(KeyAssign.Assigned));
            Assert.That(keys.Chord(KeyActions.Status), Is.EqualTo(alvo));
            Assert.That(keys.Chord(KeyActions.Skills).IsNone, Is.True);
            Assert.That(keys.Label(KeyActions.Skills), Is.EqualTo("—"));
            Assert.That(keys.Label(KeyActions.Status), Is.EqualTo("Alt+S"));
            Assert.That(keys.WasPressed(KeyActions.Skills), Is.False);
        }

        [Test]
        public void Assign_ComShift_Recusado()
        {
            var keys = Make(out var kb, out _);
            // A combinação não carrega Shift: apertar uma tecla com Shift não vira captura, e Shift sozinho é reservado.
            kb.Press(Key.B, shift: true);
            Assert.That(keys.TryCapture(out _), Is.False);
            Assert.That(keys.Assign(KeyActions.Status, new KeyChord(Key.LeftShift)), Is.EqualTo(KeyAssign.Reserved));
            Assert.That(keys.Assign(KeyActions.Status, new KeyChord(Key.RightShift, ctrl: true)), Is.EqualTo(KeyAssign.Reserved));
            Assert.That(keys.Chord(KeyActions.Status), Is.EqualTo(KeyActions.Default(KeyActions.Status)));

            kb.Press(Key.B, alt: true);
            Assert.That(keys.TryCapture(out var chord), Is.True);
            Assert.That(chord, Is.EqualTo(new KeyChord(Key.B, alt: true)));
            kb.Press(Key.Escape);
            Assert.That(keys.TryCapture(out _), Is.False);
            kb.Pressed.Clear();
            Assert.That(keys.TryCapture(out _), Is.False);
        }

        [Test]
        public void Reset_Aba_RestauraSoOsPadroesDaAba()
        {
            var keys = Make(out _, out var prefs);
            keys.Assign(KeyActions.BarSlot(0), new KeyChord(Key.F8, ctrl: true));
            keys.Assign(KeyActions.Status, new KeyChord(Key.F7, alt: true));
            keys.Assign(KeyActions.EmoteList, new KeyChord(Key.F6, alt: true));
            int version = keys.Version;
            int changed = 0;
            keys.Changed += () => changed++;

            keys.Reset(KeyTab.Interface);
            Assert.That(keys.Chord(KeyActions.Status), Is.EqualTo(KeyActions.Default(KeyActions.Status)));
            Assert.That(keys.Chord(KeyActions.BarSlot(0)), Is.EqualTo(new KeyChord(Key.F8, ctrl: true)));
            Assert.That(keys.Chord(KeyActions.EmoteList), Is.EqualTo(new KeyChord(Key.F6, alt: true)));
            Assert.That(keys.Version, Is.GreaterThan(version));
            Assert.That(changed, Is.EqualTo(1));

            keys.Reset(KeyTab.Bars);
            keys.Reset(KeyTab.Emotes);
            for (int i = 0; i < KeyActions.Count; i++)
                Assert.That(keys.Chord(i), Is.EqualTo(KeyActions.Default(i)), KeyActions.Title(i));
            Assert.That(prefs.Overrides, Is.Empty);
        }

        [Test]
        public void Persistencia_GravaSoODiferenteDoPadrao_ERelê()
        {
            var keys = Make(out var kb, out var prefs);
            Assert.That(prefs.Overrides, Is.Empty);
            keys.Assign(KeyActions.Status, new KeyChord(Key.F7, alt: true));
            Assert.That(prefs.Overrides, Does.Contain("F7"));
            Assert.That(prefs.Overrides, Does.Not.Contain("Equipment"));

            var again = new KeyBindings(prefs, kb);
            Assert.That(again.Chord(KeyActions.Status), Is.EqualTo(new KeyChord(Key.F7, alt: true)));
            Assert.That(again.Chord(KeyActions.Skills), Is.EqualTo(KeyActions.Default(KeyActions.Skills)));
            Assert.That(again.Label(KeyActions.Status), Is.EqualTo("Alt+F7"));

            // Só uma ação difere: só uma entrada no JSON.
            Assert.That(prefs.Overrides.Split(new[] { "\"a\"" }, System.StringSplitOptions.None).Length - 1, Is.EqualTo(1));

            // Voltar ao padrão esvazia o JSON.
            keys.Assign(KeyActions.Status, KeyActions.Default(KeyActions.Status));
            Assert.That(prefs.Overrides, Is.Empty);
        }

        [Test]
        public void Persistencia_JsonIlegivel_VoltaAosPadroesSemLancar()
        {
            var kb = new FakeKeyboard();
            var prefs = new FakePrefs { Overrides = "{ isto nao e json" };
            KeyBindings keys = null;
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, new System.Text.RegularExpressions.Regex("key bindings"));
            Assert.DoesNotThrow(() => keys = new KeyBindings(prefs, kb));
            for (int i = 0; i < KeyActions.Count; i++)
                Assert.That(keys.Chord(i), Is.EqualTo(KeyActions.Default(i)), KeyActions.Title(i));
        }

        [Test]
        public void Label_TrocaDeTecla_SobeVersionEDisparaChanged()
        {
            var keys = Make(out _, out _);
            int version = keys.Version, changed = 0;
            keys.Changed += () => changed++;
            Assert.That(keys.Label(KeyActions.Status), Is.EqualTo("Alt+A"));

            keys.Assign(KeyActions.Status, new KeyChord(Key.F5, ctrl: true));
            Assert.That(keys.Label(KeyActions.Status), Is.EqualTo("Ctrl+F5"));
            Assert.That(keys.Version, Is.GreaterThan(version));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void Label_NaoAloca_PorChamada()
        {
            var keys = Make(out _, out _);
            int id = KeyActions.Status;
            string a = keys.Label(id);
            Assert.That(keys.Label(id), Is.SameAs(a));
            keys.Label(id);   // aquece
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) keys.Label(id);
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }
    }
}
