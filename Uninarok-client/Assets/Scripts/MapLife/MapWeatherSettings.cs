using UnityEngine;

namespace Uninarok.MapLife
{
    /// <summary>Valores ajustáveis do clima (plano §4.18). Esqueleto da T17.2; o asset em Assets/Data/Map/ vem na T17.6.</summary>
    [CreateAssetMenu(menuName = "Uninarok/Map/Weather Settings", fileName = "MapWeatherSettings")]
    public sealed class MapWeatherSettings : ScriptableObject
    {
        public Color fogColor = new Color(0.7f, 0.7f, 0.75f, 1f);
        public float fogStart = 40f;
        public float fogEnd = 120f;
    }
}
