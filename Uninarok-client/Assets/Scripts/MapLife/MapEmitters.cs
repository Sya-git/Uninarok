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

        /// <summary>
        /// Raio (em células, no plano do mapa) do foco da câmera dentro do qual os marcadores de efeito do RSW relançam (D43; o roBrowser usa
        /// 130). Fora dele o marcador não lança nem gasta carrier do <c>SkillEffectPlayer</c>. Ajustável aqui.
        /// </summary>
        public const int EffectCells = 130;

        /// <summary>Espera (ms) até conferir de novo um marcador fora do raio, para não conferi-lo a cada quadro (D43).</summary>
        const uint OutOfRangeRecheckMs = 250u;

        const string ShaderName = "Uninarok/RoEffect";
        const int DiscSize = 32;

        sealed class Entry
        {
            public ParticleSystem system;
            public Vector3 position;
            public bool active = true;
        }

        /// <summary>Ticks por segundo do <c>Delay</c> do marcador do RSW (D41).</summary>
        const float TicksPerSecond = 60f;

        struct Launch
        {
            public int preset;
            public Vector3 position;
            public uint due;
            /// <summary>Intervalo mínimo entre lançamentos em ms; zero: lança uma vez só.</summary>
            public uint wait;
            public bool started;
        }

        static Launch[] launches = new Launch[0];
        static int launchCount;
        static int effectGroup = -1;
        static IMapEffectPlayer effectPlayer;
        static Vector3 effectFocus;
        static float effectCellSize;
        /// <summary>Liga o atraso inicial por posição (<see cref="InitialOffset"/>); os testes o desligam para ter horários exatos.</summary>
        public static bool StaggerStart = true;
        static bool hasEffectFocus;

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
            ClearEffects();
            MapTexturePending.Clear();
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
            effectFocus = focus;
            effectCellSize = cellSize;
            hasEffectFocus = cellSize > 0f;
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

        /// <summary>Regra pura de <see cref="EffectCells"/> (D43): o marcador em <paramref name="marker"/> está a no máximo <see cref="EffectCells"/> células do foco, no plano x/z.</summary>
        public static bool InEffectRange(Vector3 marker, Vector3 focus, float cellSize)
        {
            float dx = marker.x - focus.x, dz = marker.z - focus.z;
            float reach = EffectCells * cellSize;
            return dx * dx + dz * dz <= reach * reach;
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
            var copy = emitter;   // a textura pode chegar depois (carregamento assíncrono): o material é refeito com ela
            MapTexturePending.Watch(() => textureLookup, emitter.texture, renderer, tex => MaterialWith(copy, tex));

            go.SetActive(true);
            return ps;
        }

        /// <summary>
        /// Dá um aviso por id de preset ausente (<paramref name="exists"/> falso), nomeando o mapa; ids repetidos avisam uma vez.
        /// Devolve quantos ids distintos faltam. (T15.9)
        /// </summary>
        public static int WarnMissingPresets(string map, IEnumerable<int> presets, Func<int, bool> exists, Action<string> warn)
        {
            var seen = new HashSet<int>();
            int missing = 0;
            foreach (int id in presets)
            {
                if (!seen.Add(id) || exists(id)) continue;
                missing++;
                warn($"[MapEmitters] Efeito {id} do RSW não está na tabela de efeitos (mapa '{map}'); os marcadores com esse efeito não tocam.");
            }
            return missing;
        }

        /// <summary>Intervalo de relançamento do marcador em ms: <c>Delay</c> são ticks de 60 Hz (D41), nunca menos de 1 ms.</summary>
        public static int IntervalMs(float delay) => Mathf.Max(1, Mathf.RoundToInt(delay * 1000f / TicksPerSecond));

        /// <summary>
        /// Começa os efeitos do RSW (FR-17): cada <see cref="MapEffectMarker"/> com preset na tabela toca em laço no ponto dele, e a
        /// cada <c>Delay / 60</c> s do relógio do jogo é relançado (<see cref="TickEffects"/>), só dentro de <see cref="EffectCells"/> do foco (D43). Preset ausente: um aviso por id, nomeando o mapa.
        /// Os parâmetros A a D do marcador não são repassados: <c>SkillMoments.StartEffect</c> não os aceita e o efeito autorado 44 não os lê
        /// (campo novo na família seria da SPEC-0012). Devolve quantos marcadores tocam. Chama <see cref="ClearEffects"/> antes.
        /// </summary>
        public static int BuildEffects(string map, IReadOnlyList<MapEffectMarker> markers, IMapEffectPlayer effects, uint now, Action<string> warn = null)
        {
            if (effects == null) throw new ArgumentNullException(nameof(effects));
            ClearEffects();
            if (markers == null || markers.Count == 0) return 0;
            var presets = new int[markers.Count];
            for (int i = 0; i < presets.Length; i++) presets[i] = markers[i] != null ? markers[i].preset : -1;
            WarnMissingPresets(map, presets, effects.Has, warn ?? Debug.LogWarning);

            int group = effects.BeginGroup();
            if (group < 0)
            {
                Debug.LogWarning($"[MapEmitters] Sem grupo livre para os efeitos do RSW (mapa '{map}'); eles não tocam.");
                return 0;
            }
            if (launches.Length < markers.Count) launches = new Launch[markers.Count];
            var durations = new Dictionary<int, int>();
            for (int i = 0; i < markers.Count; i++)
            {
                var m = markers[i];
                if (m == null || !effects.Has(m.preset)) continue;
                if (!durations.TryGetValue(m.preset, out int duration)) durations[m.preset] = duration = effects.DurationMs(m.preset);
                int interval = IntervalMs(m.delay);
                uint wait = duration > 0 ? (uint)Mathf.Max(interval, duration) : 0u;
                var position = m.transform.position;
                launches[launchCount++] = new Launch
                {
                    preset = m.preset, position = position, due = now + (StaggerStart ? InitialOffset(position, wait > 0u ? wait : (uint)interval) : 0u),
                    wait = wait,
                };
            }
            effectPlayer = effects;
            effectGroup = group;
            return launchCount;
        }

        /// <summary>
        /// Atraso do primeiro lançamento de um marcador, de 0 a <paramref name="period"/> ms, derivado da posição (determinístico, sem sorteio
        /// em tempo de execução): marcadores vizinhos não soltam o efeito juntos. Posição na origem dá 0.
        /// </summary>
        public static uint InitialOffset(Vector3 position, uint period)
        {
            if (period == 0u) return 0u;
            int x = Mathf.RoundToInt(position.x * 100f), y = Mathf.RoundToInt(position.y * 100f), z = Mathf.RoundToInt(position.z * 100f);
            uint h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791));
            h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13;
            return h % period;
        }

        /// <summary>
        /// A parte do quadro dos efeitos do RSW: lança o marcador cujo momento chegou e marca o próximo daqui a <c>max(Delay / 60 s, duração)</c>
        /// do relógio <paramref name="now"/> (ms, o do jogo; não conta quadros). Efeito sem duração (laço até o grupo acabar) é lançado uma vez só.
        /// Sem alocação.
        /// </summary>
        public static void TickEffects(uint now)
        {
            if (effectPlayer == null) return;
            for (int i = 0; i < launchCount; i++)
            {
                ref var l = ref launches[i];
                if (l.wait == 0 && l.started) continue;
                if ((int)(now - l.due) < 0) continue;
                // D43: só relança dentro do raio do foco; fora, espera e confere de novo (sem foco conhecido, todos tocam).
                // O efeito já lançado que ficou fora do raio termina sozinho pela duração.
                if (hasEffectFocus && !InEffectRange(l.position, effectFocus, effectCellSize))
                {
                    l.due = now + OutOfRangeRecheckMs;
                    continue;
                }
                effectPlayer.Play(l.preset, l.position, effectGroup, now);
                l.started = true;
                l.due = now + (l.wait == 0 ? 0u : l.wait);
            }
        }

        /// <summary>Quantos marcadores de efeito do RSW tocam (ou tocarão) agora.</summary>
        public static int EffectCount => launchCount;

        /// <summary>Acaba o grupo dos efeitos do RSW e esquece os marcadores.</summary>
        public static void ClearEffects()
        {
            if (effectPlayer != null && effectGroup >= 0) effectPlayer.EndGroup(effectGroup);
            effectPlayer = null;
            effectGroup = -1;
            hasEffectFocus = false;
            launchCount = 0;
        }

        static ParticleSystem.MinMaxCurve Range(Vector2 minMax) => Range(minMax.x, minMax.y);

        static ParticleSystem.MinMaxCurve Range(float min, float max)
        {
            var curve = new ParticleSystem.MinMaxCurve { mode = ParticleSystemCurveMode.TwoConstants, constantMin = min, constantMax = max };
            return curve;
        }

        static Material MaterialFor(in MapEmitter emitter) => MaterialWith(emitter, ResolveTexture(emitter.texture));

        static Material MaterialWith(in MapEmitter emitter, Texture2D texture)
        {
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
