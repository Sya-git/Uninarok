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

    /// <summary>Opcional, no mesmo objeto de <see cref="EffectRuntime.Entities"/>: a direção no chão (x leste, y = z norte,
    /// unitária) para onde a entidade está virada; false = não informa. Lida uma vez, no vínculo da instância. Thread
    /// principal (SPEC-0012 FR-13, plano 4.12, D63).</summary>
    public interface IEffectFacings
    {
        bool TryGetFacing(uint id, out Vector2 way);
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

        EffectEnd(EffectEndKind kind, uint entityId, Transform transform, Vector3 point, int cellX, int cellY)
        {
            Kind = kind;
            EntityId = entityId;
            Transform = transform;
            Point = point;
            CellX = cellX;
            CellY = cellY;
        }

        public static EffectEnd Entity(uint id) => new EffectEnd(EffectEndKind.Entity, id, null, default, 0, 0);

        /// <summary>Um transform nulo ou destruído dá uma ponta vazia.</summary>
        public static EffectEnd Of(Transform t) =>
            t != null ? new EffectEnd(EffectEndKind.Transform, 0, t, default, 0, 0) : default;

        /// <summary>Um mapa nulo dá uma ponta vazia.</summary>
        public static EffectEnd Cell(MapData map, int x, int y) =>
            map != null ? new EffectEnd(EffectEndKind.Cell, 0, null, map.CellCenter(x, y), x, y) : default;

        public static EffectEnd At(Vector3 point) => new EffectEnd(EffectEndKind.Point, 0, null, point, 0, 0);

        public bool IsSet => Kind != EffectEndKind.None;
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

        public EffectContext(in EffectEnd anchor, in EffectEnd other = default, int hits = 1)
        {
            Anchor = anchor;
            Other = other.IsSet ? other : anchor;
            Hits = hits > 1 ? hits : 1;
            HasSeed = false;
            Seed = 0;
        }

        public EffectContext(in EffectEnd anchor, in EffectEnd other, int hits, uint seed) : this(anchor, other, hits)
        {
            HasSeed = true;
            Seed = seed;
        }
    }
}
