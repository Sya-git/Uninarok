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
        public static TargetKind KindOf(in Entity e, uint ownId, bool invisible) => TargetKind.None;

        /// <summary>Menor ganha; -1: não é alvo.</summary>
        public static int Rank(TargetKind kind, AimMode mode) => -1;

        public static bool Better(in TargetCandidate a, in TargetCandidate b, AimMode mode) => false;

        /// <summary>O aperto do botão age no alvo em vez de ir para o chão (FR-16).</summary>
        public static bool TakesPress(TargetKind kind) => false;
    }
}
