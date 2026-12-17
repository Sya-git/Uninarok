using UnityEngine.InputSystem;

namespace Uninarok.World
{
    // Ações de teclas de atalho (SPEC-0024 FR-15, plano §4.8): ids inteiros de ordem estável. Esta tabela é a fonte dos
    // padrões, das abas e dos nomes mostrados; os padrões são os de hoje (WorldInputActions e ChatBinder), mais Options (Alt+O).
    public static class KeyActions
    {
        public const int BarSlotCount = 36, BarFunctionCount = 9, MacroCount = 10;

        const int BarSlotBase = 0;
        const int BarFunctionBase = BarSlotBase + BarSlotCount;

        // Interface: de BarCycle a ChatPageDown, na ordem da tabela.
        public const int BarCycle = BarFunctionBase + BarFunctionCount;
        public const int Status = BarCycle + 1;
        public const int Equipment = Status + 1;
        public const int Inventory = Equipment + 1;
        public const int InventoryAlt = Inventory + 1;
        public const int Skills = InventoryAlt + 1;
        public const int Party = Skills + 1;
        public const int Friends = Party + 1;
        public const int PartyConfig = Friends + 1;
        public const int BasicInfo = PartyConfig + 1;
        public const int Options = BasicInfo + 1;
        public const int Sit = Options + 1;
        public const int ChatHeight = Sit + 1;
        public const int ChatHide = ChatHeight + 1;
        public const int ChatPageUp = ChatHide + 1;
        public const int ChatPageDown = ChatPageUp + 1;

        // Emotes.
        public const int EmoteList = ChatPageDown + 1;
        public const int Macros = EmoteList + 1;
        public const int RoomCreate = Macros + 1;
        const int MacroBase = RoomCreate + 1;

        public const int Count = MacroBase + MacroCount;

        // As quatro fileiras do teclado (SPEC-0020 FR-1): 1 a 9, Q a O, A a L, Z a ponto.
        static readonly Key[] SlotKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9,
            Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O,
            Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L,
            Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M, Key.Comma, Key.Period,
        };

        static readonly Key[] FunctionKeys =
        {
            Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9,
        };

        // Alt+1 a Alt+0 (macros 0..9).
        static readonly Key[] MacroKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0,
        };

        public static int BarSlot(int i) => BarSlotBase + i;          // 0..35
        public static int BarFunction(int i) => BarFunctionBase + i;  // 0..8: F1..F9
        public static int Macro(int i) => MacroBase + i;              // 0..9: Alt+1 a Alt+0

        public static KeyTab Tab(int action)
        {
            if (action < BarCycle) return KeyTab.Bars;
            return action < EmoteList ? KeyTab.Interface : KeyTab.Emotes;
        }

        public static string Title(int action)
        {
            if (action < BarFunctionBase) return "Slot " + (action - BarSlotBase + 1);
            if (action < BarCycle) return "Função F" + (action - BarFunctionBase + 1);
            if (action >= MacroBase) return "Macro " + (action - MacroBase + 1);
            switch (action)
            {
                case BarCycle: return "Trocar barra";
                case Status: return "Janela de status";
                case Equipment: return "Janela de equipamento";
                case Inventory: return "Janela de inventário";
                case InventoryAlt: return "Inventário (alternativa)";
                case Skills: return "Janela de skills";
                case Party: return "Janela de grupo";
                case Friends: return "Janela de amigos";
                case PartyConfig: return "Configuração de grupo";
                case BasicInfo: return "Informações básicas";
                case Options: return "Opções do jogo";
                case Sit: return "Sentar";
                case ChatHeight: return "Altura do chat";
                case ChatHide: return "Esconder o chat";
                case ChatPageUp: return "Chat: página acima";
                case ChatPageDown: return "Chat: página abaixo";
                case EmoteList: return "Lista de emoções";
                case Macros: return "Janela de macros";
                case RoomCreate: return "Criar sala de chat";
            }
            return "Ação " + action;
        }

        public static KeyChord Default(int action)
        {
            if (action < BarFunctionBase) return new KeyChord(SlotKeys[action - BarSlotBase]);
            if (action < BarCycle) return new KeyChord(FunctionKeys[action - BarFunctionBase]);
            if (action >= MacroBase) return new KeyChord(MacroKeys[action - MacroBase], alt: true);
            switch (action)
            {
                case BarCycle: return new KeyChord(Key.F12);
                case Status: return new KeyChord(Key.A, alt: true);
                case Equipment: return new KeyChord(Key.Q, alt: true);
                case Inventory: return new KeyChord(Key.E, alt: true);
                case InventoryAlt: return new KeyChord(Key.E, ctrl: true);
                case Skills: return new KeyChord(Key.S, alt: true);
                case Party: return new KeyChord(Key.Z, alt: true);
                case Friends: return new KeyChord(Key.H, alt: true);
                case PartyConfig: return new KeyChord(Key.P, alt: true);
                case BasicInfo: return new KeyChord(Key.V, alt: true);
                case Options: return new KeyChord(Key.O, alt: true);
                case Sit: return new KeyChord(Key.Insert);
                case ChatHeight: return new KeyChord(Key.F10);
                case ChatHide: return new KeyChord(Key.F10, alt: true);
                case ChatPageUp: return new KeyChord(Key.PageUp);
                case ChatPageDown: return new KeyChord(Key.PageDown);
                case EmoteList: return new KeyChord(Key.L, alt: true);
                case Macros: return new KeyChord(Key.M, alt: true);
                case RoomCreate: return new KeyChord(Key.C, alt: true);
            }
            return KeyChord.None;
        }
    }
}
