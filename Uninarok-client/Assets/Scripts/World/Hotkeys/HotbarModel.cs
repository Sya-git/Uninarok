using Uninarok.SkillData;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// O estado de interface da barra de atalhos (versão, barras visíveis, fechada) e o que cada slot mostra
    /// (SPEC-0020 FR-1, FR-3 a FR-5, FR-7 a FR-12; PLAN-0020 4.3, 4.4). C# puro, sem UI. Thread principal.
    /// Cada mudança de versão ou de visibilidade grava em <see cref="IHotbarPrefs"/>. Slots e estado ainda vazios (T3.3).
    /// </summary>
    public sealed class HotbarModel
    {
        const int MaxRows = 4;

        readonly HotbarSlot[] _slots = new HotbarSlot[OwnHotkeys.PerTab];
        readonly IHotbarPrefs _prefs;
        int _tab;
        int _rows;
        HotbarHidden _hidden;
        int _version;

        public HotbarModel(IHotbarPrefs prefs)
        {
            _prefs = prefs;
            _tab = Restore(prefs.Tab, 0, OwnHotkeys.Tabs - 1, 0, nameof(prefs.Tab));
            _rows = Restore(prefs.Rows, 1, MaxRows, 1, nameof(prefs.Rows));
            _hidden = (HotbarHidden)Restore((int)prefs.Hidden, (int)HotbarHidden.Shown, (int)HotbarHidden.ClosedByX,
                (int)HotbarHidden.Shown, nameof(prefs.Hidden));
        }

        // O valor lembrado, ou o padrão se estiver fora da faixa. Ler não regrava.
        static int Restore(int value, int min, int max, int fallback, string name)
        {
            if (value >= min && value <= max) return value;
            Debug.LogWarning($"Barra de atalhos: {name} lembrado inválido ({value}); usando {fallback}.");
            return fallback;
        }

        /// <summary>A versão atual (FR-8).</summary>
        public int Tab => _tab;

        public void SelectTab(int tab)
        {
            if (tab == _tab || tab < 0 || tab >= OwnHotkeys.Tabs) return;
            _prefs.Tab = _tab = tab;
            _version++;
        }

        /// <summary>Barras visíveis quando mostradas.</summary>
        public int Rows => _rows;

        public bool Shown => _hidden == HotbarHidden.Shown;

        /// <summary>F12 (FR-7).</summary>
        public void Cycle()
        {
            switch (_hidden)
            {
                case HotbarHidden.Shown:
                    if (CanMore) SetRows(_rows + 1);
                    else SetHidden(HotbarHidden.CycledOff);
                    break;
                case HotbarHidden.CycledOff:
                    SetRows(1);
                    SetHidden(HotbarHidden.Shown);
                    break;
                default:   // fechada pelo X: reabre como estava (FR-10)
                    SetHidden(HotbarHidden.Shown);
                    break;
            }
        }

        public bool CanFewer => _rows > 1;

        public bool CanMore => _rows < MaxRows;

        /// <summary>Seta para cima (FR-9).</summary>
        public void Fewer()
        {
            if (Shown && CanFewer) SetRows(_rows - 1);
        }

        /// <summary>Seta para baixo (FR-9).</summary>
        public void More()
        {
            if (Shown && CanMore) SetRows(_rows + 1);
        }

        /// <summary>X (FR-10).</summary>
        public void Close()
        {
            if (Shown) SetHidden(HotbarHidden.ClosedByX);
        }

        void SetRows(int rows)
        {
            _prefs.Rows = _rows = rows;
            _version++;
        }

        void SetHidden(HotbarHidden hidden)
        {
            _prefs.Hidden = _hidden = hidden;
            _version++;
        }

        /// <summary>O slot 0..37 da versão atual.</summary>
        public ref readonly HotbarSlot Slot(int index) => ref _slots[index];

        /// <summary>A tecla do slot (FR-1, FR-12); nulo nos extras.</summary>
        public static string KeyLabel(int index) => null;

        /// <summary>Muda com tudo que a vista mostra.</summary>
        public int Version => _version;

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
