using System;
using UnityEngine;

namespace Uninarok.MapLife
{
    /// <summary>Valores ajustáveis de uma camada de clima (neve, chuva, sakura ou folhas) do <see cref="MapWeatherVolume"/>.</summary>
    [Serializable]
    public sealed class WeatherLayerSettings
    {
        [Tooltip("Caminho da textura de efeito do cliente (catálogo da SPEC-0012). Vazio, ausente ou não resolvido: disco macio (ou risco, na chuva) gerado, com um aviso por arquivo.")]
        public string texturePath = "";

        [Tooltip("Partículas nascidas por segundo para cada unidade quadrada do chão visível (a taxa total é esta vezes a área da caixa).")]
        [Min(0f)] public float ratePerSquareUnit = 0.05f;

        [Tooltip("Velocidade de queda em unidades por segundo.")]
        [Min(0f)] public float fallSpeed = 4f;

        [Tooltip("Vento: velocidade horizontal constante (x, z) em unidades por segundo.")]
        public Vector2 wind = Vector2.zero;

        [Tooltip("Balanço lateral aleatório (unidades por segundo), sorteado por partícula em x e z.")]
        [Min(0f)] public float sway = 0f;

        [Tooltip("Tamanho da partícula (mínimo e máximo), em unidades.")]
        public Vector2 size = new Vector2(0.5f, 0.8f);

        [Tooltip("Vida da partícula (mínimo e máximo), em segundos. A caixa nasce a fallSpeed x vida máxima acima do chão.")]
        public Vector2 lifetime = new Vector2(6f, 8f);

        [Tooltip("Cor e alfa base da partícula.")]
        public Color color = Color.white;

        [Tooltip("Limite de partículas vivas desta camada.")]
        [Min(1)] public int maxParticles = 1500;

        [Tooltip("Mistura (códigos de blend do Direct3D). 5 e 6 são o alfa normal (SrcAlpha, InvSrcAlpha); 5 e 7, o aditivo.")]
        public Vector2Int blend = new Vector2Int(5, 6);

        [Tooltip("Estica a partícula na direção do movimento (risco de chuva), em vez de um quadrado de frente para a câmera.")]
        public bool stretch = false;

        [Tooltip("Fator de esticamento do risco quando stretch está ligado.")]
        [Min(0f)] public float stretchLength = 2f;
    }

    /// <summary>
    /// Valores ajustáveis de uma camada de nuvens do <see cref="MapCloudField"/> (efeitos 233 e 516, FR-24; reaproveitada pelo
    /// <c>MapSky</c> a partir de um <see cref="Uninarok.Map.MapCloudLayer"/>, ver <see cref="From"/>). Unidade: 1 célula do mapa.
    /// </summary>
    [Serializable]
    public sealed class CloudLayerSettings
    {
        /// <summary>Segundos de um tick do cliente original (16 ms).</summary>
        public const float TickSeconds = 0.016f;

        /// <summary>Unidades do RO por célula; o mapskydata e o rustnarok medem em unidades do RO.</summary>
        public const float RoUnitsPerCell = 5f;

        [Tooltip("Caminho da textura de efeito do cliente (catálogo da SPEC-0012). Ausente ou não resolvido: disco macio gerado, com um aviso por arquivo.")]
        public string texturePath = "data\\texture\\effect\\cloud2.tga";

        [Tooltip("Quantidade de nuvens vivas ao mesmo tempo. Rustnarok: 160 (efeito 233) e 320 (efeito 516).")]
        [Min(1)] public int count = 160;

        [Tooltip("Tamanho da nuvem (mínimo e máximo), em células. Rustnarok: 30 mais sorteio até 20 unidades do RO.")]
        public Vector2 size = new Vector2(6f, 10f);

        [Tooltip("Altura acima do chão (mínima e máxima), em células.")]
        public Vector2 height = new Vector2(25f, 27f);

        [Tooltip("Metade do lado do quadrado onde as nuvens nascem, em células, ao redor do objeto do campo. Rustnarok: 150 unidades do RO.")]
        [Min(1f)] public float halfExtent = 30f;

        [Tooltip("Cor e alfa base da nuvem; o alfa final é este vezes maxAlpha.")]
        public Color color = Color.white;

