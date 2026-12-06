using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// Regras puras de skills (PLAN-0015 4.3): sem sessão, sem rede. Os parâmetros são decisão de T2.1; <c>SA_FREECAST</c> e
    /// <c>KN_AUTOCOUNTER</c> são reconhecidos por <c>IdName</c> (D12).
    /// </summary>
    public static class SkillRules
    {
        const int InfAttack = 0x01, InfGround = 0x02, InfSelf = 0x04, InfSupport = 0x10, InfTrap = 0x20;
        const int SummonerJob = 4218, BabySummonerJob = 4220;

        /// <summary>Bits de <c>inf</c> (S3): 0x02 chão, 0x04 si mesmo, 0x01 ataque, 0x10 suporte, 0x20 armadilha; 0: passiva.</summary>
        public static SkillTarget TargetOf(int inf)
        {
            if (inf == 0) return SkillTarget.Passive;
            if ((inf & InfGround) != 0) return SkillTarget.Ground;
            if ((inf & InfSelf) != 0) return SkillTarget.Self;
            return SkillTarget.Unit;
        }

        public static bool IsSupport(int inf) => (inf & InfSupport) != 0;

        public static bool IsTrap(int inf) => (inf & InfTrap) != 0;

        /// <summary>O alvo é permitido para a skill: ofensiva só monstro vivo; suporte o próprio ou jogador vivo, monstro só com Shift.</summary>
        public static bool Allows(in OwnSkill skill, EntityKind kind, EntityState state, bool isOwn, bool shift)
        {
            if (state == EntityState.Dead) return false;
            if (!IsSupport(skill.Inf)) return kind == EntityKind.Monster;
            if (kind == EntityKind.Player) return true; // o próprio e os outros
            return kind == EntityKind.Monster && shift;
        }

        /// <summary>Não anda durante o cast próprio, exceto flags de free-cast da skill ou Free Cast aprendida em skill não-guild (S14).</summary>
        public static bool WalkLocked(bool ownCasting, bool hasFreeCast, SkillFlags castFlags)
        {
            if (!ownCasting) return false;
            if ((castFlags & SkillFlags.Guild) != 0) return true;
            if ((castFlags & (SkillFlags.FreeCastNormal | SkillFlags.FreeCastReduced)) != 0) return false;
            return !hasFreeCast;
        }

        /// <summary>Doram pelo job (4218 e 4220); monstro por tipo; o resto jogador.</summary>
        public static CasterKind CasterKindOf(EntityKind kind, int job)
        {
            if (kind == EntityKind.Monster) return CasterKind.Monster;
            return job == SummonerJob || job == BabySummonerJob ? CasterKind.Doram : CasterKind.Player;
        }

        /// <summary><c>max(attackMt, UseHoldMinMs)</c> (PLAN-0015 4.5).</summary>
        public static int UseHoldMs(int attackMt, int useHoldMinMs) => attackMt > useHoldMinMs ? attackMt : useHoldMinMs;
    }
}
