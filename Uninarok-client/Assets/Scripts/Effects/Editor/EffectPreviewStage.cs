using System;
using UnityEditor;
using UnityEngine;
using Uninarok.Catalog;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Sprites;
using Uninarok.Sprites;
using Object = UnityEngine.Object;

namespace Uninarok.Effects.Editor
{
    /// <summary>
    /// A preview scene with its own <see cref="EffectRuntime"/> and an orbit camera (SPEC-0012 FR-11, plan 4.11): the runtime's
    /// root, pooled objects and materials live in a <see cref="PreviewRenderUtility"/> scene, so nothing reaches an open scene.
    /// The camera is a 15 degree perspective on a sphere around <see cref="Target"/>; the background is dark, grey, a checker
    /// on a far quad or a 0.5 u ground grid. The window ticks it and calls <see cref="Render(Rect)"/>. Dispose it to release everything.
    /// <para>Tem duas entidades de preview a 5 células uma da outra, o alvo na origem e o conjurador atrás e à esquerda, e é o
    /// <see cref="IEffectEntities"/> do seu runtime (SPEC-0012 FR-13, plano 4.11).</para>
    /// </summary>
    public sealed class EffectPreviewStage : IDisposable, IEffectEntities
    {
        public enum BackgroundKind { Dark, Grey, Checker, Grid }

        /// <summary>The effect sprite material of the game's sprites (what <c>WorldBootstrap.UnitMaterial</c> holds).</summary>
        public const string SpriteMaterialPath = "Assets/Art/Materials/sprite_unit.mat";
        public const string SettingsPath = "Assets/Settings/Effects/EffectSettings.asset";
        public const float FieldOfView = 15f;
        public const float GridCell = 0.5f;
        /// <summary>Ids das entidades de preview.</summary>
        public const uint CasterId = 1, TargetId = 2;
        // Entre a grade (-0.001) e o plano dos efeitos (0), para não encobrir quads de chão.
        const float MarkerHeight = -0.0005f;
        // A 5 células do alvo (3, 4, 5), na diagonal para caber no enquadramento inicial da câmera.
        static readonly Vector3 CasterStart = new Vector3(-3 * GridCell, 0f, 4 * GridCell);
        const float CheckerDistance = 120f;
        const float GridHalfSize = 20f;

        readonly PreviewRenderUtility preview;
        readonly GameObject root;
        readonly GameObject checkerQuad;
        readonly GameObject gridQuad;
        readonly Material checkerMaterial, gridMaterial;
        readonly Texture2D checkerTexture, gridTexture;
        readonly GameObject casterMarker, targetMarker;
        readonly Material casterMaterial, targetMaterial;
        Vector3 casterFeet = CasterStart, targetFeet;
        readonly EffectSettings settings;
        readonly bool ownsSettings;
        BackgroundKind background;
        bool disposed;
        SpriteCatalog spriteCatalog;
        bool spriteCatalogLoaded;

        public EffectPreviewStage(EffectCatalog catalog, EffectSettings settings = null)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            Catalog = catalog;
            if (settings == null) settings = AssetDatabase.LoadAssetAtPath<EffectSettings>(SettingsPath);
            if (settings == null) { settings = ScriptableObject.CreateInstance<EffectSettings>(); ownsSettings = true; }
            this.settings = settings;

            preview = new PreviewRenderUtility();
            var cam = preview.camera;
            cam.orthographic = false;
            cam.fieldOfView = FieldOfView;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;