        [Tooltip("Alfa máximo (0 a 1) da nuvem inteira. Rustnarok: 160/255 (233) e 240/255 (516).")]
        [Range(0f, 1f)] public float maxAlpha = 160f / 255f;

        [Tooltip("Segundos de subida do alfa (0 ao máximo).")]
        [Min(0.01f)] public float fadeIn = 1.3f;

        [Tooltip("Segundos de permanência no alfa máximo (mínimo e máximo).")]
        public Vector2 hold = new Vector2(2.2f, 5.4f);

        [Tooltip("Segundos de descida do alfa (máximo a 0).")]
        [Min(0.01f)] public float fadeOut = 1.3f;

        [Tooltip("Crescimento da nuvem ao longo da vida (0 = tamanho fixo; 0,2 = termina 20% maior).")]
        [Min(0f)] public float expandRate = 0.05f;

        [Tooltip("Velocidade de deriva, em células por segundo (x e z), sorteada por nuvem em torno de zero.")]
        [Min(0f)] public float drift = 0.15f;

        [Tooltip("Mistura (códigos de blend do Direct3D). 5 e 6 são o alfa normal; 5 e 7, o aditivo.")]
        public Vector2Int blend = new Vector2Int(5, 6);

        /// <summary>Camada de nuvens a partir de um bloco do <c>mapskydata</c> (T18.3): ticks viram segundos e unidades do RO viram células.</summary>
        public static CloudLayerSettings From(Uninarok.Map.MapCloudLayer layer, string texturePath = null)
        {
            var s = new CloudLayerSettings();
            if (!string.IsNullOrEmpty(texturePath)) s.texturePath = texturePath;
            s.count = Mathf.Max(1, layer.num);
            s.size = new Vector2(layer.size, layer.size + Mathf.Max(0f, layer.sizeExtra)) / RoUnitsPerCell;
            s.height = new Vector2(layer.height, layer.height + Mathf.Max(0f, layer.heightExtra)) / RoUnitsPerCell;
            if (layer.cullDist > 0f) s.halfExtent = Mathf.Max(1f, layer.cullDist / RoUnitsPerCell);
            s.color = new Color(layer.color.r, layer.color.g, layer.color.b, 1f);
            s.maxAlpha = Mathf.Clamp01(layer.color.a > 0f ? layer.color.a : 1f);
            s.expandRate = Mathf.Max(0f, layer.expandRate);
            // rustnarok (sky.rs, tick_field): o alfa sobe alphaIncSpeed por tick durante alphaIncTime ticks (até 255), a nuvem vive
            // alphaDecTime ticks (mais o sorteio de alphaDecTimeExtra) e depois perde alphaDecSpeed por tick até zerar;
            // a permanência é a vida menos a subida
            float riseTicks = layer.alphaIncSpeed > 0f ? 255f / layer.alphaIncSpeed : 0f;
            if (layer.alphaIncTime > 0f && riseTicks > 0f) riseTicks = Mathf.Min(riseTicks, layer.alphaIncTime);
            s.fadeIn = riseTicks > 0f ? Mathf.Max(0.01f, riseTicks * TickSeconds) : s.fadeIn;
            s.fadeOut = layer.alphaDecSpeed > 0f ? Mathf.Max(0.01f, 255f / layer.alphaDecSpeed * TickSeconds) : s.fadeOut;
            float holdMin = Mathf.Max(0f, layer.alphaDecTime * TickSeconds - s.fadeIn);
            s.hold = new Vector2(holdMin, holdMin + Mathf.Max(0f, layer.alphaDecTimeExtra) * TickSeconds);
            return s;
        }
    }

    /// <summary>
    /// Valores ajustáveis do clima (plano §4.18, D31): uma camada por clima (neve 162, chuva 161, sakura 163, folhas 333),
    /// mais a neblina (T17.7). Os padrões vêm do rustnarok (engenharia reversa do cliente) e do roBrowser; a comparação final é com o cliente.
    /// Asset padrão: <c>Assets/Data/Map/MapWeatherSettings.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Uninarok/Map/Weather Settings", fileName = "MapWeatherSettings")]
    public sealed class MapWeatherSettings : ScriptableObject
    {
        [Header("Neblina (FR-22)")]
        public Color fogColor = new Color(0.7f, 0.7f, 0.75f, 1f);
        public float fogStart = 40f;
        public float fogEnd = 120f;

