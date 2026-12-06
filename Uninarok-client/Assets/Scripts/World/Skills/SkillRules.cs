using System;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// stub de T2.1, substituído em T2.2. Regras puras de skills (PLAN-0015 4.3): sem sessão, sem rede. Os parâmetros são decisão de
    /// T2.1; <c>SA_FREECAST</c> e <c>KN_AUTOCOUNTER</c> são reconhecidos por <c>IdName</c> (D12).
    /// </summary>
    public static class SkillRules
    {
        /// <summary>Bits de <c>inf</c> (S3): 0x02 chão, 0x04 si mesmo, 0x01 ataque, 0x10 suporte, 0x20 armadilha; 0: passiva.</summary>
        public static SkillTarget TargetOf(int inf) => throw new NotImplementedException();
        public static bool IsSupport(int inf) => throw new NotImplementedException();
        public static bool IsTrap(int inf) => throw new NotImplementedException();

        /// <summary>O alvo é permitido para a skill: ofensiva só monstro vivo; suporte o próprio ou jogador vivo, monstro só com Shift.</summary>
        public static bool Allows(in OwnSkill skill, EntityKind kind, EntityState state, bool isOwn, bool shift) => throw new NotImplementedException();

        /// <summary>Não anda durante o cast próprio, exceto flags de free-cast da skill ou Free Cast aprendida em skill não-guild (S14).</summary>
        public static bool WalkLocked(bool ownCasting, bool hasFreeCast, SkillFlags castFlags) => throw new NotImplementedException();

        /// <summary>Doram pelo job (4218 e 4220); monstro por tipo; o resto jogador.</summary>
        public static CasterKind CasterKindOf(EntityKind kind, int job) => throw new NotImplementedException();

        /// <summary><c>max(attackMt, UseHoldMinMs)</c> (PLAN-0015 4.5).</summary>
        public static int UseHoldMs(int attackMt, int useHoldMinMs) => throw new NotImplementedException();
    }
}
