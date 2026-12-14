using System;
using Uninarok.Networking.Data;

namespace Uninarok.World
{
    /// <summary>
    /// The own character's status as the server last said it (SPEC-0011 FR-1; PLAN-0011 4.2): from the selected character at
    /// entry, then from every status packet, also before the map is loaded. It lives in <c>WorldSession</c> and is kept across
    /// maps. Only the session writes it; views read it by <see cref="Version"/>. Death is never taken from it.
    /// </summary>
    public sealed class OwnStatus
    {
        // enum status_point_types (PARAMETER_CHANGE.md, LONG_PARAMETER_CHANGE.md)
        internal const ushort VarBaseExp = 1, VarJobExp = 2, VarHp = 5, VarMaxHp = 6, VarSp = 7, VarMaxSp = 8, VarBaseLevel = 11,
                              VarSkillPoint = 12, VarNextBaseExp = 22, VarNextJobExp = 23, VarWeight = 24, VarMaxWeight = 25,
                              VarJobLevel = 55, VarZeny = 20;

        /// <summary>Cor do peso no rodapé do inventário (SPEC-0026 FR-17).</summary>
        public enum WeightColour : byte { None, Orange, Red }

        public long Hp, MaxHp, Sp, MaxSp, BaseExp, JobExp, NextBaseExp, NextJobExp;
        /// <summary><see cref="AttackRange"/> is 1 until the server says.</summary>
        public int BaseLevel, JobLevel, AttackRange = 1;
        /// <summary>Pontos de skill que o servidor disse (SPEC-0019 FR-2); nunca calculados no cliente.</summary>
        public int SkillPoints;
        /// <summary>Peso atual e máximo, em décimos da unidade mostrada (SPEC-0026 FR-17).</summary>
        public long Weight, MaxWeight;
        /// <summary>Zeny do personagem (SPEC-0022 FR-15).</summary>
        public long Zeny;

        /// <summary>(antes, depois), só quando um pacote aumenta o zeny; a carga inicial e o gasto não geram.</summary>
        public event Action<long, long> ZenyChanged;

        const int RedWeightPercent = 90;

        /// <summary>"atual / máximo" na unidade mostrada; o servidor conta em décimos dela.</summary>
        public string WeightText() => $"{Weight / 10} / {MaxWeight / 10}";

        /// <summary>
        /// Vermelho a partir de 90% do máximo; laranja a partir do limite de "pesado" do servidor
        /// (<paramref name="overweightPercent"/>, 0 se ele não o disse). Sem máximo, sem cor (SPEC-0026 FR-17).
        /// </summary>
        public WeightColour WeightColourFor(int overweightPercent)
        {
            if (MaxWeight == 0) return WeightColour.None;
            if (Weight * 100 >= MaxWeight * RedWeightPercent) return WeightColour.Red;
            if (overweightPercent > 0 && Weight * 100 >= MaxWeight * overweightPercent) return WeightColour.Orange;
            return WeightColour.None;
        }

        /// <summary>Changes when any value changes.</summary>
        public int Version { get; private set; }

        /// <summary>The selected character at the first entry; the next-level values and the range come from the server.</summary>
        internal void From(in CharInfo c)
        {
            Reset();
            Hp = c.Hp;
            MaxHp = c.MaxHp;
            Sp = c.Sp;
            MaxSp = c.MaxSp;
            BaseLevel = c.BaseLevel;
            JobLevel = c.JobLevel;
            SkillPoints = c.SkillPoint;
            BaseExp = unchecked((long)c.BaseExp);
            JobExp = unchecked((long)c.JobExp);
            Zeny = c.Zeny; // carga inicial: sem ZenyChanged
        }

        /// <summary>A <c>PARAMETER_CHANGE</c>; false when the variable is not one of the status or did not change.</summary>
        internal bool SetParameter(ushort varId, int value)
        {
            switch (varId)
            {
                case VarHp: return Set(ref Hp, value);
                case VarMaxHp: return Set(ref MaxHp, value);
                case VarSp: return Set(ref Sp, value);
                case VarMaxSp: return Set(ref MaxSp, value);
                case VarBaseLevel: return Set(ref BaseLevel, value);
                case VarJobLevel: return Set(ref JobLevel, value);
                case VarSkillPoint: return Set(ref SkillPoints, value);
                case VarWeight: return Set(ref Weight, value);
                case VarMaxWeight: return Set(ref MaxWeight, value);
                case VarZeny: return SetZeny(value);
                default: return false;
            }
        }

        /// <summary>A <c>LONG_PARAMETER_CHANGE</c>; false when the variable is not one of the status or did not change.</summary>
        internal bool SetLongParameter(ushort varId, long value)
        {
            switch (varId)
            {
                case VarBaseExp: return Set(ref BaseExp, value);
                case VarJobExp: return Set(ref JobExp, value);
                case VarNextBaseExp: return Set(ref NextBaseExp, value);
                case VarNextJobExp: return Set(ref NextJobExp, value);
                case VarZeny: return SetZeny(value);
                default: return false;
            }
        }

        internal void SetAttackRange(int range) => Set(ref AttackRange, Math.Max(0, range));

        /// <summary>Another character or login: nothing of the old one counts.</summary>
        internal void Reset()
        {
            Hp = MaxHp = Sp = MaxSp = BaseExp = JobExp = NextBaseExp = NextJobExp = 0;
            BaseLevel = JobLevel = SkillPoints = 0;
            Weight = MaxWeight = Zeny = 0;
            AttackRange = 1;
            Version++;
        }

        bool SetZeny(long value)
        {
            long before = Zeny;
            if (!Set(ref Zeny, value)) return false;
            if (value > before) ZenyChanged?.Invoke(before, value);
            return true;
        }

        bool Set(ref long field, long value)
        {
            if (field == value) return false;
            field = value;
            Version++;
            return true;
        }

        bool Set(ref int field, int value)
        {
            if (field == value) return false;
            field = value;
            Version++;
            return true;
        }
    }
}
