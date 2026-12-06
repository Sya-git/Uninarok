using System;
using UnityEngine;

namespace Uninarok.World.View
{
    /// <summary>
    /// O cursor de uma skill armada (SPEC-0015 FR-2, FR-5; PLAN-0015 4.8): armada, o mouse mostra a ação <c>TargetCursorAction</c> de
    /// <c>cursors.act</c> (SPEC-0014) e, desarmada, volta ao que era. Numa skill de chão o <see cref="CellCursor"/> some e o
    /// <c>CellMarkerEffect</c> (SPEC-0014) toca em laço na célula sob o mouse, seguindo-a. O efeito é pedido ao
    /// <see cref="SkillMoments"/> (um grupo por célula), então quem o move é o jogador de efeitos. Não aloca por frame. Thread principal.
    /// </summary>
    public sealed class SkillCursor
    {
        readonly MouseCursor _mouse;
        readonly CellCursor _cell;
        readonly SkillMoments _moments;
        readonly Func<uint> _now;
        readonly int _targetAction, _markerEffect;

        bool _armed;
        int _group = -1;
        int _markerX = -1, _markerY = -1;

        /// <param name="targetAction">A ação do cursor de alvo (<c>TargetCursorAction</c>); negativa: o cursor não troca.</param>
        /// <param name="markerEffect">O efeito do marcador de célula (<c>CellMarkerEffect</c>); negativo: sem marcador.</param>
        /// <param name="now">O relógio do servidor.</param>
        public SkillCursor(MouseCursor mouse, CellCursor cell, SkillMoments moments, Func<uint> now, int targetAction, int markerEffect)
        {
            _mouse = mouse;
            _cell = cell;
            _moments = moments;
            _now = now;
            _targetAction = targetAction;
            _markerEffect = markerEffect;
        }

        /// <summary>O cursor de alvo está valendo.</summary>
        public bool Armed => _armed;

        /// <summary>O marcador de célula está pedido.</summary>
        public bool MarkerShown => _group >= 0;

        /// <summary>A célula do marcador; -1 sem marcador.</summary>
        public int MarkerX => _markerX;
        public int MarkerY => _markerY;

        /// <summary>Uma vez por frame, depois de o <see cref="OwnInput"/> decidir o cursor da célula.</summary>
        public void Update(SkillUseState state, SkillTarget target, bool over, int x, int y)
        {
            bool armed = state == SkillUseState.Armed;
            if (armed != _armed)
            {
                _armed = armed;
                if (_targetAction >= 0) _mouse?.ShowAction(armed ? _targetAction : -1);
            }
            if (armed && target == SkillTarget.Ground)
            {
                _cell?.Hide();
                if (over && _markerEffect >= 0) Follow(x, y);
                else EndMarker();
            }
            else EndMarker();
        }

        void Follow(int x, int y)
        {
            if (_group >= 0 && x == _markerX && y == _markerY) return;
            EndMarker();
            if (_moments == null || _now == null) return;
            _group = _moments.BeginGroup();
            if (_group < 0) return;
            _markerX = x;
            _markerY = y;
            _moments.StartEffect(_markerEffect, new SkillPlace(SkillPlaceKind.Cell, x: (short)x, y: (short)y), _now(), _group, true);
        }

        void EndMarker()
        {
            if (_group >= 0) _moments.EndGroup(_group);
            _group = -1;
            _markerX = _markerY = -1;
        }
    }
}
