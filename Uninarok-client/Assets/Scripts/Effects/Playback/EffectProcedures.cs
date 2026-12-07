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

        /// <summary>Um objeto por golpe (lido pelo índice, D47).</summary>
        bool UsesHits { get; }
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

        internal EffectProcedureFrame(EffectAsset asset, EffectProcedureParams parameters, float age, float length, int cycle,
            int hits, int tick, uint seed, in Vector3 anchorNow, in Vector3 anchorBirth, in Vector3 otherNow, in Vector3 otherBirth,
            bool anchorLost, bool otherLost, in EffectView view, EffectSettings settings)
        {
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
    /// O registro de procedurais por nome (plano 4.14). Ainda vazio: toda entrada procedural toca o placeholder com um aviso.
    /// Uma família entra por um caso em <see cref="Find"/> (um método, não um campo estático, para não haver estado estático
    /// a limpar entre recargas de domínio).
    /// </summary>
    public static class EffectProcedures
    {
        public static bool TryGet(string name, out IEffectProcedure p)
        {
            p = string.IsNullOrEmpty(name) ? null : Find(name);
            return p != null;
        }

        static IEffectProcedure Find(string name)
        {
            return null;       // nenhuma família registrada ainda
        }
    }
}
