using System;
using Uninarok.Map;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>Posição atual de uma entidade (pés, mundo) pelo id de servidor; false = não existe ou saiu de vista.
    /// Thread principal (SPEC-0012 FR-13, plano 4.12).</summary>
    public interface IEffectEntities
    {
        bool TryGetPosition(uint id, out Vector3 feet);
    }

    public enum EffectEndKind : byte { None, Entity, Transform, Cell, Point }

    /// <summary>Uma ponta de um efeito: a âncora ou a outra (SPEC-0012 FR-13, plano 4.12).</summary>
    public readonly struct EffectEnd
    {
        public readonly EffectEndKind Kind;
        /// <summary><see cref="EffectEndKind.Entity"/>.</summary>
        public readonly uint EntityId;
        /// <summary><see cref="EffectEndKind.Transform"/> (<c>PlayOn</c> legado, testes).</summary>
        public readonly Transform Transform;
        /// <summary><see cref="EffectEndKind.Point"/>; em <see cref="EffectEndKind.Cell"/>, <see cref="MapData.CellCenter"/>.</summary>
        public readonly Vector3 Point;
        /// <summary><see cref="EffectEndKind.Cell"/>.</summary>
        public readonly int CellX, CellY;

        public static EffectEnd Entity(uint id) => throw new NotImplementedException();

        public static EffectEnd Of(Transform t) => throw new NotImplementedException();

        public static EffectEnd Cell(MapData map, int x, int y) => throw new NotImplementedException();

        public static EffectEnd At(Vector3 point) => throw new NotImplementedException();

        public bool IsSet => throw new NotImplementedException();
    }

    /// <summary>Contexto de reprodução de um efeito: âncora, outra ponta, golpes e semente (SPEC-0012 FR-13, plano 4.12).</summary>
    public readonly struct EffectContext
    {
        /// <summary>Onde o efeito acontece (em geral o alvo; o conjurador nos papéis "no conjurador").</summary>
        public readonly EffectEnd Anchor;
        /// <summary>A outra ponta; <see cref="EffectEndKind.None"/> → a própria âncora.</summary>
        public readonly EffectEnd Other;
        /// <summary>Golpes do resultado do servidor; menor que 1 → 1.</summary>
        public readonly int Hits;
        /// <summary>Sem semente vale a do D19.</summary>
        public readonly bool HasSeed;
        public readonly uint Seed;

        public EffectContext(in EffectEnd anchor, in EffectEnd other = default, int hits = 1) => throw new NotImplementedException();

        public EffectContext(in EffectEnd anchor, in EffectEnd other, int hits, uint seed) => throw new NotImplementedException();
    }
}
