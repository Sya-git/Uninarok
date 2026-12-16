using System;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;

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
                              VarJobLevel = 55, VarZeny = 20, VarStatusPoint = 9;

        // Valores de combate (SPEC-0027 FR-9; PLAN-0027 E4)
        internal const ushort VarAtk1 = 41, VarAtk2 = 42, VarMatk1 = 43, VarMatk2 = 44, VarDef1 = 45, VarDef2 = 46, VarMdef1 = 47,
                              VarMdef2 = 48, VarHit = 49, VarFlee1 = 50, VarFlee2 = 51, VarCritical = 52, VarAspd = 53;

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
        /// <summary>Pontos de atributo disponíveis, como o servidor disse (SPEC-0027 FR-9).</summary>
        public int StatusPoints;
        /// <summary>
        /// Valores de combate crus, com o nome da variável do servidor (SPEC-0027 FR-9). <see cref="Flee2"/> e
        /// <see cref="Critical"/> já vêm divididos por 10; <see cref="Aspd"/> é o <c>amotion</c>.
        /// </summary>
        public int Atk1, Atk2, Matk1, Matk2, Def1, Def2, Mdef1, Mdef2, Hit, Flee1, Flee2, Critical, Aspd;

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
                case VarStatusPoint: return Set(ref StatusPoints, value);
                case VarAtk1: return Set(ref Atk1, value);
                case VarAtk2: return Set(ref Atk2, value);
                case VarMatk1: return Set(ref Matk1, value);
                case VarMatk2: return Set(ref Matk2, value);
                case VarDef1: return Set(ref Def1, value);
                case VarDef2: return Set(ref Def2, value);
                case VarMdef1: return Set(ref Mdef1, value);
                case VarMdef2: return Set(ref Mdef2, value);
                case VarHit: return Set(ref Hit, value);
                case VarFlee1: return Set(ref Flee1, value);
                case VarFlee2: return Set(ref Flee2, value);
                case VarCritical: return Set(ref Critical, value);
                case VarAspd: return Set(ref Aspd, value);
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

        /// <summary>Pontos e valores de combate do <c>0x00BD</c>; os atributos e custos são do <c>OwnAttributes</c>.</summary>
        internal void SetCombat(in STATUS_INITIAL p)
        {
            Set(ref StatusPoints, p.Points);
            Set(ref Atk1, p.Atk);
            Set(ref Atk2, p.Atk2);
            Set(ref Matk1, p.Matk);
            Set(ref Matk2, p.Matk2);
            Set(ref Def1, p.Def);
            Set(ref Def2, p.Def2);
            Set(ref Mdef1, p.Mdef);
            Set(ref Mdef2, p.Mdef2);
            Set(ref Hit, p.Hit);
            Set(ref Flee1, p.Flee);
            Set(ref Flee2, p.Flee2);
            Set(ref Critical, p.Crit);
            Set(ref Aspd, p.Aspd);
        }

        internal void SetAttackRange(int range) => Set(ref AttackRange, Math.Max(0, range));

        /// <summary>Another character or login: nothing of the old one counts.</summary>
        internal void Reset()
        {
            Hp = MaxHp = Sp = MaxSp = BaseExp = JobExp = NextBaseExp = NextJobExp = 0;
            BaseLevel = JobLevel = SkillPoints = 0;
            Weight = MaxWeight = Zeny = 0;
            StatusPoints = 0;
            Atk1 = Atk2 = Matk1 = Matk2 = Def1 = Def2 = Mdef1 = Mdef2 = Hit = Flee1 = Flee2 = Critical = Aspd = 0;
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
