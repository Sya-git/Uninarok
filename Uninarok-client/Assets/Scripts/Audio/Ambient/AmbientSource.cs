using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0016 FR-7, FR-8, plano 4.4. Uma fonte de som ambiente do mapa, com os dados do marcador.
    public readonly struct AmbientSource
    {
        public AmbientSource(string file, Vector3 position, float volume, float range, float interval)
        {
            File = file;
            Position = position;
            Volume = volume;
            Range = range;
            Interval = interval;
        }

        public string File { get; }          // nome no catálogo de sons
        public Vector3 Position { get; }
        public float Volume { get; }
        public float Range { get; }          // unidades da engine
        public float Interval { get; }       // pausa em segundos entre o fim de uma repetição e a seguinte
    }
}
