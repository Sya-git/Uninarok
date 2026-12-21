using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Camada de nuvens de runtime (plano §4.12 e §4.18, FR-24): um <c>ParticleSystem</c> de puffs com textura, que sobem de alfa,
    /// ficam um tempo e descem, num quadrado ao redor do objeto do campo, a uma altura acima do chão. Os efeitos 233 e 516 criam
    /// o campo com a configuração padrão de <see cref="MapWeatherSettings"/> (<see cref="Create"/>); o <c>MapSky</c> (T18.3)
    /// o reaproveita com os parâmetros de um <see cref="MapCloudLayer"/> (<see cref="Configure(MapCloudLayer)"/>). Thread principal.
    /// Sem alocação por quadro: nada aqui roda em <c>Update</c>.
    /// <para>Textura: pela busca do catálogo (<see cref="ConfigureRuntime"/>, a mesma do <c>MapEmitters</c>); ausente, disco macio
    /// gerado e um aviso por arquivo.</para>
    /// </summary>
    public sealed class MapCloudField : MonoBehaviour
    {
        const string ShaderName = "Uninarok/RoEffect";
        const int DiscSize = 32;

        static readonly HashSet<string> WarnedTextures = new HashSet<string>(StringComparer.Ordinal);

        static Func<string, Texture2D> textureLookup;
        static EffectMaterials materials;
        static EffectSettings ownSettings;
        static EffectMaterials ownMaterials;
        static Texture2D disc;
        static MapWeatherSettings defaultSettings;

        ParticleSystem system;
        int cloudCount;

        public int EffectId { get; private set; }

        /// <summary>Quantidade de nuvens vivas ao mesmo tempo da camada configurada.</summary>
        public int CloudCount => cloudCount;

        /// <summary>O <c>ParticleSystem</c> das nuvens (nulo antes de configurar).</summary>
        public ParticleSystem System => system;

        /// <summary>Liga os materiais e a busca de textura do runtime (a ligação é da T17.10). Sem isto, materiais próprios e disco macio.</summary>
        public static void ConfigureRuntime(EffectMaterials effectMaterials, Func<string, Texture2D> lookup)
        {
            materials = effectMaterials;
            textureLookup = lookup;
        }

        /// <summary>Solta o que é estático (texturas geradas, avisos já dados); chamado em <c>LeaveMap</c> pela ligação.</summary>
        public static void ClearStatics()
        {
            WarnedTextures.Clear();
            if (disc != null) DestroyObject(disc);
            disc = null;
        }

        /// <summary>
        /// Cria o campo do efeito (233 ou 516) sob <paramref name="parent"/>, com a configuração de <paramref name="settings"/>
        /// (nulo: os valores padrão de <see cref="MapWeatherSettings"/>). Outro id: <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public static MapCloudField Create(Transform parent, int effectId, MapWeatherSettings settings = null)
        {
            if (settings == null) settings = DefaultSettings();
            CloudLayerSettings layer;
            switch (effectId)
            {
                case MapAtmosphere.Clouds: layer = settings.clouds; break;
                case MapAtmosphere.CloudsDense: layer = settings.cloudsDense; break;
                default: throw new ArgumentOutOfRangeException(nameof(effectId), effectId, "Só os efeitos 233 e 516 são campos de nuvens.");
            }
            var go = new GameObject("MapCloudField" + effectId);
            if (parent != null) go.transform.SetParent(parent, false);
            var field = go.AddComponent<MapCloudField>();
            field.EffectId = effectId;
            field.Configure(layer);
            return field;
        }

        /// <summary>Cria um campo a partir de um bloco do <c>mapskydata</c> (T18.3).</summary>
        public static MapCloudField Create(Transform parent, MapCloudLayer layer, string texturePath = null)
        {
            var go = new GameObject("MapCloudField");
            if (parent != null) go.transform.SetParent(parent, false);
            var field = go.AddComponent<MapCloudField>();
            field.Configure(layer, texturePath);
            return field;
        }

        /// <summary>Refaz o campo com os parâmetros de um <see cref="MapCloudLayer"/> do <c>mapskydata</c>.</summary>
        public void Configure(MapCloudLayer layer, string texturePath = null) => Configure(CloudLayerSettings.From(layer, texturePath));

        /// <summary>Refaz o <c>ParticleSystem</c> com os valores da camada (destrói o anterior).</summary>
        public void Configure(CloudLayerSettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (system != null) DestroyObject(system.gameObject);
            cloudCount = Mathf.Max(1, s.count);

            // inativo até configurar: um ParticleSystem tocando não aceita mudar a duração
            var go = new GameObject("Clouds");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, (s.height.x + s.height.y) * 0.5f, 0f);
            system = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();

            float holdMin = Mathf.Max(0f, Mathf.Min(s.hold.x, s.hold.y));
            float holdMax = Mathf.Max(holdMin, Mathf.Max(s.hold.x, s.hold.y));
            float lifeMin = s.fadeIn + holdMin + s.fadeOut;
            float lifeMax = s.fadeIn + holdMax + s.fadeOut;
            float lifeAvg = (lifeMin + lifeMax) * 0.5f;

            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = cloudCount;
            main.startLifetime = Range(lifeMin, lifeMax);
            main.startSize = Range(s.size.x, s.size.y);
            main.startRotation = Range(0f, Mathf.PI * 2f);
            main.startColor = new Color(s.color.r, s.color.g, s.color.b, 1f);
            main.startSpeed = 0f;

            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = cloudCount / Mathf.Max(0.01f, lifeAvg);   // população estável: count vivas ao mesmo tempo

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(s.halfExtent * 2f, Mathf.Max(0.01f, Mathf.Abs(s.height.y - s.height.x)), s.halfExtent * 2f);

            var velocity = system.velocityOverLifetime;
            velocity.enabled = s.drift > 0f;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = Range(-s.drift, s.drift);
            velocity.y = Range(0f, 0f);   // os três eixos precisam do mesmo modo de curva
            velocity.z = Range(-s.drift, s.drift);

            var color = system.colorOverLifetime;
            color.enabled = true;
            float inFrac = Mathf.Clamp01(s.fadeIn / lifeAvg);
            float outFrac = Mathf.Clamp01(1f - s.fadeOut / lifeAvg);
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(s.maxAlpha * s.color.a, inFrac),
                    new GradientAlphaKey(s.maxAlpha * s.color.a, Mathf.Max(inFrac, outFrac)),
                    new GradientAlphaKey(0f, 1f),
                });
            color.color = gradient;

            var sizeOverLifetime = system.sizeOverLifetime;
            sizeOverLifetime.enabled = s.expandRate > 0f;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 1f + s.expandRate));

            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = MaterialFor(s);
            var layer = s;   // a textura pode chegar depois (carregamento assíncrono)
            MapTexturePending.Watch(() => textureLookup, layer.texturePath, renderer, tex => MaterialWith(layer, tex));

            go.SetActive(true);
            system.Play();
        }

        static MapWeatherSettings DefaultSettings()
        {
            if (defaultSettings == null)
            {
                defaultSettings = ScriptableObject.CreateInstance<MapWeatherSettings>();
                defaultSettings.hideFlags = HideFlags.HideAndDontSave;
            }
            return defaultSettings;
        }

        static ParticleSystem.MinMaxCurve Range(float min, float max) =>
            new ParticleSystem.MinMaxCurve { mode = ParticleSystemCurveMode.TwoConstants, constantMin = min, constantMax = max };

        static Material MaterialFor(CloudLayerSettings s) => MaterialWith(s, ResolveTexture(s.texturePath));

        static Material MaterialWith(CloudLayerSettings s, Texture2D texture)
        {
            var pool = materials ?? OwnMaterials();
            if (pool == null) return null;
            return pool.Get(texture, (byte)s.blend.x, (byte)s.blend.y, EffectFacing.Ground, false, 0f, out _, overlay: false);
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

        /// <summary>
        /// Material de efeito para outro sistema do céu (as estrelas do <c>MapSky</c>), pela mesma busca de textura e o mesmo
        /// disco macio de reserva; <paramref name="what"/> entra no aviso único por arquivo.
        /// </summary>
        internal static Material PuffMaterial(string path, byte srcBlend, byte dstBlend, string what) =>
            PuffMaterialWith(ResolveTexture(path, what), srcBlend, dstBlend);

        /// <summary>O mesmo material de <see cref="PuffMaterial"/> com a textura já em mãos (a que chegou depois).</summary>
        internal static Material PuffMaterialWith(Texture2D texture, byte srcBlend, byte dstBlend)
        {
            var pool = materials ?? OwnMaterials();
            if (pool == null) return null;
            return pool.Get(texture, srcBlend, dstBlend, EffectFacing.Ground, false, 0f, out _, overlay: false);
        }

        /// <summary>Registra o renderer para trocar o material quando a textura de <paramref name="path"/> chegar (carregamento assíncrono).</summary>
        internal static void WatchPuff(string path, Renderer renderer, byte srcBlend, byte dstBlend) =>
            MapTexturePending.Watch(() => textureLookup, path, renderer, tex => PuffMaterialWith(tex, srcBlend, dstBlend));

        static Texture2D ResolveTexture(string path, string what = "nuvem")
        {
            Texture2D found = textureLookup != null && !string.IsNullOrEmpty(path) ? textureLookup(path) : null;
            if (found != null) return found;
            // um aviso por arquivo (não por campo)
            if (WarnedTextures.Add(path ?? string.Empty))
                Debug.LogWarning($"[MapCloudField] Textura de {what} ausente: '{path}'; usando um disco macio.");
            return SoftDisc();
        }

        static Texture2D SoftDisc()
        {
            if (disc != null) return disc;
            disc = new Texture2D(DiscSize, DiscSize, TextureFormat.RGBA32, false)
            {
                name = "MapCloudDisc",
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

        static void DestroyObject(UnityEngine.Object o)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(o);
            else UnityEngine.Object.DestroyImmediate(o);
        }
    }
}
