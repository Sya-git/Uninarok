using System;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.World
{
    /// <summary>
    /// Unidades de skill de chão do mapa, entidades do modelo fora de <c>Entity</c> (SPEC-0015 FR-11; PLAN-0015 D13). A mesma
    /// unidade que chega de novo é atualizada no lugar; a escondida fica, sem desenho. Remover mantém a ordem. O vetor nasce no
    /// construtor e só cresce se o mapa tiver mais unidades do que cabem (FR-15). Thread principal.
    /// </summary>
    public sealed class SkillUnits
    {
        const int InitialCapacity = 512;

        SkillUnit[] _units = new SkillUnit[InitialCapacity];
        int _count;

        public int Count => _count;

        public ref readonly SkillUnit this[int i]
        {
            get
            {
                if ((uint)i >= (uint)_count) throw new ArgumentOutOfRangeException(nameof(i));
                return ref _units[i];
            }
        }

        public bool TryGet(uint id, out int index)
        {
            for (int i = 0; i < _count; i++)
                if (_units[i].Id == id) { index = i; return true; }
            index = -1;
            return false;
        }

        /// <summary>Cria a unidade ou atualiza a que tem o mesmo id; devolve o índice.</summary>
        internal int Upsert(in SKILL_UNIT_ENTRY p)
        {
            int version = 1;
            if (TryGet(p.UnitId, out int i)) version = _units[i].Version + 1;
            else
            {
                if (_count == _units.Length) Array.Resize(ref _units, _units.Length * 2);
                i = _count++;
            }
            _units[i] = new SkillUnit
            {
                Id = p.UnitId, CreatorId = p.CreatorId, UnitType = p.Job, Radius = p.Radius, Level = p.Level,
                X = p.X, Y = p.Y, Visible = p.IsVisible != 0, Version = version,
            };
            return i;
        }

        internal bool Remove(uint id, out SkillUnit removed)
        {
            if (!TryGet(id, out int i))
            {
                removed = default;
                return false;
            }
            removed = _units[i];
            _count--;
            Array.Copy(_units, i + 1, _units, i, _count - i);
            _units[_count] = default;
            return true;
        }

        internal void Clear()
        {
            Array.Clear(_units, 0, _count);
            _count = 0;
        }
    }
}
