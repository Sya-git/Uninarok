using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-15 a FR-17 (plano §4.8, §6): as teclas de atalho. Escritos antes do código (T5.1): os casos ficam
    // ignorados e não citam os tipos novos (KeyBindings, KeyActions, KeyChord); T5.2 e T5.3 trocam os corpos pelos reais.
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

        [Test, Ignore("pending T5.2")]
        public void Padroes_IguaisAosDeHoje_TabelaFixa()
        {
            Assert.That(BarSlotDefaults.Length, Is.EqualTo(36));
            Assert.That(BarFunctionDefaults.Length, Is.EqualTo(9));
            Assert.That(InterfaceDefaults.Length, Is.EqualTo(16));
            Assert.That(EmoteDefaults.Length, Is.EqualTo(13));
            Assert.Fail("pending T5.2");
        }

        [Test, Ignore("pending T5.3")]
        public void WasPressed_AltExato_NaoDisparaComCtrlNemSemAlt()
        {
            // Alt+A: A com Alt dispara; A sozinho, Ctrl+A e Alt+Ctrl+A (AltGr) não. Shift é ignorado.
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void WasPressed_CtrlExato_NaoDisparaComAltNemSemCtrl()
        {
            // Ctrl+E (InventoryAlt) distinto de Alt+E (Inventory) e da tecla E sozinha (slot da barra).
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void WasPressed_AltGr_DescartadoEmAtalhoDeAlt()
        {
            // AltGr chega como Ctrl+Alt: não dispara atalho de Alt (regra que cada binder repetia).
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void IsReserved_RecusaEsc_EnterShiftEModificadoresSozinhos()
        {
            // FR-16: teclas reservadas são recusadas e Assign devolve Reserved sem mudar nada.
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void Assign_ConflitoPedeConfirmacao_ETomarDeixaAOutraSemTecla()
        {
            // Sem takeFromOther: NeedsConfirmation e nada muda. Com ele: a outra ação fica sem tecla ("—") e a nova assume.
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void Assign_ComShift_Recusado()
        {
            // D4: Shift não faz parte da combinação.
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void Reset_Aba_RestauraSoOsPadroesDaAba()
        {
            // FR-13: Reset(tab) mexe só nas ações da aba; as outras abas mantêm as teclas trocadas.
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void Persistencia_GravaSoODiferenteDoPadrao_ERelê()
        {
            // JSON em Uninarok.Keys.Overrides, Key guardado pelo nome; uma nova instância lê a mesma tecla.
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void Persistencia_JsonIlegivel_VoltaAosPadroesSemLancar()
        {
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void Label_TrocaDeTecla_SobeVersionEDisparaChanged()
        {
            // FR-17: o rótulo mostra a tecla nova e Version sobe para as vistas redesenharem.
            Assert.Fail("pending T5.3");
        }

        [Test, Ignore("pending T5.3")]
        public void Label_NaoAloca_PorChamada()
        {
            // Texto em cache: duas chamadas devolvem a mesma instância e GC.GetAllocatedBytesForCurrentThread não muda.
            Assert.Fail("pending T5.3");
        }
    }
}
