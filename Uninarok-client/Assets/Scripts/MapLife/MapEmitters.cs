using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Emissores do mapa (PLAN-0006 4.16; SPEC-0006 FR-17, FR-29): um <c>ParticleSystem</c> por <see cref="MapEmitter"/>, criado
    /// uma vez ao carregar o mapa (<see cref="Build"/>) e destruído ao sair (<see cref="Clear"/>), e os avisos de preset ausente
    /// (T15.9). Thread principal. Sem alocação por quadro: o <c>ParticleSystem</c> simula sozinho e nada aqui roda em <c>Update</c>.
    /// <para>Velocidade: <c>Dir1</c> e <c>Dir2</c> viram <c>velocityOverLifetime</c> em espaço mundial, em duas constantes por
    /// eixo (de <c>Dir1 * Speed</c> a <c>Dir2 * Speed</c>), o que sorteia cada eixo no intervalo como uma caixa entre as duas
    /// direções; <c>startSpeed</c> fica em 0, para a forma esfera só dar a posição inicial.</para>
    /// <para>Material: o do <see cref="EffectMaterials"/> (shader <c>Uninarok/RoEffect</c> sem o modo de câmera; o billboard é do
    /// próprio <c>ParticleSystemRenderer</c>), com a mistura do par de modos e <c>ZTest</c> sempre quando <c>ZEnable</c> é falso.</para>
    /// </summary>
    public static class MapEmitters
    {
        /// <summary>Distância (em células, no plano do mapa) do foco até onde os emissores seguem tocando; além disso ficam parados (spec §6).</summary>
        public const int ActiveCells = 25;

        const string ShaderName = "Uninarok/RoEffect";
        const int DiscSize = 32;

        sealed class Entry
        {
            public ParticleSystem system;
            public Vector3 position;
            public bool active = true;
        }

        static readonly List<Entry> Entries = new List<Entry>();
        static readonly HashSet<string> WarnedTextures = new HashSet<string>(StringComparer.Ordinal);

        static Func<string, Texture2D> textureLookup;
        static EffectMaterials materials;
        static EffectSettings ownSettings;
        static EffectMaterials ownMaterials;
        static Texture2D disc;

        /// <summary>
        /// Liga os materiais e a busca de textura do runtime (a ligação é da T17.10). Sem isto, <see cref="Create"/> usa materiais
        /// próprios (shader pelo nome) e o disco macio no lugar da textura.
        /// </summary>
        public static void Configure(EffectMaterials effectMaterials, Func<string, Texture2D> lookup)
        {
            materials = effectMaterials;
            textureLookup = lookup;
        }

        /// <summary>Busca de textura sobre o catálogo da SPEC-0012: a primeira textura do efeito carregado com esse caminho, ou nulo.</summary>
        public static Func<string, Texture2D> CatalogTextures(EffectCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            return name =>
            {
                if (!catalog.TryResolve(name, out var entry)) return null;
                catalog.RequestAsset(entry);
                return catalog.TryGetAsset(entry, out var asset) && asset.Textures != null && asset.Textures.Length > 0 ? asset.Textures[0] : null;
            };
        }

        /// <summary>Cria os emissores do mapa sob <paramref name="parent"/>, uma vez; chama <see cref="Clear"/> antes se houver.</summary>
        public static void Build(MapData map, Transform parent)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            Clear();
            var emitters = map.Emitters;
            if (emitters == null) return;
            for (int i = 0; i < emitters.Length; i++)
                Entries.Add(new Entry { system = Create(emitters[i], parent), position = emitters[i].position });
        }

        /// <summary>Destrói os emissores criados por <see cref="Build"/> e solta o disco macio.</summary>
        public static void Clear()
        {
            for (int i = 0; i < Entries.Count; i++)
                if (Entries[i].system != null) DestroyObject(Entries[i].system.gameObject);
            Entries.Clear();
            WarnedTextures.Clear();
            if (disc != null) DestroyObject(disc);
            disc = null;
        }

        /// <summary>
        /// Regra pura de <see cref="ActiveCells"/>: o emissor em <paramref name="emitter"/> toca quando está a no máximo
        /// <see cref="ActiveCells"/> células do <paramref name="focus"/>, medidas no plano x/z (<paramref name="cellSize"/> em unidades por célula).
        /// </summary>
        public static bool IsActive(Vector3 emitter, Vector3 focus, float cellSize)
        {
            float dx = emitter.x - focus.x, dz = emitter.z - focus.z;
            float reach = ActiveCells * cellSize;
            return dx * dx + dz * dz <= reach * reach;
        }

        /// <summary>Chamado quando a célula do foco muda: pausa os emissores longe e retoma os perto. Só troca o estado de quem mudou, sem alocar.</summary>
        public static void UpdateFocus(Vector3 focus, float cellSize)
        {
            for (int i = 0; i < Entries.Count; i++)
            {
                var e = Entries[i];
                if (e.system == null) continue;
                bool active = IsActive(e.position, focus, cellSize);
                if (active == e.active) continue;
                e.active = active;
                if (active) e.system.Play();
                else e.system.Pause();
            }
        }

        /// <summary>Quantos emissores <see cref="Build"/> criou.</summary>
        public static int Count => Entries.Count;

        /// <summary>Se o emissor de índice <paramref name="index"/> (na ordem de <see cref="MapData.Emitters"/>) está tocando.</summary>
        public static bool IsPlaying(int index) => Entries[index].active;

        /// <summary>Cria o <c>ParticleSystem</c> do emissor sob <paramref name="parent"/>, com os valores do <paramref name="emitter"/>.</summary>
        public static ParticleSystem Create(in MapEmitter emitter, Transform parent)
        {
            // inativo até configurar: um ParticleSystem tocando não aceita mudar a duração
            var go = new GameObject("MapEmitter");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.position = emitter.position;
            var ps = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.Pause;
            main.maxParticles = Mathf.Max(1, emitter.maxCount);
            main.startLifetime = Range(emitter.life);
            main.startSize = Range(emitter.size);
            main.startColor = emitter.color;
            main.startSpeed = 0f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = Range(emitter.rate);

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            float radius = Mathf.Max(emitter.radius.x, Mathf.Max(emitter.radius.y, emitter.radius.z));
            shape.radius = radius;
            shape.scale = radius > 0f ? emitter.radius / radius : Vector3.one;

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            Vector3 a = emitter.dir1 * emitter.speed, b = emitter.dir2 * emitter.speed;
            velocity.x = Range(a.x, b.x);
            velocity.y = Range(a.y, b.y);
            velocity.z = Range(a.z, b.z);

            var force = ps.forceOverLifetime;
            force.enabled = emitter.gravity != Vector3.zero;
            force.space = ParticleSystemSimulationSpace.World;
            force.x = emitter.gravity.x;
            force.y = emitter.gravity.y;
            force.z = emitter.gravity.z;

            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = MaterialFor(emitter);

            go.SetActive(true);
            return ps;
        }

        /// <summary>
        /// Dá um aviso por id de preset ausente (<paramref name="exists"/> falso), nomeando o mapa; ids repetidos avisam uma vez.
        /// Devolve quantos ids distintos faltam. (T15.9)
        /// </summary>
        public static int WarnMissingPresets(string map, IEnumerable<int> presets, Func<int, bool> exists, Action<string> warn) =>
            throw new NotImplementedException();

        static ParticleSystem.MinMaxCurve Range(Vector2 minMax) => Range(minMax.x, minMax.y);

        static ParticleSystem.MinMaxCurve Range(float min, float max)
        {
            var curve = new ParticleSystem.MinMaxCurve { mode = ParticleSystemCurveMode.TwoConstants, constantMin = min, constantMax = max };
            return curve;
        }

        static Material MaterialFor(in MapEmitter emitter)
        {
            Texture2D texture = ResolveTexture(emitter.texture);
            var pool = materials ?? OwnMaterials();
            if (pool == null) return null;
            return pool.Get(texture, (byte)emitter.srcMode, (byte)emitter.destMode, EffectFacing.Ground, false, 0f, out _, overlay: !emitter.zEnable);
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

        static Texture2D ResolveTexture(string name)
        {
            Texture2D found = textureLookup != null && !string.IsNullOrEmpty(name) ? textureLookup(name) : null;
            if (found != null) return found;
            // um aviso por arquivo (não por emissor)
            if (WarnedTextures.Add(name ?? string.Empty))
                Debug.LogWarning($"[MapEmitters] Textura de emissor ausente: '{name}'; usando um disco macio.");
            return SoftDisc();
        }

        static Texture2D SoftDisc()
        {
            if (disc != null) return disc;
            disc = new Texture2D(DiscSize, DiscSize, TextureFormat.RGBA32, false)
            {
                name = "MapEmitterDisc",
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
