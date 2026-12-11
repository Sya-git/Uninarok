using System.Collections.Generic;

namespace Uninarok.Audio
{
    // SPEC-0016 FR-7, FR-8, plano 4.4.
    public interface IAmbientPlayer
    {
        float Volume { get; set; }                          // 0..1: volume da categoria ambiente, no mixer
        void Begin(IReadOnlyList<AmbientSource> sources);   // chama End antes
        void End();
    }
}