            root = new GameObject("Effect Preview Root") { hideFlags = HideFlags.HideAndDontSave };
            preview.AddSingleGO(root);
            Runtime = new EffectRuntime(catalog, this.settings, root.transform, 64);
            // Sprite entries draw their real sprites with no Addressables and no play mode: the catalog is read from the imported
            // index assets once, on the first sprite lookup, and the animation is loaded through the AssetDatabase (T8.5).
            Runtime.SpriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            Runtime.SpriteAnimations.Resolver = ResolveSprite;
            Runtime.SpriteAnimations.StillResolver = ResolveStill;
            Runtime.Entities = this;

            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            checkerTexture = MakeTexture(2, 16, new Color(0.30f, 0.30f, 0.30f), new Color(0.42f, 0.42f, 0.42f), false);
            gridTexture = MakeTexture(1, 64, new Color(0.22f, 0.22f, 0.22f, 1f), new Color(0.55f, 0.55f, 0.55f, 1f), true);
            checkerMaterial = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave, mainTexture = checkerTexture };
            gridMaterial = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave, mainTexture = gridTexture };
            checkerQuad = MakeQuad("Checker", checkerMaterial);
            gridQuad = MakeQuad("Grid", gridMaterial);
            gridQuad.transform.SetPositionAndRotation(new Vector3(0f, -0.001f, 0f), Quaternion.Euler(90f, 0f, 0f));
            gridQuad.transform.localScale = new Vector3(GridHalfSize * 2f, GridHalfSize * 2f, 1f);
            gridMaterial.mainTextureScale = new Vector2(GridHalfSize * 2f / GridCell, GridHalfSize * 2f / GridCell);
            casterMaterial = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave, color = new Color(0.25f, 0.55f, 0.95f) };
            targetMaterial = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave, color = new Color(0.95f, 0.35f, 0.25f) };
            casterMarker = MakeMarker("Caster", casterMaterial, casterFeet);
            targetMarker = MakeMarker("Target", targetMaterial, targetFeet);
            ShowMarkers = false;
            Background = BackgroundKind.Dark;
        }

        /// <summary>The sprite catalog read from the imported index assets; null until the first sprite lookup, and when none is imported.</summary>
        public SpriteCatalog SpriteCatalog => spriteCatalog;

        SpriteAnimation ResolveSprite(string name)
        {
            if (!TryFindSprite(name, out var reference) || !reference.HasAnimation) return null;
            string path = AssetDatabase.GUIDToAssetPath(reference.Animation.AssetGUID);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SpriteAnimation>(path);
        }

        // ACT estático: o catálogo guarda só o sprite, um sub-asset da folha (plano D54).
        Sprite ResolveStill(string name)
        {
            if (!TryFindSprite(name, out var reference) || !reference.HasStill) return null;
            string path = AssetDatabase.GUIDToAssetPath(reference.Still.AssetGUID);
            return string.IsNullOrEmpty(path) ? null : RoSpriteSheetWriter.LoadSprite(path, reference.Still.SubObjectName);
        }

        bool TryFindSprite(string name, out SpriteRef reference)
        {
            if (!spriteCatalogLoaded)
            {
                spriteCatalogLoaded = true;
                spriteCatalog = RoCatalogLookupWindow.LoadInEditor(new RoOutputRoots());
                Runtime.SpriteCatalog = spriteCatalog;   // clears the lookup's cache, so only here, before anything is found
            }
            reference = default;
            return spriteCatalog != null && spriteCatalog.TryGetEffect(name, out reference);
        }

        /// <summary>True when the effect is a sprite entry that bound a drawable actor (not the placeholder); tests and the window.</summary>
        public bool DrawsSprite(EffectHandle handle)
        {
            var part = Runtime.InstanceOf(handle)?.SpritePart;
            return part != null && part.CanDraw && part.Actor != null && part.Actor.gameObject.activeSelf;
        }

        /// <summary>Posição dos pés de uma das duas entidades de preview (<see cref="CasterId"/>, <see cref="TargetId"/>).</summary>
        public bool TryGetPosition(uint id, out Vector3 feet)
        {
            feet = id == CasterId ? casterFeet : id == TargetId ? targetFeet : default;
            return id == CasterId || id == TargetId;
        }

        /// <summary>Move uma entidade de preview e o marcador dela; um id desconhecido é ignorado. Os efeitos veem a posição
        /// nova no próximo <see cref="Tick"/>.</summary>
        public void MoveEntity(uint id, Vector3 feet)
        {
            if (id == CasterId) { casterFeet = feet; PlaceMarker(casterMarker, feet); }
            else if (id == TargetId) { targetFeet = feet; PlaceMarker(targetMarker, feet); }
        }

        /// <summary>Desenha os marcadores das duas entidades (a janela liga; desligados, o palco mostra só os efeitos).</summary>
        public bool ShowMarkers
        {
            get => casterMarker.activeSelf;
            set { casterMarker.SetActive(value); targetMarker.SetActive(value); }
        }

        /// <summary>Há um efeito de tremor dentro da sua janela. A câmera do preview não tem Cinemachine: o palco só indica
        /// (SPEC-0012 FR-14, plano 4.11).</summary>
        public bool IsShaking => Runtime.HasActiveShake;

        public EffectCatalog Catalog { get; }
        public EffectRuntime Runtime { get; }

        public float Yaw { get; set; }
        public float Pitch { get; set; } = 35f;
        public float Distance { get; set; } = 14f;
        /// <summary>The point the camera looks at.</summary>
        public Vector3 Target { get; set; } = new Vector3(0f, 0.5f, 0f);

        public Quaternion CameraRotation => Quaternion.Euler(Pitch, Yaw, 0f);
        public Camera Camera => preview.camera;

        public BackgroundKind Background
        {
            get => background;
            set
            {
                background = value;
                preview.camera.backgroundColor = value == BackgroundKind.Grey ? new Color(0.5f, 0.5f, 0.5f, 1f) : new Color(0.12f, 0.12f, 0.13f, 1f);
                checkerQuad.SetActive(value == BackgroundKind.Checker);
                gridQuad.SetActive(value == BackgroundKind.Grid);
            }
        }

        /// <summary>Plays at the origin of the stage; the caller keeps the handle.</summary>
        public EffectHandle Play(EffectRef entry, bool loop = false) => Runtime.Play(entry, Vector3.zero, loop);

        /// <summary>Plays the catalog key at the origin; <c>default</c> when the key is not in the catalog.</summary>
        public EffectHandle Play(string key, bool loop = false)
        {
            return Catalog.TryResolve(key, out var entry) ? Runtime.Play(entry, Vector3.zero, loop) : default;
        }

        /// <summary>Advances the runtime by wall seconds (the window calls it from <c>EditorApplication.update</c>).</summary>
        public void Tick(float deltaSeconds)
        {
            // a câmera da órbita é a que desenha este runtime (rotateToTarget, rotateWithCamera; plano 4.12)
            Runtime.View = EffectSystemDriver.ViewOf(CameraRotation);
            Runtime.Tick(deltaSeconds);
        }

        void PlaceCamera()
        {
            var cam = preview.camera;
            cam.transform.rotation = CameraRotation;
            cam.transform.position = Target - cam.transform.forward * Mathf.Max(0.5f, Distance);
            if (checkerQuad.activeSelf)
            {
                var t = checkerQuad.transform;
                t.rotation = cam.transform.rotation;
                t.position = cam.transform.position + cam.transform.forward * CheckerDistance;
                float h = 2f * CheckerDistance * Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) * 1.2f;
                float w = h * Mathf.Max(1f, cam.aspect);
                t.localScale = new Vector3(w, h, 1f);
                checkerMaterial.mainTextureScale = new Vector2(w / 4f, h / 4f);
            }
        }

        /// <summary>The preview in a window rectangle.</summary>
        public Texture Render(Rect rect)
        {
            preview.BeginPreview(rect, GUIStyle.none);
            PlaceCamera();
            UpdateSortingGroups();
            preview.camera.Render();
            return preview.EndPreview();
        }

        /// <summary>Renders into <paramref name="target"/> (Save image); the caller owns the texture.</summary>
        public void Render(RenderTexture target)
        {
            var cam = preview.camera;
            var previous = cam.targetTexture;
            cam.targetTexture = target;
            cam.aspect = (float)target.width / target.height;
            PlaceCamera();
            UpdateSortingGroups();
            cam.Render();
            cam.ResetAspect();
            cam.targetTexture = previous;
        }

        // O palco não roda o laço do jogo, que recalcula os SortingGroup das unidades; sem isso cada camada ordena pela própria
        // ordem (a cabeça, 64 e 65) antes da fila e passa na frente dos efeitos (PLAN-0012 D67).
        static void UpdateSortingGroups() => UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Runtime.Dispose();
            if (root != null) Object.DestroyImmediate(root);
            if (checkerQuad != null) Object.DestroyImmediate(checkerQuad);
            if (gridQuad != null) Object.DestroyImmediate(gridQuad);
            if (checkerMaterial != null) Object.DestroyImmediate(checkerMaterial);
            if (gridMaterial != null) Object.DestroyImmediate(gridMaterial);
            if (checkerTexture != null) Object.DestroyImmediate(checkerTexture);
            if (gridTexture != null) Object.DestroyImmediate(gridTexture);
            if (casterMarker != null) Object.DestroyImmediate(casterMarker);
            if (targetMarker != null) Object.DestroyImmediate(targetMarker);
            if (casterMaterial != null) Object.DestroyImmediate(casterMaterial);
            if (targetMaterial != null) Object.DestroyImmediate(targetMaterial);
            if (ownsSettings && settings != null) Object.DestroyImmediate(settings);
            preview.Cleanup();
        }

        GameObject MakeQuad(string name, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.hideFlags = HideFlags.HideAndDontSave;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            preview.AddSingleGO(go);
            return go;
        }

        // um quadrado de meia célula deitado no chão
        GameObject MakeMarker(string name, Material material, Vector3 feet)
        {
            var go = MakeQuad(name, material);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(GridCell * 0.5f, GridCell * 0.5f, 1f);
            PlaceMarker(go, feet);
            return go;
        }

        static void PlaceMarker(GameObject marker, Vector3 feet) =>
            marker.transform.position = feet + new Vector3(0f, MarkerHeight, 0f);

        // cells x cells squares of px pixels in two shades (checker), or one tile with a 1 px border on two edges (grid)
        static Texture2D MakeTexture(int cells, int px, Color a, Color b, bool lines)
        {
            int size = cells * px;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = lines
                        ? (x == 0 || y == 0 ? b : a)
                        : (((x / px) + (y / px)) % 2 == 0 ? a : b);
                }
            t.SetPixels(pixels);
            t.Apply(true);
            t.filterMode = lines ? FilterMode.Trilinear : FilterMode.Point;
            return t;
        }
    }
}
