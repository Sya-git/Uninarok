using System;

namespace Uninarok.Effects
{
    /// <summary>Família <c>projectile</c> (SPEC-0012 FR-13, plano 4.14): sprites da outra ponta até a âncora. Stub até a T14.5.</summary>
    internal sealed class ProjectileProcedure : IEffectProcedure
    {
        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
            => throw new NotImplementedException("T14.5");

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw) => throw new NotImplementedException("T14.5");

        public int HitTick(EffectAsset asset, int hit, uint seed) => throw new NotImplementedException("T14.5");

        public bool UsesHits => throw new NotImplementedException("T14.5");
    }
}
