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
        readonly int[] _count = new int[TabCount];
        readonly int[] _used = new int[TabCount];   // maior índice de célula ocupado + 1 (sem as de colisão)
        readonly int[] _chain = new int[MaxChain];
        int _chainCount;
        Dictionary<int, int> _chosen;   // skill -> nível escolhido do jogador (FR-4); só vale em skills com SeparateLevels

        // Skills da árvore já tratadas (colocadas ou adiadas), para o id repetido e para a Etc.
        readonly List<int> _treeIds;
        readonly List<int> _etcIds;
        // Colisões adiadas: aba, skill; e os pares (job, slot) já avisados.
        readonly List<(int Tab, int Id)> _deferred = new List<(int, int)>();
        readonly List<(int Job, int Slot)> _warned = new List<(int, int)>();

        public SkillTabs(int capacity)
        {
            capacity = Math.Max(capacity, 1);
            for (int t = 0; t < TabCount; t++)
            {
                _cells[t] = new SkillCell[Math.Max(capacity, MinRows * SkillWindowModel.Columns)];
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

        public ref SkillCell At(SkillTab tab, int index) => ref _cells[(int)tab][index];

        /// <summary>Refaz as três abas. <paramref name="db"/> nulo ou job fora do catálogo: árvore vazia e a <c>Etc</c> com a lista toda.</summary>
        public void Build(SkillDatabase db, int job, OwnSkills skills, Dictionary<int, int> chosen)
        {
            _chosen = chosen;
            for (int t = 0; t < TabCount; t++)
            {
                Array.Clear(_cells[t], 0, _cells[t].Length);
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
            }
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
                        Put(tab, slot, id, db, skills);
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
                    _deferred.Add((tab, id));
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
                var (tab, id) = _deferred[i];
                Put(tab, next[tab]++, id, db, skills);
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
                Put((int)SkillTab.Etc, i, _etcIds[i], db, skills);
        }

        bool IsFree(int tab, int index) => index >= _cells[tab].Length || _cells[tab][index].SkillId == 0;

        void Put(int tab, int index, int id, SkillDatabase db, OwnSkills skills)
        {
            if (index >= _cells[tab].Length)
            {
                int rows = index / SkillWindowModel.Columns + 1;
                Array.Resize(ref _cells[tab], rows * SkillWindowModel.Columns);
            }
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
            }
            else if (skills.TryGet(id, out own))
            {
                cell.Target = own.Target;
            }
            if (index + 1 > _used[tab]) _used[tab] = index + 1;
        }
    }
}
