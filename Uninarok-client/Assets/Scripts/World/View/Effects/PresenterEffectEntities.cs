using System;
using UnityEngine;
using Uninarok.Effects;

namespace Uninarok.World.View
{
    /// <summary>
    /// As pontas de entidade dos efeitos sobre a vista (SPEC-0012 FR-13, FR-6; plano 4.12, D49): a posição (pés) da unidade
    /// que <see cref="WorldPresenter.ViewOf"/> mostra para o id de servidor. Uma unidade que não é mostrada responde false.
    /// Só lê e não aloca. Thread principal.
    /// </summary>
    public sealed class PresenterEffectEntities : IEffectEntities, IEffectFacings
    {
        readonly WorldPresenter _presenter;

        public PresenterEffectEntities(WorldPresenter presenter) => _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));

        public bool TryGetPosition(uint id, out Vector3 feet)
        {
            var view = _presenter.ViewOf(id);
            if (view == null) // não mostrada, ou destruída junto com a cena
            {
                feet = default;
                return false;
            }
            feet = view.transform.position;
            return true;
        }

        /// <summary>Para onde a unidade está virada (<see cref="Uninarok.Units.UnitView.Facing"/>), no chão: x leste, y = z norte,
        /// unitária (D63). A direção de rede conta de norte no sentido anti-horário, 45° por passo.</summary>
        public bool TryGetFacing(uint id, out Vector2 way)
        {
            var view = _presenter.ViewOf(id);
            if (view == null)
            {
                way = default;
                return false;
            }
            float turn = ((int)view.Facing & 7) * 45f * Mathf.Deg2Rad;
            way = new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn));
            return true;
        }
    }
}
