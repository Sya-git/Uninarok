using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Uma família de efeito procedural (SPEC-0012 FR-4, FR-13; plano 4.14): uma por comportamento, nunca por skill,
    /// parametrizada pelo asset. Instâncias sem estado: a mesma moldura dá a mesma imagem. Thread principal.
    /// </summary>
    public interface IEffectProcedure
    {
        /// <summary>Aquecimento (bind): declara lotes e capacidades a partir dos parâmetros e dos golpes; false + problema → placeholder.</summary>
        bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem);

        /// <summary>Por tick: puro na moldura; sem alocação, sem estado.</summary>
        void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw);

        /// <summary>Tick em que o objeto do golpe <paramref name="hit"/> chega; &lt; 0 se a família não tem objeto por golpe.
        /// A semente é a da instância (o pouso depende de sorteios, D52); quem quer segundos multiplica pelo
        /// <c>ProcedureTickSeconds</c> das suas configurações (D53).</summary>
        int HitTick(EffectAsset asset, int hit, uint seed);

        /// <summary>Um objeto por golpe para este asset (lido pelo índice, D47; por asset desde a revisão 2026-12-10, D59).</summary>
        bool UsesHitsOf(EffectAsset asset);
    }

    /// <summary>A moldura de um tick: tudo o que um procedural pode ler (plano 4.14).</summary>
    public readonly struct EffectProcedureFrame
    {
        public readonly EffectAsset Asset;
        public readonly EffectProcedureParams Params;
        public readonly float Age, Length;
        /// <summary><c>Tick</c> = ⌊Age / ProcedureTickSeconds⌋.</summary>
        public readonly int Cycle, Hits, Tick;
        public readonly uint Seed;
        public readonly Vector3 AnchorNow, AnchorBirth, OtherNow, OtherBirth;
        public readonly bool AnchorLost, OtherLost;
        public readonly EffectView View;
        public readonly EffectSettings Settings;
        /// <summary>Para onde a âncora estava virada ao nascer (unitária, x leste, y = z norte); zero = desconhecida (D63).</summary>
        public readonly Vector2 AnchorFacing;

        internal EffectProcedureFrame(EffectAsset asset, EffectProcedureParams parameters, float age, float length, int cycle,
            int hits, int tick, uint seed, in Vector3 anchorNow, in Vector3 anchorBirth, in Vector3 otherNow, in Vector3 otherBirth,
            bool anchorLost, bool otherLost, in EffectView view, EffectSettings settings, Vector2 anchorFacing = default)
        {
            AnchorFacing = anchorFacing;
            Asset = asset;
            Params = parameters;
            Age = age;
            Length = length;
            Cycle = cycle;
            Hits = hits;
            Tick = tick;
            Seed = seed;
            AnchorNow = anchorNow;
            AnchorBirth = anchorBirth;
            OtherNow = otherNow;
            OtherBirth = otherBirth;
            AnchorLost = anchorLost;
            OtherLost = otherLost;
            View = view;
            Settings = settings;
        }
    }

    /// <summary>
    /// O registro de procedurais por nome (plano 4.14): <c>projectile</c>, <c>fall_per_hit</c>, <c>rising_bands</c>,
    /// <c>arc_per_hit</c>, <c>burst</c>, <c>performer_cones</c>, <c>spike_line</c>,
    /// <c>layered_parts</c> e <c>hit_spark</c>. Um nome fora daqui toca o placeholder com um aviso.
    /// </summary>
    [NoAutoStaticsCleanup] // instâncias sem estado, criadas uma vez: nada a limpar
    public static class EffectProcedures
    {
        static readonly IEffectProcedure Projectile = new ProjectileProcedure();
        static readonly IEffectProcedure FallPerHit = new FallPerHitProcedure();
        static readonly IEffectProcedure RisingBands = new RisingBandsProcedure();
        static readonly IEffectProcedure ArcPerHit = new ArcPerHitProcedure();
        static readonly IEffectProcedure Burst = new BurstProcedure();
        static readonly IEffectProcedure PerformerCones = new PerformerConesProcedure();
        static readonly IEffectProcedure SpikeLine = new SpikeLineProcedure();
        static readonly IEffectProcedure LayeredParts = new LayeredPartsProcedure();
        static readonly IEffectProcedure HitSpark = new HitSparkProcedure();

        public static bool TryGet(string name, out IEffectProcedure p)
        {
            switch (name)
            {
                case "projectile": p = Projectile; break;
                case "fall_per_hit": p = FallPerHit; break;
                case "rising_bands": p = RisingBands; break;
                case "arc_per_hit": p = ArcPerHit; break;
                case "burst": p = Burst; break;
                case "performer_cones": p = PerformerCones; break;
                case "spike_line": p = SpikeLine; break;
                case "layered_parts": p = LayeredParts; break;
                case "hit_spark": p = HitSpark; break;
                default: p = null; break;
            }
            return p != null;
        }
    }
}
