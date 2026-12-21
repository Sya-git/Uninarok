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
    }
}
