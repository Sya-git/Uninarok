using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// Cadeia de jobs, abas visíveis, slots com colisão e aba <c>Etc</c> do <see cref="SkillWindowModel"/> (PLAN-0019 4.3).
    /// Os vetores nascem no construtor e só crescem se o catálogo ou a lista pedirem mais; <see cref="Build"/> roda só quando
    /// algo muda (o <c>Sync</c> compara inteiros), nunca por frame.
    /// </summary>
    internal sealed class SkillTabs
    {
        const int MaxChain = 16;       // guarda da cadeia por Parent
        const int MinRows = 6;         // as linhas visíveis na captura
        const int TabCount = 3;

        readonly SkillCell[][] _cells = new SkillCell[TabCount][];
        readonly int[][] _key = new int[TabCount][];    // ordem da lista por célula: profundidade do job << 20 | índice (FR-9)
        readonly int[][] _rows = new int[TabCount][];   // índices das células com skill, na ordem da lista
        readonly int[] _rowCount = new int[TabCount];
        readonly int[] _count = new int[TabCount];
        readonly int[] _used = new int[TabCount];   // maior índice de célula ocupado + 1 (sem as de colisão)
        readonly int[] _chain = new int[MaxChain];
        int _chainCount;
        SkillDatabase _db;
        OwnSkills _skills;
        readonly SkillPending _pending;
        int _points;                    // pontos restantes que o azul considera (FR-3)
        Dictionary<int, int> _chosen;   // skill -> nível escolhido do jogador (FR-4); só vale em skills com SeparateLevels

        const int HoverCapacity = 64;   // cadeia do hover: a skill e seus pré-requisitos, em buffers fixos
        readonly int[] _hoverIds = new int[HoverCapacity];
        readonly int[] _hoverNeed = new int[HoverCapacity];
        readonly bool[] _missing = new bool[TabCount];
        int _hoverCount, _hoverId;
        SkillTab _hoverTab;

        // Skills da árvore já tratadas (colocadas ou adiadas), para o id repetido e para a Etc.
        readonly List<int> _treeIds;
        readonly List<int> _etcIds;
        // Colisões adiadas: aba, skill; e os pares (job, slot) já avisados.
        readonly List<(int Tab, int Id, int Depth)> _deferred = new List<(int, int, int)>();
        readonly List<(int Job, int Slot)> _warned = new List<(int, int)>();

        public SkillTabs(int capacity, SkillPending pending)
        {
            _pending = pending;
            capacity = Math.Max(capacity, 1);
            for (int t = 0; t < TabCount; t++)
            {
                _cells[t] = new SkillCell[Math.Max(capacity, MinRows * SkillWindowModel.Columns)];
                _key[t] = new int[_cells[t].Length];
                _rows[t] = new int[_cells[t].Length];
                _count[t] = MinRows * SkillWindowModel.Columns;
            }
            _treeIds = new List<int>(capacity);
            _etcIds = new List<int>(capacity);
        }

        /// <summary>A aba <c>Second</c> só existe quando a cadeia tem um job de profundidade 2 ou mais.</summary>
        public bool HasSecond => _chainCount >= 3;

        /// <summary>A aba da classe atual: profundidade do job próprio 0-1 → <c>First</c>, senão <c>Second</c>.</summary>
        public SkillTab CurrentClassTab => _chainCount >= 3 ? SkillTab.Second : SkillTab.First;

        public bool HasTab(SkillTab tab) => tab != SkillTab.Second || HasSecond;

        public int CellCount(SkillTab tab) => HasTab(tab) ? _count[(int)tab] : 0;

        public bool InRange(SkillTab tab, int index) => index >= 0 && index < CellCount(tab);

        public int RowCount(SkillTab tab) => HasTab(tab) ? _rowCount[(int)tab] : 0;

        public int RowCell(SkillTab tab, int row) => row >= 0 && row < RowCount(tab) ? _rows[(int)tab][row] : -1;

        /// <summary>
        /// FR-9: o SP do nível escolhido. Não aprendida: -1. Sem dado no catálogo, o SP do servidor se o escolhido é o aprendido.
        /// </summary>
        public void RefreshSp(ref SkillCell c)
        {
            c.Sp = -1;
            if (c.Learned <= 0) return;
            int sp = _db != null ? _db.SpCost(c.SkillId, c.Chosen) : -1;
            if (sp < 0 && c.Chosen == c.Learned && _skills != null && _skills.TryGet(c.SkillId, out var own)) sp = own.Sp;
            c.Sp = sp;
        }

        public ref SkillCell At(SkillTab tab, int index) => ref _cells[(int)tab][index];

        /// <summary>Refaz as três abas. <paramref name="db"/> nulo ou job fora do catálogo: árvore vazia e a <c>Etc</c> com a lista toda.</summary>
        public void Build(SkillDatabase db, int job, OwnSkills skills, Dictionary<int, int> chosen, int points)
        {
            _chosen = chosen;
            _db = db;
            _skills = skills;
            _points = points;
            BuildHoverChain(_hoverId, _hoverTab);   // o hover sobrevive à refeita das abas
            for (int t = 0; t < TabCount; t++)
            {
                Array.Clear(_cells[t], 0, _cells[t].Length);
                Array.Clear(_key[t], 0, _key[t].Length);
                _used[t] = 0;
            }
            _treeIds.Clear();
            _etcIds.Clear();
            _deferred.Clear();
            _warned.Clear();
            _chainCount = 0;

            if (db == null) Debug.LogWarning("[SkillWindow] no skill catalogue: the tree tabs are empty and Etc holds the whole list");
            else BuildChain(db, job);

            if (_chainCount > 0) PlaceTree(db, skills);
            PlaceDeferred(db, skills);
            PlaceEtc(db, skills);

            for (int t = 0; t < TabCount; t++)
            {
                int rows = Math.Max(MinRows, (_used[t] + SkillWindowModel.Columns - 1) / SkillWindowModel.Columns);
                _count[t] = rows * SkillWindowModel.Columns;
                BuildRows(t);
            }
            RefreshMissing();
        }

        // Células com skill por chave crescente (inserção: poucas dezenas, só quando algo muda).
        void BuildRows(int t)
        {
            if (_rows[t].Length < _cells[t].Length) _rows[t] = new int[_cells[t].Length];
            int n = 0;
            var rows = _rows[t];
            var cells = _cells[t];
            var keys = _key[t];
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].SkillId == 0) continue;
                int at = n++;
                while (at > 0 && keys[rows[at - 1]] > keys[i]) { rows[at] = rows[at - 1]; at--; }
                rows[at] = i;
            }
            _rowCount[t] = n;
        }

        // Da raiz ao job próprio; job < 0 (sem personagem) ou fora do catálogo: cadeia vazia.
        void BuildChain(SkillDatabase db, int job)
        {
            if (job < 0) return;
            int n = 0;
            int cur = job;
            while (n < MaxChain && db.TryGetJob(cur, out var rec))
            {
                _chain[n++] = cur;
                if (rec.Parent < 0 || rec.Parent == cur) break;
                cur = rec.Parent;
            }
            if (n == 0)
            {
                Debug.LogWarning($"[SkillWindow] job {job} is not in the skill catalogue: the tree tabs are empty and Etc holds the whole list");
                return;
            }
            Array.Reverse(_chain, 0, n);
            _chainCount = n;
        }

        void PlaceTree(SkillDatabase db, OwnSkills skills)
        {
            for (int depth = 0; depth < _chainCount; depth++)
            {
                db.TryGetJob(_chain[depth], out var rec);
                var ids = db.SkillsOf(rec);
                var slots = db.SlotsOf(rec);
                int tab = depth <= 1 ? (int)SkillTab.First : (int)SkillTab.Second;
                bool warnedNoSlot = false;
                for (int k = 0; k < ids.Count; k++)
                {
                    int id = ids.Array[ids.Offset + k];
                    if (_treeIds.Contains(id)) continue;   // id repetido: vale o job mais raso
                    _treeIds.Add(id);

                    int slot = slots.Array[slots.Offset + k];
                    if (slot >= 0 && IsFree(tab, slot))
                    {
                        Put(tab, slot, id, db, skills, depth);
                        continue;
                    }
                    if (slot < 0)
                    {
                        if (!warnedNoSlot)
                            Debug.LogWarning($"[SkillWindow] job {_chain[depth]} has skills without a tree slot; they go after the last slot");
                        warnedNoSlot = true;
                    }
                    else if (!_warned.Contains((_chain[depth], slot)))
                    {
                        _warned.Add((_chain[depth], slot));
                        Debug.LogWarning($"[SkillWindow] job {_chain[depth]} skill {id} collides on slot {slot}; it goes after the last slot");
                    }
                    _deferred.Add((tab, id, depth));
                }
            }
        }

        // Cada adiada vai para a primeira célula livre depois do maior slot da aba, na ordem em que apareceu.
        void PlaceDeferred(SkillDatabase db, OwnSkills skills)
        {
            if (_deferred.Count == 0) return;
            Span<int> next = stackalloc int[TabCount];
            for (int t = 0; t < TabCount; t++) next[t] = _used[t];
            for (int i = 0; i < _deferred.Count; i++)
            {
                var (tab, id, depth) = _deferred[i];
                Put(tab, next[tab]++, id, db, skills, depth);
            }
        }

        // Etc: a lista do servidor fora da árvore, por id crescente, em células seguidas.
        void PlaceEtc(SkillDatabase db, OwnSkills skills)
        {
            for (int i = 0; i < skills.Count; i++)
            {
                int id = skills[i].Id;
                if (_treeIds.Contains(id)) continue;
                int at = _etcIds.Count;
                _etcIds.Add(id);
                while (at > 0 && _etcIds[at - 1] > id) { _etcIds[at] = _etcIds[at - 1]; at--; }
                _etcIds[at] = id;
            }
            for (int i = 0; i < _etcIds.Count; i++)
                Put((int)SkillTab.Etc, i, _etcIds[i], db, skills, 0);
        }

        /// <summary>A skill está na árvore da cadeia (abas <c>First</c> e <c>Second</c>), não só na <c>Etc</c>.</summary>
        public bool InTree(int id) => _treeIds.Contains(id);

        // O azul sem o hover (4.4): Upgradable do servidor, pontos sobrando (já sem os pendentes) e efetivo (aprendido + pendentes) abaixo do máximo.
        bool IsRaisable(int id, in OwnSkill own)
        {
            if (!own.Upgradable || _points <= 0) return false;
            return _pending.WithinMax(id, Math.Max(own.Level, 0) + _pending.Of(id) + 1);
        }

        // Pendentes, Raisable, o azul e o vermelho do hover de uma célula das abas da árvore (a Etc nunca recebe).
        void Decorate(ref SkillCell cell)
        {
            cell.Pending = _pending.Of(cell.SkillId);
            cell.Raisable = _skills.TryGet(cell.SkillId, out var own) && IsRaisable(cell.SkillId, own);
            cell.Look = cell.Raisable ? SkillCellLook.Blue : SkillCellLook.Plain;
            cell.NeedLevel = 0;
            int at = HoverIndexOf(cell.SkillId);
            if (_hoverCount > 1 && at >= 0)   // só com pré-requisitos (FR-6): a cadeia toda, cumprida ou não, fica vermelha
            {
                cell.Look = SkillCellLook.Red;
                cell.NeedLevel = _hoverNeed[at];
            }
        }

        /// <summary>Os pendentes ou os pontos mudaram: atualiza <c>Pending</c>, <c>Raisable</c> e o azul das células, sem refazer as abas.</summary>
        public void RefreshPending(int points)
        {
            _points = points;
            for (int t = 0; t < TabCount; t++)
            {
                if (t == (int)SkillTab.Etc) continue;
                var cells = _cells[t];
                for (int i = 0; i < cells.Length; i++)
                    if (cells[i].SkillId != 0) Decorate(ref cells[i]);
            }
            RefreshMissing();
        }

        /// <summary>
        /// Hover (FR-6, FR-7): guarda a skill sob o mouse (0 = nenhuma) e a aba dela, monta a cadeia de pré-requisitos e repinta.
        /// </summary>
        public void SetHover(int skillId, SkillTab tab)
        {
            _hoverTab = tab;
            BuildHoverChain(skillId, tab);
            RefreshPending(_points);
        }

        /// <summary>FR-7: a aba tem um pré-requisito da skill sob o mouse ainda não adquirido (pendentes não contam), fora da aba da própria skill.</summary>
        public bool TabMissing(SkillTab tab) => HasTab(tab) && _missing[(int)tab];

        // Cadeia do hover em buffers fixos: a skill (necessário 0) e, recursivamente, os pré-requisitos com o maior nível exigido.
        void BuildHoverChain(int skillId, SkillTab tab)
        {
            _hoverCount = 0;
            _hoverId = 0;
            if (skillId == 0 || tab == SkillTab.Etc || _db == null) return;
            _hoverId = skillId;
            AddChain(skillId, 0, 0);
        }

        void AddChain(int id, int need, int depth)
        {
            int at = HoverIndexOf(id);
            if (at >= 0)
            {
                if (need > _hoverNeed[at]) _hoverNeed[at] = need;
                return;
            }
            if (_hoverCount >= HoverCapacity) return;
            _hoverIds[_hoverCount] = id;
            _hoverNeed[_hoverCount] = need;
            _hoverCount++;
            if (depth >= MaxChain) return;
            var needs = _db.PrerequisitesOf(id);
            for (int k = 0; k < needs.Count; k++)
            {
                var p = needs.Array[needs.Offset + k];
                AddChain(p.SkillId, p.Level, depth + 1);
            }
        }

        int HoverIndexOf(int id)
        {
            for (int k = 0; k < _hoverCount; k++)
                if (_hoverIds[k] == id) return k;
            return -1;
        }

        // Marca a aba de cada pré-requisito da cadeia com aprendido abaixo do exigido, menos a aba da skill sob o mouse.
        void RefreshMissing()
        {
            for (int t = 0; t < TabCount; t++) _missing[t] = false;
            if (_hoverCount <= 1 || _skills == null) return;
            for (int k = 1; k < _hoverCount; k++)
            {
                int id = _hoverIds[k];
                int learned = _skills.TryGet(id, out var own) ? Math.Max(own.Level, 0) : 0;
                if (learned >= _hoverNeed[k]) continue;
                for (int t = 0; t < (int)SkillTab.Etc; t++)
                {
                    if (t == (int)_hoverTab || !HasTab((SkillTab)t) || !HasSkill(t, id)) continue;
                    _missing[t] = true;
                }
            }
        }

        bool HasSkill(int tab, int id)
        {
            var cells = _cells[tab];
            for (int i = 0; i < cells.Length; i++)
                if (cells[i].SkillId == id) return true;
            return false;
        }

        bool IsFree(int tab, int index) => index >= _cells[tab].Length || _cells[tab][index].SkillId == 0;

        void Put(int tab, int index, int id, SkillDatabase db, OwnSkills skills, int depth)
        {
            if (index >= _cells[tab].Length)
            {
                int rows = index / SkillWindowModel.Columns + 1;
                Array.Resize(ref _cells[tab], rows * SkillWindowModel.Columns);
                Array.Resize(ref _key[tab], rows * SkillWindowModel.Columns);
            }
            _key[tab][index] = depth << 20 | index;
            ref var cell = ref _cells[tab][index];
            cell = default;
            cell.SkillId = id;
            cell.Sp = -1;
            cell.Target = SkillTarget.Passive;
            if (db != null && db.TryGetSkill(id, out var rec)) cell.SeparateLevels = rec.SeparateLevels;
            if (skills.TryGet(id, out var own) && own.Level > 0)
            {
                cell.Learned = own.Level;
                cell.Chosen = own.Level;   // sem entrada do jogador acompanha o aprendido
                if (cell.SeparateLevels && _chosen != null && _chosen.TryGetValue(id, out int level) && level >= 1 && level < own.Level)
                    cell.Chosen = level;
                cell.Target = own.Target;
                RefreshSp(ref cell);
            }
            else if (skills.TryGet(id, out own))
            {
                cell.Target = own.Target;
            }
            if (tab != (int)SkillTab.Etc) Decorate(ref cell);
            if (index + 1 > _used[tab]) _used[tab] = index + 1;
        }
    }
}
