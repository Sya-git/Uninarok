using System;
using UnityEngine;

namespace Uninarok.World.View
{
    /// <summary>
    /// O palco dos efeitos de skills sobre a vista (SPEC-0015 FR-10; PLAN-0015 4.6): as unidades vêm de
    /// <see cref="WorldPresenter.ViewOf"/> e as células de <c>MapData.CellCenter</c> do mapa do apresentador. Só lê.
    /// </summary>
    public sealed class PresenterSkillStage : ISkillStage
    {
        readonly WorldPresenter _presenter;

        public PresenterSkillStage(WorldPresenter presenter) => _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));

        public bool TryUnit(uint id, out Transform unit)
        {
            var view = _presenter.ViewOf(id);
            if (ReferenceEquals(view, null) || view == null) { unit = null; return false; }
            unit = view.transform;
            return true;
        }

        public bool TryUnitPosition(uint id, out Vector3 p)
        {
            if (TryUnit(id, out var t)) { p = t.position; return true; }
            p = default;
            return false;
        }

        public Vector3 Cell(int x, int y) => _presenter.Map != null ? _presenter.Map.CellCenter(x, y) : Vector3.zero;
    }
}
