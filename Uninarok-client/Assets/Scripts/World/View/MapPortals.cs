using System.Collections.Generic;
using Uninarok.World;

namespace Uninarok.World.View
{
    /// <summary>
    /// Os portais do mapa (SPEC-0006 FR-16, PLAN-0006 4.17): uma entidade de job 45 toca o efeito 321 em laço na célula dela,
    /// uma vez por id, já completo (como no cliente, sem esperar os anéis entrarem um a um); o job 139 (portal oculto) não gera nada. Quando a entidade some ou o mapa muda, o grupo do efeito acaba.
    /// O sprite do job 45 continua sem desenho (SPEC-0009 FR-2): só o efeito aparece. Só a thread principal.
    /// </summary>
    public sealed class MapPortals
    {
        /// <summary>Job do portal visível (SPEC-0006 FR-16).</summary>
        public const int PortalJob = 45;
        /// <summary>Job do portal oculto: não gera efeito.</summary>
        public const int HiddenPortalJob = 139;
        /// <summary>O efeito do portal na tabela da SPEC-0014.</summary>
        public const int PortalEffect = 321;

        readonly SkillMoments _moments;
        // Id da entidade -> grupo do efeito dela.
        readonly Dictionary<uint, int> _groups = new Dictionary<uint, int>();

        public MapPortals(SkillMoments moments)
        {
            _moments = moments ?? throw new System.ArgumentNullException(nameof(moments));
        }

        /// <summary>Quantos portais têm efeito tocando agora.</summary>
        public int Count => _groups.Count;

        /// <summary>A entidade <paramref name="unitId"/> está à vista na célula (<paramref name="x"/>, <paramref name="y"/>); repetir não duplica.</summary>
        /// <param name="now">O relógio do servidor, em ms, em que o efeito começa.</param>
        public void Observe(uint unitId, int job, short x, short y, uint now)
        {
            if (job != PortalJob || _groups.ContainsKey(unitId)) return;
            int group = _moments.BeginGroup();
            if (group < 0) return; // sem grupo livre: um laço sem quem o termine não é iniciado
            _groups.Add(unitId, group);
            _moments.StartEffect(PortalEffect, new SkillPlace(SkillPlaceKind.Cell, x: x, y: y), now, group, loop: true, unit: true, warm: true);
        }

        /// <summary>A entidade saiu da lista do servidor: termina o grupo dela (se houver).</summary>
        public void Remove(uint unitId)
        {
            if (!_groups.Remove(unitId, out int group)) return;
            _moments.EndGroup(group);
        }

        /// <summary>Troca de mapa (<c>LeaveMap</c>): termina todos os grupos.</summary>
        public void Clear()
        {
            foreach (var group in _groups.Values) _moments.EndGroup(group);
            _groups.Clear();
        }
    }
}
