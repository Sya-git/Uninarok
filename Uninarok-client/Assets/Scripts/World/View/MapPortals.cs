using System;
using Uninarok.World;

namespace Uninarok.World.View
{
    /// <summary>
    /// Os portais do mapa (SPEC-0006 FR-16, PLAN-0006 4.17): uma entidade de job 45 toca o efeito 321 em laço na célula dela,
    /// uma vez por id; o job 139 (portal oculto) não gera nada. Quando a entidade some ou o mapa muda, o grupo do efeito acaba.
    /// Esqueleto da T16.2: o corpo entra na T16.3.
    /// </summary>
    public sealed class MapPortals
    {
        /// <summary>Job do portal visível (SPEC-0006 FR-16).</summary>
        public const int PortalJob = 45;
        /// <summary>Job do portal oculto: não gera efeito.</summary>
        public const int HiddenPortalJob = 139;
        /// <summary>O efeito do portal na tabela da SPEC-0014.</summary>
        public const int PortalEffect = 321;

        public MapPortals(SkillMoments moments) => throw new NotImplementedException("T16.3");

        /// <summary>Quantos portais têm efeito tocando agora.</summary>
        public int Count => throw new NotImplementedException("T16.3");

        /// <summary>A entidade <paramref name="unitId"/> está à vista na célula (<paramref name="x"/>, <paramref name="y"/>); repetir não duplica.</summary>
        /// <param name="now">O relógio do servidor, em ms, em que o efeito começa.</param>
        public void Observe(uint unitId, int job, short x, short y, uint now) => throw new NotImplementedException("T16.3");

        /// <summary>A entidade saiu da lista do servidor: termina o grupo dela (se houver).</summary>
        public void Remove(uint unitId) => throw new NotImplementedException("T16.3");

        /// <summary>Troca de mapa (<c>LeaveMap</c>): termina todos os grupos.</summary>
        public void Clear() => throw new NotImplementedException("T16.3");
    }
}
