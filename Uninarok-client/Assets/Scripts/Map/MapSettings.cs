using System;
using UnityEngine;

namespace Uninarok.Map
{
    /// <summary>
    /// Map-wide settings from the RSW and the GND (SPEC-0006 FR-7, PLAN-0006 4.5): size, water, global lighting and the
    /// source versions. Filled by the importer; read-only at runtime. Lengths are in Unity units, angles in degrees,
    /// colours as stored in the file (0 to 1). No music: out of scope (PLAN-0006 D12).
    /// </summary>
    [Serializable]
    public sealed class MapSettings
    {
        [SerializeField] int widthCubes, heightCubes;
        [SerializeField] float zoom;
        [SerializeField] float waterLevel;
        [SerializeField] int waterType;
        [SerializeField] float waveHeight, waveSpeed, wavePitch;
        [SerializeField] int waterAnimPeriod;
        [SerializeField] int waterSplitWidth = 1, waterSplitHeight = 1;
        [SerializeField] MapWaterZone[] waterZones = Array.Empty<MapWaterZone>();
        [SerializeField] Color backgroundColor = Color.black;
        [SerializeField] Color ambient, sunColor;
        [SerializeField] int longitude, latitude;
        [SerializeField] float shadowOpacity;
        [SerializeField] string gndVersion = string.Empty, gatVersion = string.Empty, rswVersion = string.Empty;

        /// <summary>Ground size in cubes (GND).</summary>
        public int WidthCubes => widthCubes;
        public int HeightCubes => heightCubes;
        /// <summary>Ragnarok units per cube (GND).</summary>
        public float Zoom => zoom;
        /// <summary>World height of the water plane in Unity units (Y up).</summary>
        public float WaterLevel => waterLevel;
        public int WaterType => waterType;
        /// <summary>Wave height in Unity units; speed and pitch as stored.</summary>
        public float WaveHeight => waveHeight;
        public float WaveSpeed => waveSpeed;
        public float WavePitch => wavePitch;
        /// <summary>Período da troca de quadro da textura da água, em quadros de 60 Hz (PLAN-0006 4.10); 0 quando o mapa não tem água.</summary>
        public int WaterAnimPeriod => waterAnimPeriod;
        /// <summary>Divisão da grade de planos de água do GND (PLAN-0006 4.11); 1 por 1 nos mapas de plano único.</summary>
        public int WaterSplitWidth => waterSplitWidth;
        public int WaterSplitHeight => waterSplitHeight;
        /// <summary>Os planos de água do GND em unidades Unity; vazio no RSW, onde os campos escalares são o plano único.</summary>
        public MapWaterZone[] WaterZones => waterZones;
        /// <summary>Cor de limpeza da câmera do jogo (PLAN-0006 4.12, FR-34): preto, ou a <c>BG_Color</c> do <c>mapskydata</c>.</summary>
        public Color BackgroundColor => backgroundColor;

        /// <summary>O plano de água do cubo, o do GND ou o escalar do RSW sintetizado; falso sem água (PLAN-0006 4.11).</summary>
        public bool TryGetWater(int col, int row, out MapWaterZone zone)
        {
            if (waterZones.Length > 0)
            {
                int index = MapWaterZones.IndexOf(col, row, widthCubes, heightCubes, waterSplitWidth, waterSplitHeight);
                if ((uint)index < (uint)waterZones.Length)
                {
                    zone = waterZones[index];
                    return true;
                }
            }
            else if (waterAnimPeriod > 0)
            {
                // RSW: os campos escalares são o plano único.
                zone = new MapWaterZone
                {
                    Level = waterLevel, Type = waterType, WaveHeight = waveHeight,
                    WaveSpeed = waveSpeed, WavePitch = wavePitch, AnimPeriod = waterAnimPeriod,
                };
                return true;
            }

            zone = default;
            return false;
        }

        /// <summary>Preenche a divisão e os planos de água do GND (o importador e os testes).</summary>
        internal void AssignWaterZones(int splitWidth, int splitHeight, MapWaterZone[] zones)
        {
            waterSplitWidth = splitWidth;
            waterSplitHeight = splitHeight;
            waterZones = zones ?? Array.Empty<MapWaterZone>();
        }

        /// <summary>Preenche a cor de fundo (o importador e os testes).</summary>
        internal void AssignBackground(Color color) => backgroundColor = color;

        public Color Ambient => ambient;
        public Color SunColor => sunColor;
        /// <summary>Sun angles in degrees; latitude is measured from the zenith.</summary>
        public int Longitude => longitude;
        public int Latitude => latitude;
        public float ShadowOpacity => shadowOpacity;
        /// <summary>Source versions as "major.minor".</summary>
        public string GndVersion => gndVersion;
        public string GatVersion => gatVersion;
        public string RswVersion => rswVersion;

        /// <summary>Fills the settings (the importer and tests).</summary>
        internal void Assign(int width, int height, float cubeZoom, float level, int type, float wave, float speed, float pitch, int waterPeriod,
            Color ambientColor, Color sun, int lon, int lat, float opacity, string gnd, string gat, string rsw)
        {
            widthCubes = width;
            heightCubes = height;
            zoom = cubeZoom;
            waterLevel = level;
            waterType = type;
            waveHeight = wave;
            waveSpeed = speed;
            wavePitch = pitch;
            waterAnimPeriod = waterPeriod;
            ambient = ambientColor;
            sunColor = sun;
            longitude = lon;
            latitude = lat;
            shadowOpacity = opacity;
            gndVersion = gnd ?? string.Empty;
            gatVersion = gat ?? string.Empty;
            rswVersion = rsw ?? string.Empty;
        }
    }
}
