namespace Uninarok.World
{
    /// <summary>O que um alvo sob o mouse é, para a escolha do clique (SPEC-0021; PLAN-0021 4.3).</summary>
    public enum TargetKind : byte
    {
        None,
        Monster,
        Item,
        Npc,
        Portal,
        Player,
        Own,
        Companion,
        Pet,
    }

    /// <summary>Como o alvo foi acertado; <see cref="Drawing"/> inclui a área mínima (FR-4, FR-15).</summary>
    public enum TargetHit : byte
    {
        None,
        Cell,
        Drawing,
    }

    /// <summary>Para que o ponteiro está mirando: andar ou uma skill armada (FR-4, FR-6).</summary>
    public enum AimMode : byte
    {
        Walk,
        Offensive,
        Support,
        GroundSkill,
    }

    /// <summary>Um alvo acertado pelo ponteiro.</summary>
    public readonly struct TargetCandidate
    {
        public readonly uint Id;
        public readonly TargetKind Kind;
        public readonly TargetHit Hit;
        /// <summary>A distância até a câmera: menor é mais perto.</summary>
        public readonly float Depth;

        public TargetCandidate(uint id, TargetKind kind, TargetHit hit, float depth)
        {
            Id = id;
            Kind = kind;
            Hit = hit;
            Depth = depth;
        }
    }

    /// <summary>As regras puras da escolha do alvo (SPEC-0021 FR-4, FR-5, FR-6; PLAN-0021 4.3, D1).</summary>
    public static class TargetRules
    {
        // Jobs de NPC que o servidor usa para os portais: o visível e o oculto (JT_WARPNPC, JT_HIDDEN_WARPNPC).
        const short PortalJob = 45;
        const short HiddenPortalJob = 139;

        public static TargetKind KindOf(in Entity e, uint ownId, bool invisible)
        {
            if (invisible) return TargetKind.None;
            if (e.Id == ownId) return TargetKind.Own;

            bool dead = e.State == EntityState.Dead;
            switch (e.Kind)
            {
                case EntityKind.Player: return TargetKind.Player; // morto continua alvo (FR-5)
                case EntityKind.Monster: return dead ? TargetKind.None : TargetKind.Monster;
                case EntityKind.Pet: return dead ? TargetKind.None : TargetKind.Pet;
                case EntityKind.Homunculus:
                case EntityKind.Mercenary:
                case EntityKind.Elemental: return dead ? TargetKind.None : TargetKind.Companion;
                case EntityKind.Item: return TargetKind.Item;
                case EntityKind.Npc:
                    if (e.Look.Job == HiddenPortalJob) return TargetKind.None;
                    return e.Look.Job == PortalJob ? TargetKind.Portal : TargetKind.Npc;
                default: return TargetKind.None;
            }
        }

        /// <summary>Menor ganha; -1: não é alvo.</summary>
        public static int Rank(TargetKind kind, AimMode mode)
        {
            // Skill de chão: o clique é sempre de célula.
            if (mode == AimMode.GroundSkill) return -1;

            bool walk = mode == AimMode.Walk;
            bool support = mode == AimMode.Support;
            switch (kind)
            {
                case TargetKind.Monster: return support ? 2 : 0;
                case TargetKind.Item: return walk ? 1 : -1;
                case TargetKind.Npc: return walk ? 2 : -1;
                case TargetKind.Portal: return walk ? 3 : -1;
                case TargetKind.Player:
                case TargetKind.Companion: return walk ? 4 : support ? 0 : 1;
                case TargetKind.Pet: return walk ? 4 : support ? 3 : 1;
                case TargetKind.Own: return walk ? 5 : support ? 1 : 2;
                default: return -1;
            }
        }

        /// <summary><paramref name="a"/> vence <paramref name="b"/>; no empate total não vence. Quem não é alvo nunca vence.</summary>
        public static bool Better(in TargetCandidate a, in TargetCandidate b, AimMode mode)
        {
            int rankA = Rank(a.Kind, mode);
            if (rankA < 0) return false;

            int rankB = Rank(b.Kind, mode);
            if (rankB < 0) return true;
            if (rankA != rankB) return rankA < rankB;
            // Drawing vence Cell (a ordem dos valores de TargetHit).
            if (a.Hit != b.Hit) return a.Hit > b.Hit;
            return a.Depth < b.Depth;
        }

        /// <summary>O aperto do botão age no alvo em vez de ir para o chão (FR-16).</summary>
        public static bool TakesPress(TargetKind kind) =>
            kind == TargetKind.Monster || kind == TargetKind.Item || kind == TargetKind.Npc;
    }
}
