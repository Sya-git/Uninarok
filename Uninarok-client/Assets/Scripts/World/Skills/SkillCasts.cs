using System;

namespace Uninarok.World
{
    /// <summary>
    /// Os casts em andamento por slot do modelo (SPEC-0015 FR-5, FR-6; PLAN-0015 4.2). Um novo cast no slot substitui o anterior.
    /// O vetor nasce no construtor: nada se aloca depois (FR-15). Thread principal.
    /// </summary>
    public sealed class SkillCasts
    {
        readonly SkillCast[] _casts;
        int _generation;
        int _ownSlot = -1;

        public SkillCasts(int slots = 2048)
        {
            if (slots < 1) throw new ArgumentOutOfRangeException(nameof(slots));
            _casts = new SkillCast[slots];
        }

        /// <summary>O personagem próprio; a sessão o dá ao entrar no mapa. Um cast dele é o cast próprio.</summary>
        internal uint OwnId { get; set; }

        public int Capacity => _casts.Length;

        /// <summary>O cast do slot; o vazio (<c>Active</c> falso) se não há ou se o slot é inválido.</summary>
        public ref readonly SkillCast Of(int slot)
        {
            if ((uint)slot >= (uint)_casts.Length) return ref Empty;
            return ref _casts[slot];
        }

        static readonly SkillCast Empty = default;

        /// <summary>O cast do personagem próprio ainda não terminou em <paramref name="now"/> (tick do servidor).</summary>
        public bool OwnCasting(uint now)
        {
            if (_ownSlot < 0) return false;
            ref readonly var c = ref _casts[_ownSlot];
            return c.Active && unchecked((int)(now - c.Ends)) < 0;
        }

        /// <summary>A skill do cast próprio registrado (ativo ou já vencido); 0 sem cast próprio.</summary>
        internal int OwnSkillId => _ownSlot >= 0 ? _casts[_ownSlot].SkillId : 0;

        /// <summary>Termina o cast próprio, se houver (recusa, FR-9).</summary>
        internal void EndOwn()
        {
            if (_ownSlot >= 0) End(_ownSlot);
        }

        internal void Begin(int slot, in SkillCast c)
        {
            if ((uint)slot >= (uint)_casts.Length) return;
            ref var d = ref _casts[slot];
            d = c;
            d.Active = true;
            d.Generation = ++_generation;
            if (c.CasterId == OwnId && OwnId != 0) _ownSlot = slot;
            else if (_ownSlot == slot) _ownSlot = -1;
        }

        internal void End(int slot)
        {
            if ((uint)slot >= (uint)_casts.Length) return;
            _casts[slot] = default;
            if (_ownSlot == slot) _ownSlot = -1;
        }

        internal void Clear()
        {
            Array.Clear(_casts, 0, _casts.Length);
            _ownSlot = -1;
        }
    }
}
