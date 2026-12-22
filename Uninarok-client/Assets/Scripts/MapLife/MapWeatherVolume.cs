using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Effects;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Volume de clima que segue o foco da câmera (plano §4.18, D31; SPEC-0006 FR-19 a FR-21): um <c>ParticleSystem</c> por clima
    /// (neve 162, chuva 161, sakura 163, folhas 333), criado uma vez, só quando o clima é pedido (<see cref="Show"/>), num suporte
    /// que <see cref="UpdateFocus"/> leva ao centro do chão visível. A forma é uma caixa fina na altura de onde as partículas
    /// caem, com o tamanho de <see cref="AreaFor"/>; a taxa é proporcional à área (<see cref="RateFor"/>). Thread principal.
    /// Sem alocação por quadro: nada aqui roda em <c>Update</c>; quem liga (T17.10) chama <see cref="UpdateFocus"/>.
    /// <para>Material: o do <see cref="EffectMaterials"/> (shader <c>Uninarok/RoEffect</c>), sem teste de profundidade (como o roBrowser).
    /// Textura: pelo catálogo de efeitos (<see cref="Configure"/>); sem ela, disco macio (risco, na chuva) gerado, com um aviso por arquivo.</para>
    /// <para>A neblina (FR-22, <see cref="ApplyFog"/> e <see cref="RestoreFog"/>) fica na mesma classe e usa o <c>RenderSettings</c>; não afeta a interface (UI Toolkit).</para>
    /// </summary>
    public static class MapWeatherVolume
    {
        /// <summary>Distância máxima (unidades) usada para um canto do frustum que não encontra o chão (câmera olhando acima do horizonte).</summary>
        public const float MaxGroundDistance = 400f;

        const string ShaderName = "Uninarok/RoEffect";
        const int DiscSize = 32;
        const float BoxThickness = 0.01f;

        sealed class Layer
        {
            public int effectId;
            public WeatherLayerSettings settings;
            public ParticleSystem system;
            public Vector3 lastCenter = new Vector3(float.NaN, 0f, 0f);
            public Vector2 lastSize;
        }

        static readonly List<Layer> Layers = new List<Layer>();
        static readonly HashSet<string> WarnedTextures = new HashSet<string>(StringComparer.Ordinal);
        static readonly Vector2[] Corners = { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };

        static Func<string, Texture2D> textureLookup;
        static EffectMaterials materials;
        static EffectSettings ownSettings;
        static EffectMaterials ownMaterials;
        static Texture2D disc;
        static Texture2D streak;
        static MapWeatherSettings settingsInUse;
        static GameObject holder;

        // neblina do mapa guardada por ApplyFog, devolvida por RestoreFog
        static bool savedFogValid;
        static bool savedFog;
        static FogMode savedFogMode;
        static Color savedFogColor;
        static float savedFogStart;
        static float savedFogEnd;

        /// <summary>Caixa sobre o chão (y = <paramref name="groundY"/>) que cobre o frustum da câmera, com <paramref name="margin"/> de folga em x e z.</summary>
        public static Bounds AreaFor(Camera camera, float groundY = 0f, float margin = 0f)
        {
            if (camera == null) throw new ArgumentNullException(nameof(camera));
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < Corners.Length; i++)
            {
                var ray = camera.ViewportPointToRay(Corners[i]);
                Vector3 p;
                if (ray.direction.y < -1e-4f)
                {
                    float t = Mathf.Min((groundY - ray.origin.y) / ray.direction.y, MaxGroundDistance);
                    p = ray.origin + ray.direction * t;
                }
                else
                {
                    // raio que não desce: usa o ponto da distância máxima, no sentido horizontal do raio
                    p = ray.origin + ray.direction * MaxGroundDistance;
                }
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }
            var size = new Vector3(maxX - minX + 2f * margin, 1f, maxZ - minZ + 2f * margin);
            var center = new Vector3((minX + maxX) * 0.5f, groundY, (minZ + maxZ) * 0.5f);
            return new Bounds(center, size);
        }

        /// <summary>Taxa de emissão proporcional à área da caixa no chão (x vezes z).</summary>
        public static float RateFor(Bounds area, float ratePerSquareUnit) => area.size.x * area.size.z * ratePerSquareUnit;

        /// <summary>
        /// Liga os materiais e a busca de textura do runtime (a ligação é da T17.10). Sem isto, os climas usam materiais próprios
        /// (shader pelo nome) e a textura gerada no lugar da do cliente.
        /// </summary>
        public static void Configure(EffectMaterials effectMaterials, Func<string, Texture2D> lookup)
        {
            materials = effectMaterials;
            textureLookup = lookup;
        }

        /// <summary>Valores usados por <see cref="Show"/>; o asset padrão é <c>Assets/Data/Map/MapWeatherSettings.asset</c>.</summary>
        public static void Initialize(MapWeatherSettings settings, Transform parent)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            Clear();
            settingsInUse = settings;
            holder = new GameObject("MapWeatherVolume");
            if (parent != null) holder.transform.SetParent(parent, false);
        }

        /// <summary>Liga o clima do efeito (161, 162, 163 ou 333), criando o <c>ParticleSystem</c> na primeira vez. Outro id: ignorado (falso).</summary>
        public static bool Show(int effectId)
        {
            if (settingsInUse == null || holder == null) return false;
            var layer = Find(effectId);
            if (layer == null)
            {
                var layerSettings = SettingsFor(settingsInUse, effectId);
                if (layerSettings == null) return false;
                layer = new Layer { effectId = effectId, settings = layerSettings };
                layer.system = Create(layerSettings, holder.transform, effectId);
                Layers.Add(layer);
            }
            if (!layer.system.isPlaying) layer.system.Play();
            return true;
        }

        /// <summary>Se o clima do efeito já foi criado e está tocando.</summary>
        public static bool IsShowing(int effectId)
        {
            var layer = Find(effectId);
            return layer != null && layer.system != null && layer.system.isPlaying;
        }

        /// <summary>Quantos climas foram criados desde <see cref="Initialize"/>.</summary>
        public static int Count => Layers.Count;

        /// <summary>O <c>ParticleSystem</c> do clima, ou nulo se ainda não foi pedido.</summary>
        public static ParticleSystem SystemFor(int effectId) => Find(effectId)?.system;

        /// <summary>
        /// Leva o suporte ao centro do chão visível da <paramref name="camera"/> e refaz a caixa e a taxa de cada clima criado quando
        /// o centro ou o tamanho mudaram mais que <see cref="MapWeatherSettings.refitThreshold"/>. Sem alocação.
        /// </summary>
        public static void UpdateFocus(Camera camera, float groundY = 0f)
        {
            if (settingsInUse == null || camera == null || Layers.Count == 0) return;
            var area = AreaFor(camera, groundY, settingsInUse.areaMargin);
            float threshold = settingsInUse.refitThreshold;
            for (int i = 0; i < Layers.Count; i++)
            {
                var layer = Layers[i];
                if (layer.system == null) continue;
                var size = new Vector2(area.size.x, area.size.z);
                if (!float.IsNaN(layer.lastCenter.x)
                    && (area.center - layer.lastCenter).sqrMagnitude <= threshold * threshold
                    && (size - layer.lastSize).sqrMagnitude <= threshold * threshold)
                    continue;
                layer.lastCenter = area.center;
                layer.lastSize = size;
                Fit(layer, area);
            }
        }

        /// <summary>Destrói os climas criados e solta as texturas geradas.</summary>
        public static void Clear()
        {
            Layers.Clear();
            WarnedTextures.Clear();
            if (holder != null) DestroyObject(holder);
            holder = null;
            settingsInUse = null;
            if (disc != null) DestroyObject(disc);
            if (streak != null) DestroyObject(streak);
            disc = null;
            streak = null;
        }

        /// <summary>Liga a neblina linear do <c>RenderSettings</c> com a cor e as distâncias da configuração; guarda a do mapa.</summary>
        public static void ApplyFog(MapWeatherSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!savedFogValid)
            {
                // só na primeira chamada: chamar de novo não sobrescreve a neblina do mapa
                savedFogValid = true;
                savedFog = RenderSettings.fog;
                savedFogMode = RenderSettings.fogMode;
                savedFogColor = RenderSettings.fogColor;
                savedFogStart = RenderSettings.fogStartDistance;
                savedFogEnd = RenderSettings.fogEndDistance;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = settings.fogColor;
            RenderSettings.fogStartDistance = settings.fogStart;
            RenderSettings.fogEndDistance = settings.fogEnd;
        }

        /// <summary>Restaura a neblina que o mapa tinha antes de <see cref="ApplyFog"/>. Sem efeito se não houve <see cref="ApplyFog"/>.</summary>
        public static void RestoreFog()
        {
            if (!savedFogValid) return;
            savedFogValid = false;
            RenderSettings.fog = savedFog;
            RenderSettings.fogMode = savedFogMode;
            RenderSettings.fogColor = savedFogColor;
            RenderSettings.fogStartDistance = savedFogStart;
            RenderSettings.fogEndDistance = savedFogEnd;
        }

        static Layer Find(int effectId)
        {
            for (int i = 0; i < Layers.Count; i++)
                if (Layers[i].effectId == effectId) return Layers[i];
            return null;
        }

        static WeatherLayerSettings SettingsFor(MapWeatherSettings s, int effectId)
        {
            switch (effectId)
            {
                case MapAtmosphere.Snow: return s.snow;
                case MapAtmosphere.Rain: return s.rain;
                case MapAtmosphere.Sakura: return s.sakura;
                case MapAtmosphere.Leaves: return s.leaves;
                default: return null;
            }
        }

        static void Fit(Layer layer, Bounds area)
        {
            var s = layer.settings;
            float height = s.fallSpeed * s.lifetime.y;
            var t = layer.system.transform;
            // a caixa nasce no alto, a fallSpeed x vida acima do chão: a partícula chega ao chão perto do fim da vida
            t.position = new Vector3(area.center.x, area.center.y + height, area.center.z);
            var shape = layer.system.shape;
            shape.scale = new Vector3(area.size.x, BoxThickness, area.size.z);
            var emission = layer.system.emission;
            emission.rateOverTime = RateFor(area, s.ratePerSquareUnit);
        }

        static ParticleSystem Create(WeatherLayerSettings s, Transform parent, int effectId)
        {
            // inativo até configurar: um ParticleSystem tocando não aceita mudar a duração
            var go = new GameObject("Weather" + effectId);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = Mathf.Max(1, s.maxParticles);
            main.startLifetime = Range(s.lifetime);
            main.startSize = Range(s.size);
            main.startColor = s.color;
            main.startSpeed = 0f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;   // a taxa vem de Fit, com a área

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1f, BoxThickness, 1f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = Range(s.wind.x - s.sway, s.wind.x + s.sway);
            velocity.y = Range(-s.fallSpeed, -s.fallSpeed);   // os três eixos precisam do mesmo modo de curva (senão a queda não vale)
            velocity.z = Range(s.wind.y - s.sway, s.wind.y + s.sway);

            renderer.renderMode = s.stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (s.stretch)
            {
                renderer.lengthScale = s.stretchLength;
                renderer.velocityScale = 0f;
            }
            renderer.sharedMaterial = MaterialFor(s, effectId);
            var layer = s;   // a textura pode chegar depois (carregamento assíncrono)
            if (!(effectId == MapAtmosphere.Rain && string.IsNullOrEmpty(layer.texturePath)))
                MapTexturePending.Watch(() => textureLookup, layer.texturePath, renderer, tex => MaterialWith(layer, tex));

            go.SetActive(true);
            return ps;
        }

        static ParticleSystem.MinMaxCurve Range(Vector2 minMax) => Range(minMax.x, minMax.y);

        static ParticleSystem.MinMaxCurve Range(float min, float max) =>
            new ParticleSystem.MinMaxCurve { mode = ParticleSystemCurveMode.TwoConstants, constantMin = min, constantMax = max };

        static Material MaterialFor(WeatherLayerSettings s, int effectId) => MaterialWith(s, ResolveTexture(s, effectId));

        static Material MaterialWith(WeatherLayerSettings s, Texture2D texture)
        {
            var pool = materials ?? OwnMaterials();
            if (pool == null) return null;
            return pool.Get(texture, (byte)s.blend.x, (byte)s.blend.y, EffectFacing.Ground, false, 0f, out _, overlay: true);
        }

        static EffectMaterials OwnMaterials()
        {
            if (ownMaterials != null && ownSettings != null) return ownMaterials;
            var shader = Shader.Find(ShaderName);
            if (shader == null) return null;
            ownSettings = ScriptableObject.CreateInstance<EffectSettings>();
            ownSettings.hideFlags = HideFlags.HideAndDontSave;
            ownSettings.Shader = shader;
            ownMaterials = new EffectMaterials(ownSettings);
            return ownMaterials;
        }

        static Texture2D ResolveTexture(WeatherLayerSettings s, int effectId)
        {
            // chuva (161): não há asset no GRF; o risco é gerado, sem aviso (plano T17.1)
            if (effectId == MapAtmosphere.Rain && string.IsNullOrEmpty(s.texturePath)) return Streak();
            Texture2D found = textureLookup != null && !string.IsNullOrEmpty(s.texturePath) ? textureLookup(s.texturePath) : null;
            if (found != null) return found;
            // um aviso por arquivo
            if (WarnedTextures.Add(s.texturePath ?? string.Empty))
                Debug.LogWarning($"[MapWeatherVolume] Textura de clima ausente: '{s.texturePath}'; usando uma textura gerada.");
            return s.stretch ? Streak() : SoftDisc();
        }

        static Texture2D SoftDisc()
        {
            if (disc != null) return disc;
            disc = new Texture2D(DiscSize, DiscSize, TextureFormat.RGBA32, false)
            {
                name = "MapWeatherDisc",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            float half = (DiscSize - 1) * 0.5f;
            var pixels = new Color32[DiscSize * DiscSize];
            for (int y = 0; y < DiscSize; y++)
            for (int x = 0; x < DiscSize; x++)
            {
                float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                float a = Mathf.Clamp01(1f - d);
                a *= a * (3f - 2f * a);   // smoothstep: borda macia
                pixels[y * DiscSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            disc.SetPixels32(pixels);
            disc.Apply(false, true);
            return disc;
        }

        // risco da chuva: gradiente vertical 4x32 (como o gradiente 1x16 do roBrowser), mais opaco no meio e macio nas pontas
        static Texture2D Streak()
        {
            if (streak != null) return streak;
            const int w = 4, h = 32;
            streak = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "MapWeatherStreak",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = Mathf.Sin(Mathf.PI * (y + 0.5f) / h);
                float side = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(v * side * 1.5f) * 255f));
            }
            streak.SetPixels32(pixels);
            streak.Apply(false, true);
            return streak;
        }

        static void DestroyObject(UnityEngine.Object o)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(o);
            else UnityEngine.Object.DestroyImmediate(o);
        }
    }
}
