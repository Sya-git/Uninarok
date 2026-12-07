using System;

namespace Uninarok.Effects
{
    /// <summary>Família <c>rising_bands</c> (SPEC-0012 FR-13, plano 4.14): faixas e brilhos em volta da âncora. Stub até a T14.7.</summary>
    internal sealed class RisingBandsProcedure : IEffectProcedure
    {
        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = "names a procedure that cannot be drawn yet";     // placeholder até a T14.7
            return false;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw) => throw new NotImplementedException("T14.7");

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHits => false;
    }
}
