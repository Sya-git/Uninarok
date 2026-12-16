using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// The server's and the client's rule values of the world (PLAN-0010 3, 4.2; SPEC-0010 §6): Hercules's defaults, one setting
    /// each. <c>Settings/World/WorldSettings.asset</c>.
    /// <c>FourthClassStats</c> é uma opção do projeto, não do jogador, falsa por padrão; a mudança vale na próxima execução, sem recarga a quente (SPEC-0027 R7).
    /// </summary>
    [CreateAssetMenu(menuName = "Uninarok/World Settings", fileName = "WorldSettings")]
    public sealed class WorldSettings : ScriptableObject
    {
        [Header("Server rules")]
        [Tooltip("Longest walk the server accepts, in cells (max_walk_path, conf/map/battle/client.conf).")]
        [Min(1)] public int MaxWalkPath = 17;
        [Tooltip("Longest walk when no straight line exists (OFFICIAL_WALKPATH).")]
        [Min(1)] public int MaxWalkPathObstructed = 14;
        [Tooltip("Units in a cell that refuse a one-cell walk onto it (official_cell_stack_limit, conf/map/battle/misc.conf); 0 is off.")]
        [Min(0)] public int CellStackLimit = 1;
        [Tooltip("The server keeps the facing through a warp (player_warp_keep_direction, conf/map/battle/player.conf); off: it faces north.")]
        public bool WarpKeepsDirection;

        [Header("Client rules")]
        [Tooltip("How often a held walk button asks again, in ms.")]
        [Min(50)] public int HoldRepeatMs = 500;
        [Tooltip("How long a dead monster stays before it is removed, in ms (PLAN-0010 D8).")]
        [Min(0)] public int DeadMonsterLingerMs = 5000;
        [Tooltip("How long a unit that gets a new walk takes to get from where it is shown to where the server has it, in ms (PLAN-0010 D36).")]
        [Min(0)] public int WalkCorrectionMs = 500;
        [Tooltip("How high above the ground a dropped item starts, in cells; 0: it lies there at once (PLAN-0010 D37).")]
        [Min(0f)] public float ItemFallHeight = 1.95f;
        [Tooltip("How fast a dropped item goes up at first, in cells per second.")]
        [Min(0f)] public float ItemRiseSpeed = 3.2f;
        [Tooltip("What pulls a dropped item down, in cells per second squared.")]
        [Min(0.1f)] public float ItemFallGravity = 37.5f;
        [Tooltip("The scale of an item's shadow; 0: none.")]
        [Min(0f)] public float ItemShadowScale = 0.4f;
        [Tooltip("The walk speed (ms per cell) at which the walk animation plays at its own speed.")]
        [Min(1)] public int WalkAnimationSpeed = 150;
        [Tooltip("Área mínima de clique de monstro, NPC e demais unidades, em pixels de tela; não acompanha o zoom (SPEC-0021 FR-15).")]
        [Min(0f)] public float UnitClickAreaPx = 90f;
        [Tooltip("Área mínima de clique de item no chão, em pixels de tela; não acompanha o zoom (SPEC-0021 FR-15).")]
        [Min(0f)] public float ItemClickAreaPx = 50f;
        [Tooltip("O círculo no chão que segue o mouse ao mirar uma skill de chão; melhoria de conforto, desligada (SPEC-0015 FR-2).")]
        public bool AimGroundMarker;
        [Tooltip("Habilita a seção Talentos (atributos de 4ª classe) na janela Atributos; desligada para servidor anterior à 4ª classe (SPEC-0027 FR-20).")]
        public bool FourthClassStats;   // false por padrão

        /// <summary>The limits of a walk request (PLAN-0010 4.4).</summary>
        public WalkRules WalkRules => new WalkRules(MaxWalkPath, MaxWalkPathObstructed);
    }

    /// <summary>The length limits of <c>unit_walktoxy</c> (PLAN-0010 4.4).</summary>
    public readonly struct WalkRules
    {
        public readonly int MaxWalkPath, MaxWalkPathObstructed;

        public WalkRules(int maxWalkPath, int maxWalkPathObstructed)
        {
            MaxWalkPath = maxWalkPath;
            MaxWalkPathObstructed = maxWalkPathObstructed;
        }

        /// <summary>No limits: units the server does not limit (NPCs).</summary>
        public static WalkRules None => new WalkRules(int.MaxValue, int.MaxValue);
    }
}
