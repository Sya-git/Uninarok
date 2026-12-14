using Uninarok.Networking.Data;
using Uninarok.SkillData;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// O estado de interface da barra de atalhos (versão, barras visíveis, fechada) e o que cada slot mostra
    /// (SPEC-0020 FR-1, FR-3 a FR-5, FR-7 a FR-12; PLAN-0020 4.3, 4.4; itens: SPEC-0026 FR-18 a FR-20, PLAN-0026 4.8).
    /// C# puro, sem UI. Thread principal.
    /// Cada mudança de versão ou de visibilidade grava em <see cref="IHotbarPrefs"/>.
    /// Os slots seguem a versão atual e são refeitos no <see cref="Sync"/>.
    /// </summary>
    public sealed class HotbarModel
    {
        const int MaxRows = 4;

        // FR-1: as quatro fileiras do teclado, na ordem dos índices (barra * 9 + posição); os extras não têm tecla.
        static readonly string[] KeyLabels =
        {
            "1", "2", "3", "4", "5", "6", "7", "8", "9",
            "Q", "W", "E", "R", "T", "Y", "U", "I", "O",
            "A", "S", "D", "F", "G", "H", "J", "K", "L",
            "Z", "X", "C", "V", "B", "N", "M", ",", ".",
        };

        readonly HotbarSlot[] _slots = new HotbarSlot[OwnHotkeys.PerTab];
        readonly IHotbarPrefs _prefs;
        int _tab;
        int _rows;
        HotbarHidden _hidden;
        int _version;
        // De onde os slots foram feitos (o último Sync).
        WorldSession _session;
        SkillDatabase _db;
        int _builtTab, _builtHotkeys, _builtSkills, _builtInventory;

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
        public static string KeyLabel(int index) => (uint)index < (uint)KeyLabels.Length ? KeyLabels[index] : null;

        /// <summary>Muda com tudo que a vista mostra.</summary>
        public int Version => _version;

        /// <summary>Por frame; verdadeiro se os slots mudaram. Só compara inteiros e referências; nada aloca.</summary>
        public bool Sync(WorldSession session, SkillDatabase db, uint now)
        {
            var skills = session.Skills;
            bool changed = !ReferenceEquals(session, _session) || !ReferenceEquals(db, _db) || _tab != _builtTab
                || session.Hotkeys.Version != _builtHotkeys || skills.Version != _builtSkills
                || session.Inventory.Version != _builtInventory;
            if (changed) Rebuild(session, db);

            // Delay e cooldown não sobem versão nenhuma: os prazos são comparados com o agora a cada frame (FR-3).
            bool delay = skills.DelayUntil != 0 && ServerClock.Diff(skills.DelayUntil, now) > 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                ref var slot = ref _slots[i];
                bool ready = slot.Look == HotbarSlotLook.Ready;
                bool globalDelay = ready && delay;
                bool cooldown = ready && skills.TryGetCooldown(slot.SkillId, out uint until) && ServerClock.Diff(until, now) > 0;
                if (slot.GlobalDelay == globalDelay && slot.Cooldown == cooldown) continue;
                slot.GlobalDelay = globalDelay;
                slot.Cooldown = cooldown;
                changed = true;
            }
            if (changed) _version++;
            return changed;
        }

        // Os 38 slots da versão atual, sem os véus.
        void Rebuild(WorldSession session, SkillDatabase db)
        {
            _session = session;
            _db = db;
            _builtTab = _tab;
            _builtHotkeys = session.Hotkeys.Version;
            _builtSkills = session.Skills.Version;
            _builtInventory = session.Inventory.Version;
            for (int i = 0; i < _slots.Length; i++) _slots[i] = Build(session.Hotkeys.Get(_tab, i));
        }

        HotbarSlot Build(in HotkeyEntry entry)
        {
            if (IsItem(entry)) return BuildItem(entry.Id);
            if (!entry.IsSkill) return new HotbarSlot { Look = HotbarSlotLook.Empty, Sp = -1 };

            int id = (int)entry.Id;
            if (!_session.Skills.TryGet(id, out var own) || own.Level <= 0)
                return new HotbarSlot { SkillId = id, Look = HotbarSlotLook.NotLearned, Sp = -1 };

            int level = SlotLevel(entry, own.Level);
            int sp = _db != null ? _db.SpCost(id, level) : -1;
            if (sp < 0 && level == own.Level) sp = own.Sp;   // o servidor só dá o SP do nível aprendido
            return new HotbarSlot { SkillId = id, Level = level, Look = HotbarSlotLook.Ready, Sp = sp };
        }

        // Tipo item com id 0 é o slot vazio.
        static bool IsItem(in HotkeyEntry entry) => entry.Type == HotkeyEntry.TypeItem && entry.Id != 0;

        // SPEC-0026 FR-19: o total carregado, não o gravado no atalho (D8).
        HotbarSlot BuildItem(uint itemId)
        {
            int amount = _session.Inventory.CountOf(itemId);
            var look = amount > 0 ? HotbarSlotLook.Item : HotbarSlotLook.ItemMissing;
            return new HotbarSlot { ItemId = itemId, Amount = amount, Look = look, Sp = -1 };
        }

        // FR-5: o nível gravado só vale com níveis separados e até o aprendido; o gravado nunca é reescrito por isso.
        int SlotLevel(in HotkeyEntry entry, int learned) =>
            SeparateLevels((int)entry.Id) && entry.Count >= 1 && entry.Count <= learned ? entry.Count : learned;

        bool SeparateLevels(int skillId) => _db != null && _db.TryGetSkill(skillId, out var rec) && rec.SeparateLevels;

        /// <summary>
        /// Clique ou tecla (FR-1): lê a entrada atual, mesmo com as barras escondidas. Item: usa ou veste o de menor índice com
        /// esse id (SPEC-0026 FR-20) e devolve <see cref="SkillUseResult.NoData"/>, pois nenhuma skill foi usada.
        /// </summary>
        public SkillUseResult Use(int index)
        {
            if (_session == null) return SkillUseResult.NoData;
            var entry = _session.Hotkeys.Get(_tab, index);
            if (IsItem(entry)) _session.Inventory.ActivateItem(entry.Id);
            if (!entry.IsSkill) return SkillUseResult.NoData;

            int id = (int)entry.Id;
            int level = 0;   // o aprendido
            if (SeparateLevels(id) && _session.Skills.TryGet(id, out var own)) level = SlotLevel(entry, own.Level);
            return _session.SkillUse.Choose(id, level);
        }

        /// <summary>A skill pode ir para um slot: aprendida e ativa (FR-4).</summary>
        public bool Accepts(int skillId) =>
            _session != null && _session.Skills.TryGet(skillId, out var own) && own.Level > 0 && own.Target != SkillTarget.Passive;

        /// <summary>Põe a skill no slot da versão atual; recusada por <see cref="Accepts"/>: nada muda.</summary>
        public void Assign(int index, int skillId, int level)
        {
            if (!Accepts(skillId)) return;
            // D3: sem níveis separados grava o aprendido, para o servidor e outros clientes não verem nível 0.
            if (!SeparateLevels(skillId) && _session.Skills.TryGet(skillId, out var own)) level = own.Level;
            _session.Hotkeys.SetSkill(_tab, index, skillId, level);
        }

        /// <summary>O item pode ir para um slot: consumível, equipamento ou munição (SPEC-0026 FR-18).</summary>
        public bool AcceptsItem(ushort inventoryIndex) =>
            _session != null && _session.Inventory.TryGet(inventoryIndex, out var item) && (item.Usable || item.Equippable);

        /// <summary>Põe o id do item no slot da versão atual; recusado por <see cref="AcceptsItem"/>: nada muda.</summary>
        public void AssignItem(int index, ushort inventoryIndex)
        {
            if (AcceptsItem(inventoryIndex) && _session.Inventory.TryGet(inventoryIndex, out var item))
                _session.Hotkeys.SetItem(_tab, index, item.ItemId);
        }

        public void Swap(int a, int b) => _session?.Hotkeys.Swap(_tab, a, b);

        public void Clear(int index) => _session?.Hotkeys.Clear(_tab, index);
    }
}