        [Header("Caixa de clima (FR-19 a FR-21)")]
        [Tooltip("Folga (unidades) somada a cada lado da caixa sobre o chão visível, para as partículas cobrirem as bordas.")]
        [Min(0f)] public float areaMargin = 3f;

        [Tooltip("A caixa só é refeita quando o centro ou o tamanho mudam mais que isto (unidades), para não mexer no sistema a cada quadro.")]
        [Min(0f)] public float refitThreshold = 0.25f;

        [Header("Camadas")]
        [Tooltip("Neve (efeito 162): ef_snow.spr. Rustnarok: 2 flocos a cada 16 ms, vida 5 s; roBrowser: vida 8 s, escala 0,5 a 0,8, queda 4 células/s.")]
        public WeatherLayerSettings snow = new WeatherLayerSettings
        {
            texturePath = "data\\sprite\\이팩트\\ef_snow.spr",
            ratePerSquareUnit = 0.05f,
            fallSpeed = 4f,
            sway = 0.4f,
            size = new Vector2(0.5f, 0.8f),
            lifetime = new Vector2(6f, 8f),
            color = Color.white,
            maxParticles = 1500,
        };

        [Tooltip("Chuva (efeito 161): sem asset no GRF; textura de risco gerada em código (como o roBrowser). Gotas com vento.")]
        public WeatherLayerSettings rain = new WeatherLayerSettings
        {
            texturePath = "",
            ratePerSquareUnit = 0.25f,
            fallSpeed = 30f,
            wind = new Vector2(2f, 0f),
            size = new Vector2(0.15f, 0.25f),
            lifetime = new Vector2(0.8f, 1.1f),
            color = new Color(0.75f, 0.8f, 0.9f, 0.55f),
            maxParticles = 2500,
            stretch = true,
            stretchLength = 3f,
        };

        [Tooltip("Sakura (efeito 163): sakura01.spr. Rustnarok: 1 pétala a cada 2 ticks, queda 0,2 a 0,3, balanço 0,24 a 0,30, alfa 200/255, escala 0,22 a 0,27; roBrowser: vida 15 s.")]
        public WeatherLayerSettings sakura = new WeatherLayerSettings
        {
            texturePath = "data\\sprite\\이팩트\\sakura01.spr",
            ratePerSquareUnit = 0.02f,
            fallSpeed = 1.5f,
            sway = 1.2f,
            size = new Vector2(0.4f, 0.6f),
            lifetime = new Vector2(12f, 15f),
            color = new Color(1f, 1f, 1f, 200f / 255f),
            maxParticles = 800,
        };

        [Tooltip("Folhas (efeito 333): 단풍.spr. Rustnarok: 1 folha a cada 2 ticks, queda 0,06 a 0,15, balanço 0,12 a 0,15, escala 0,35 a 0,40.")]
        public WeatherLayerSettings leaves = new WeatherLayerSettings
        {
            texturePath = "data\\sprite\\이팩트\\단풍.spr",
            ratePerSquareUnit = 0.015f,
            fallSpeed = 1.2f,
            sway = 0.9f,
            size = new Vector2(0.5f, 0.8f),
            lifetime = new Vector2(12f, 15f),
            color = Color.white,
            maxParticles = 600,
        };

        [Header("Nuvens (FR-24)")]
        [Tooltip("Nuvens do efeito 233 (rustnarok: tipo 2, 160 nuvens, quadrado de 150 unidades do RO, alfa até 160/255).")]
        public CloudLayerSettings clouds = new CloudLayerSettings
        {
            texturePath = "data\\texture\\effect\\cloud2.tga",
            count = 160,
            height = new Vector2(25f, 27f),
            maxAlpha = 160f / 255f,
        };

        [Tooltip("Nuvens do efeito 516 (rustnarok: tipo 4, 320 nuvens, alfa até 240/255, mais baixas).")]
        public CloudLayerSettings cloudsDense = new CloudLayerSettings
        {
            texturePath = "data\\texture\\effect\\cloud4.tga",
            count = 320,
            height = new Vector2(17f, 19f),
            maxAlpha = 240f / 255f,
        };
    }
}
