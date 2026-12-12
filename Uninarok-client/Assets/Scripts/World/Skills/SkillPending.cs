using System.Collections.Generic;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// Níveis pendentes do <see cref="SkillWindowModel"/> (FR-3; PLAN-0019 4.4): o <c>Click</c> com pré-requisitos na ordem,
    /// a fila de níveis na ordem somada e a validação depois de mudanças de fora. O Aplicar e o hover entram nas T3.6 e T3.7.
    /// Os buffers nascem no construtor; nada se aloca por frame.
    /// </summary>
    internal sealed class SkillPending
    {
        const int MaxDepth = 16;     // guarda da recursão de pré-requisitos
        const int MaxPlan = 256;     // guarda do que um clique soma

        readonly Dictionary<int, int> _pending = new Dictionary<int, int>(64);   // skill -> níveis pendentes
        readonly List<int> _order = new List<int>(128);                          // um id por nível, na ordem em que foi somado
        readonly List<int> _plan = new List<int>(64);                            // o que o clique em curso somaria
        readonly Dictionary<int, int> _sim = new Dictionary<int, int>(64);       // níveis já vistos na validação
        SkillDatabase _db;
        OwnSkills _skills;
        SkillTabs _tabs;

        public int Total => _order.Count;

        public int Of(int skillId) => _pending.TryGetValue(skillId, out int n) ? n : 0;

        public void Bind(SkillDatabase db, OwnSkills skills, SkillTabs tabs)
        {
            _db = db;
            _skills = skills;
            _tabs = tabs;
        }

        public void Clear()
        {
            _pending.Clear();
            _order.Clear();
        }

        /// <summary>A cabeça da fila (o próximo nível a pedir ao servidor); 0 se vazia.</summary>
        public int Head => _order.Count > 0 ? _order[0] : 0;

        /// <summary>O servidor confirmou o nível da cabeça: sai da fila e de <c>pending</c>.</summary>
        public void PopHead()
        {
            if (_order.Count == 0) return;
            int id = _order[0];
            _order.RemoveAt(0);
            int n = Of(id) - 1;
            if (n > 0) _pending[id] = n; else _pending.Remove(id);
        }

        public int LearnedOf(int id) => Learned(id);

        int Learned(int id) => _skills != null && _skills.TryGet(id, out var own) ? System.Math.Max(own.Level, 0) : 0;

        /// <summary>
        /// O nível <paramref name="level"/> cabe no máximo: <c>MaxLevel</c> do catálogo; sem dado, só o primeiro acima do aprendido
        /// e só com <c>Upgradable</c> do servidor (4.4).
        /// </summary>
        public bool WithinMax(int id, int level)
        {
            if (_db != null && _db.TryGetSkill(id, out var rec) && rec.MaxLevel > 0) return level <= rec.MaxLevel;
            return _skills != null && _skills.TryGet(id, out var own) && own.Upgradable && level <= System.Math.Max(own.Level, 0) + 1;
        }

        int Effective(int id)
        {
            int n = Learned(id) + Of(id);
            for (int k = 0; k < _plan.Count; k++)
                if (_plan[k] == id) n++;
            return n;
        }

        /// <summary>
        /// Clique (4.4): monta o que falta (pré-requisitos antes, depois um nível da skill) e, se cabe em <paramref name="remaining"/>
        /// e em todos os máximos, soma tudo. Devolve false e não muda nada se algo não cabe.
        /// </summary>
        public bool TryRaise(int id, int remaining)
        {
            _plan.Clear();
            if (!Plan(id, 0) || _plan.Count > remaining) { _plan.Clear(); return false; }
            for (int k = 0; k < _plan.Count; k++)
            {
                int s = _plan[k];
                _pending[s] = Of(s) + 1;
                _order.Add(s);
            }
            _plan.Clear();
            return true;
        }

        bool Plan(int id, int depth)
        {
            if (depth > MaxDepth || _plan.Count >= MaxPlan || _tabs == null || !_tabs.InTree(id)) return false;
            if (_db != null)
            {
                var needs = _db.PrerequisitesOf(id);
                for (int k = 0; k < needs.Count; k++)
                {
                    var need = needs.Array[needs.Offset + k];
                    while (Effective(need.SkillId) < need.Level)
                        if (!Plan(need.SkillId, depth + 1)) return false;
                }
            }
            if (!WithinMax(id, Effective(id) + 1)) return false;
            _plan.Add(id);
            return true;
        }

        /// <summary>
        /// Depois de a lista mudar: todos os pendentes ainda cabem? Cada nível da fila precisa estar no máximo e ter os
        /// pré-requisitos no aprendido ou na própria fila antes dele.
        /// </summary>
        public bool StillFits()
        {
            _sim.Clear();
            for (int k = 0; k < _order.Count; k++)
            {
                int id = _order[k];
                _sim.TryGetValue(id, out int before);
                if (!WithinMax(id, Learned(id) + before + 1)) return false;
                if (_db != null)
                {
                    var needs = _db.PrerequisitesOf(id);
                    for (int j = 0; j < needs.Count; j++)
                    {
                        var need = needs.Array[needs.Offset + j];
                        _sim.TryGetValue(need.SkillId, out int have);
                        if (Learned(need.SkillId) + have < need.Level) return false;
                    }
                }
                _sim[id] = before + 1;
            }
            return true;
        }
    }
}
