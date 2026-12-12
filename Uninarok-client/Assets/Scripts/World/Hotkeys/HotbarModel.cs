using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// O estado de interface da barra de atalhos (versão, barras visíveis, fechada) e o que cada slot mostra
    /// (SPEC-0020 FR-1, FR-3 a FR-5, FR-7 a FR-12; PLAN-0020 4.3, 4.4). C# puro, sem UI. Thread principal.
    /// Corpo vazio: a T3.2 implementa versão e visibilidade, a T3.3 os slots e o estado.
    /// </summary>
    public sealed class HotbarModel
    {
        readonly HotbarSlot[] _slots = new HotbarSlot[OwnHotkeys.PerTab];

        public HotbarModel(IHotbarPrefs prefs) { }

        /// <summary>A versão atual (FR-8).</summary>
        public int Tab => 0;

        public void SelectTab(int tab) { }

        /// <summary>Barras visíveis quando mostradas.</summary>
        public int Rows => 0;

        public bool Shown => false;

        /// <summary>F12 (FR-7).</summary>
        public void Cycle() { }

        public bool CanFewer => false;

        public bool CanMore => false;

        /// <summary>Seta para cima (FR-9).</summary>
        public void Fewer() { }

        /// <summary>Seta para baixo (FR-9).</summary>
        public void More() { }

        /// <summary>X (FR-10).</summary>
        public void Close() { }

        /// <summary>O slot 0..37 da versão atual.</summary>
        public ref readonly HotbarSlot Slot(int index) => ref _slots[index];

        /// <summary>A tecla do slot (FR-1, FR-12); nulo nos extras.</summary>
        public static string KeyLabel(int index) => null;

        /// <summary>Muda com tudo que a vista mostra.</summary>
        public int Version => 0;

        /// <summary>Por frame; verdadeiro se mudou.</summary>
        public bool Sync(WorldSession session, SkillDatabase db, uint now) => false;

        /// <summary>Clique ou tecla.</summary>
        public SkillUseResult Use(int index) => SkillUseResult.NoData;

        /// <summary>A skill pode ir para um slot (FR-4).</summary>
        public bool Accepts(int skillId) => false;

        public void Assign(int index, int skillId, int level) { }

        public void Swap(int a, int b) { }

        public void Clear(int index) { }
    }
}
