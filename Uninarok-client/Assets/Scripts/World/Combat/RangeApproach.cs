namespace Uninarok.World
{
    /// <summary>
    /// A caminhada até o alcance de um alvo (SPEC-0011 FR-3; SPEC-0015 FR-2; PLAN-0015 D5): a mesma regra para o ataque e para o uso
    /// de skills. A* até a célula do alvo; a caminhada vai à primeira célula desse caminho de onde um alvo parado está ao alcance.
    /// Guarda só o buffer do caminho; não aloca. Thread principal.
    /// </summary>
    public sealed class RangeApproach
    {
        WalkPath _path;

        /// <summary>
        /// Pede o andar para a primeira célula do caminho ao alvo de onde ele está ao alcance <paramref name="range"/>. Célula
        /// ocupada: a próxima; andar longo demais para o servidor: a célula mais distante antes dela que o servidor aceita.
        /// Falso quando nada foi pedido (sem caminho, sem célula ao alcance, nenhuma aceita).
        /// </summary>
        public bool Walk(OwnCharacter own, WorldModel model, int ownSlot, int targetX, int targetY, int range)
        {
            ref readonly var o = ref model[ownSlot];
            if (model.Pathfinder.Search(o.CellX, o.CellY, targetX, targetY, ref _path) != PathResult.Found) return false;

            int first = -1, x, y;
            for (int i = 0; i < _path.Length && first < 0; i++)
            {
                CellAt(i, out x, out y);
                if (AttackRange.CanStrike(model.Pathfinder, x, y, targetX, targetY, range, false)) first = i;
            }
            if (first < 0) return false;
            for (int i = first; i < _path.Length; i++)
            {
                CellAt(i, out x, out y);
                var result = own.WalkFor(x, y);
                if (result == WalkRequestResult.Sent) return true;
                if (result != WalkRequestResult.Occupied) break;
            }
            for (int i = first - 1; i >= 0; i--)
            {
                CellAt(i, out x, out y);
                if (own.WalkFor(x, y) == WalkRequestResult.Sent) return true;
            }
            return false;
        }

        /// <summary>A célula depois do passo <paramref name="index"/> do último caminho buscado.</summary>
        internal void CellAt(int index, out int x, out int y) => CellAt(in _path, index, out x, out y);

        /// <summary>A célula depois do passo <paramref name="index"/> de <paramref name="path"/>.</summary>
        internal static void CellAt(in WalkPath path, int index, out int x, out int y)
        {
            x = path.StartX;
            y = path.StartY;
            for (int i = 0; i <= index; i++)
            {
                x += HerculesPathfinder.Dx(path.Step(i));
                y += HerculesPathfinder.Dy(path.Step(i));
            }
        }
    }
}
