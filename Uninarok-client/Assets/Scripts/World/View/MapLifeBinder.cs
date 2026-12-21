using System;

namespace Uninarok.World.View
{
    /// <summary>
    /// A ligação da vida do mapa (SPEC-0006, PLAN-0006 4.17 e 4.18): recebe do <see cref="WorldPresenter"/> as entidades que
    /// aparecem e somem e do <c>WorldBootstrap</c> a saída do mapa. Começa com os portais (T16.3); a T17.10 estende com clima e noite.
    /// Só a thread principal; chamado quando a entidade aparece ou some, nunca a cada quadro.
    /// </summary>
    public sealed class MapLifeBinder
    {
        readonly Func<uint> _now;

        public MapLifeBinder(SkillMoments moments, Func<uint> now)
        {
            Portals = new MapPortals(moments);
            _now = now ?? throw new ArgumentNullException(nameof(now));
        }

        /// <summary>Os portais (job 45) do mapa.</summary>
        public MapPortals Portals { get; }

        /// <summary>A entidade <paramref name="e"/> passou a ser mostrada.</summary>
        public void Appeared(in Entity e)
        {
            if (e.IsItem) return;
            Portals.Observe(e.Id, e.Look.Job, (short)e.CellX, (short)e.CellY, _now());
        }

        /// <summary>A entidade <paramref name="id"/> deixou de ser mostrada.</summary>
        public void Disappeared(uint id) => Portals.Remove(id);

        /// <summary>Troca de mapa ou fim da sessão (<c>LeaveMap</c>): termina tudo o que era do mapa.</summary>
        public void Leave() => Portals.Clear();
    }
}
