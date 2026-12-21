using System;

namespace Uninarok.MapLife
{
    /// <summary>Noite do mapa por <c>Volume</c> global (plano §4.18, D32). Esqueleto da T17.2; a lógica vem na T17.8.</summary>
    public static class MapNight
    {
        /// <summary>O <c>Volume</c> da noite só age sobre câmeras cuja máscara de camadas de volume inclui a camada dele.</summary>
        public static bool AppliesTo(int volumeLayer, int cameraVolumeMask) => throw new NotImplementedException("T17.8");

        /// <summary>Camada em que o <c>Volume</c> da noite é criado.</summary>
        public const int VolumeLayer = 0;
    }
}
