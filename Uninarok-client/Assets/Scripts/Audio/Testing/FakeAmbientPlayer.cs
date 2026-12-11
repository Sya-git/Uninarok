using System.Collections.Generic;

namespace Uninarok.Audio.Testing
{
    // SPEC-0016 plano 3, 6. Só registra as chamadas, para os testes de quem usa o som ambiente.
    public sealed class FakeAmbientPlayer : IAmbientPlayer
    {
        public readonly List<string> Calls = new List<string>();
        public readonly List<AmbientSource> Sources = new List<AmbientSource>();   // do último Begin

        public float Volume { get; set; } = 1f;

        public void Begin(IReadOnlyList<AmbientSource> sources)
        {
            Calls.Add("Begin");
            Sources.Clear();
            if (sources != null) Sources.AddRange(sources);
        }

        public void End()
        {
            Calls.Add("End");
            Sources.Clear();
        }
    }
}
