using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Uninarok.Effects.Editor;

namespace Uninarok.Effects.Tests
{
    /// <summary>
    /// FR-11: an effect asset is loaded through <see cref="AssetDatabaseEffectSource"/> and played in an
    /// <see cref="EffectPreviewStage"/>; the play test uses firewall.str resolved through the real effect index.
    /// </summary>
    public sealed class EffectPreviewStageTests
    {
        // an imported sprite effect asset (SPEC-0008), used by the GUID source test
        const string AssetPath = "Assets/Art/Imported/effect/sprite/이팩트/05vallentine.act.asset";

        EffectPreviewStage stage;

        [TearDown] public void TearDown() { stage?.Dispose(); stage = null; }

        // the real catalog index (T6.9) and the imported firewall.str asset (T3.14)
        const string FirewallKey = "texture/effect/firewall.str";

        EffectCatalog CatalogOf(out string key)
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            Assert.That(index, Is.Not.Null, "effect index present at " + EffectCatalog.IndexKey);
            key = FirewallKey;
            Assert.That(System.Array.IndexOf(index.Keys, key), Is.GreaterThanOrEqualTo(0), "index lists " + key);
            return EffectCatalog.Create(index, new AssetDatabaseEffectSource());
        }

        [Test]
        public void SourceLoadsAssetByGuid_FR11()
        {
            var source = new AssetDatabaseEffectSource();
            EffectAsset loaded = null; bool called = false;
            source.Load(new EffectAssetRef { Guid = AssetDatabase.AssetPathToGUID(AssetPath) }, a => { called = true; loaded = a; });
            Assert.That(called, Is.True);
            Assert.That(loaded, Is.Not.Null);

            called = false; loaded = new EffectAsset();
            source.Load(new EffectAssetRef { Guid = "00000000000000000000000000000000" }, a => { called = true; loaded = a; });
            Assert.That(called, Is.True);
            Assert.That(loaded, Is.Null, "unknown GUID reports null");
        }

        // PLAN-0012 D67: o palco não roda o laço do jogo; sem recalcular os SortingGroup, a camada de ordem 65 de uma unidade (a
        // cabeça) passava na frente de um efeito. Duas camadas num grupo e um quad de efeito na fila 3100, mais longe da câmera.
        [Test]
        public void Render_AHighOrderLayerOfAUnit_StaysUnderAnEffect_D67()
        {
            var catalog = CatalogOf(out _);
            stage = new EffectPreviewStage(catalog);
            stage.Background = EffectPreviewStage.BackgroundKind.Dark;
            stage.Yaw = 0f; stage.Pitch = 0f; stage.Target = Vector3.zero; stage.Distance = 10f;
            var scene = stage.Camera.scene;
            var white = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            white.SetPixels32(px); white.Apply();
            var spriteMat = new Material(Shader.Find("Uninarok/RoSprite"));
            var unit = new GameObject("Unit") { hideFlags = HideFlags.HideAndDontSave };
            var effect = new GameObject("Effect") { hideFlags = HideFlags.HideAndDontSave };
            var mesh = new Mesh();
            try
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(unit, scene);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(effect, scene);
                unit.AddComponent<UnityEngine.Rendering.SortingGroup>();
                var head = new GameObject("Head") { hideFlags = HideFlags.HideAndDontSave };
                head.transform.SetParent(unit.transform, false);
                var r = head.AddComponent<SpriteRenderer>();
                r.sprite = Sprite.Create(white, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 2f);
                r.sharedMaterial = spriteMat; r.color = Color.red; r.sortingOrder = 65;
                effect.transform.position = new Vector3(0f, 0f, 1f);   // atrás da unidade, vista do sul
                Color32 blue = new Color32(0, 0, 255, 255);
                mesh.vertices = new[] { new Vector3(-2, -2, 0), new Vector3(2, -2, 0), new Vector3(2, 2, 0), new Vector3(-2, 2, 0) };
                mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                mesh.colors32 = new[] { blue, blue, blue, blue };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                effect.AddComponent<MeshFilter>().sharedMesh = mesh;
                effect.AddComponent<MeshRenderer>().sharedMaterial = stage.Runtime.Materials.Get(white, 5, 6, EffectFacing.Ground, false);

                var png = new Texture2D(2, 2);
                png.LoadImage(EffectEvidence.CapturePng(stage, 32, 32));
                Color32 c = png.GetPixel(16, 16);
                Object.DestroyImmediate(png);
                Assert.That(c.b, Is.GreaterThan(200), $"o efeito por cima da camada de ordem 65 (cor {c})");
                Assert.That(c.r, Is.LessThan(50), $"a camada da unidade embaixo (cor {c})");
            }
            finally
            {
                Object.DestroyImmediate(unit); Object.DestroyImmediate(effect); Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(spriteMat); Object.DestroyImmediate(white);
            }
        }

        [Test]
        public void PlayInStage_ActiveCountOne_FR11()
        {
            var catalog = CatalogOf(out string key);
            stage = new EffectPreviewStage(catalog);
            Assert.That(stage.Camera.fieldOfView, Is.EqualTo(15f));

            var handle = stage.Play(key, loop: true);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(1));
            Assert.That(stage.Runtime.IsActive(handle), Is.True);

            stage.Tick(0.1f);
            foreach (EffectPreviewStage.BackgroundKind b in System.Enum.GetValues(typeof(EffectPreviewStage.BackgroundKind)))
            {
                stage.Background = b;
                Assert.That(stage.Render(new Rect(0, 0, 64, 64)), Is.Not.Null);
            }
            stage.Runtime.Stop(handle);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(0));
        }

        // T8.5, FR-11: sprite effects show their real sprites in the preview (no sprite catalog warning, no placeholder)
        [TestCase("sprite/이팩트/05vallentine.act")]
        [TestCase("sprite/이팩트/fireball.act")]
        [TestCase("sprite/이팩트/particle4.act")]     // sprite parado (T14.9b, plano D54)
        public void SpriteEffect_DrawsRealSprite_FR11(string key)
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            Assert.That(index, Is.Not.Null);
            stage = new EffectPreviewStage(EffectCatalog.Create(index, new AssetDatabaseEffectSource()));
            string warning = null;
            stage.Runtime.Warned += (k, m) => warning = m;
            var handle = stage.Play(key, loop: true);
            Assert.That(stage.Runtime.IsActive(handle), Is.True, key);
            for (int i = 0; i < 5; i++) stage.Tick(0.05f);
            Assert.That(warning, Is.Null, "no warning (placeholder) for " + key);
            Assert.That(stage.Runtime.SpriteMaterial, Is.Not.Null, "sprite material");
            Assert.That(stage.DrawsSprite(handle), Is.True, "drawable sprite part for " + key);
        }

        [Test]
        public void SpriteEffect_RenderIsNotFlat_FR11()
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            stage = new EffectPreviewStage(EffectCatalog.Create(index, new AssetDatabaseEffectSource()));
            var handle = stage.Play("sprite/이팩트/fireball.act", loop: true);
            for (int i = 0; i < 10; i++) stage.Tick(0.05f);
            stage.Distance = 6f;
            byte[] png = EffectEvidence.CapturePng(stage, 512, 512);
            var tex = new Texture2D(2, 2);
            Assert.That(tex.LoadImage(png), Is.True);
            var px = tex.GetPixels32();
            var bg = px[0];
            int diff = 0;
            foreach (var p in px) if (System.Math.Abs(p.r - bg.r) + System.Math.Abs(p.g - bg.g) + System.Math.Abs(p.b - bg.b) > 24) diff++;
            Object.DestroyImmediate(tex);
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "preview-sprite");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "fireball.png"), png);
            Debug.Log("[T8.5] non-background pixel ratio " + (diff / (float)px.Length).ToString("F4") + " of " + px.Length);
            Assert.That(diff, Is.GreaterThan(px.Length / 200), "something is drawn");
        }

        // T8.6, FR-3, plan D33: the most common STR pair 5 > 7 (SrcAlpha / DstAlpha) drawn into the window's HDR target
        // (ARGBHalf, alpha not clamped) must not brighten whole quads. Before D33 the destination alpha grew above 1 inside
        // earlier quads and the DstAlpha factor amplified them to white rectangles; the real client's backbuffer has no alpha.
        [Test]
        public void HastyFireFrame32_WindowTarget_HasNoWhiteQuads_FR3()
        {
            const string key = "texture/effect/night_watch/nw_hasty_fire_in_the_hole/hasty_fire_in_the_hole/hasty_fire_in_the_hole_7x7.str";
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            Assert.That(index, Is.Not.Null);
            stage = new EffectPreviewStage(EffectCatalog.Create(index, new AssetDatabaseEffectSource()));
            stage.Distance = 10f;
            var handle = stage.Play(key, loop: true);
            Assert.That(stage.Runtime.IsActive(handle), Is.True, key);
            stage.Tick(0.01f);
            stage.Runtime.Seek(handle, 32f / 60f);
            stage.Tick(0f);

            var window = stage.Render(new Rect(0, 0, 256, 256));   // the preview window's own target
            var rt = RenderTexture.GetTemporary(window.width, window.height, 0, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(window.width, window.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(window, rt);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, window.width, window.height), 0, 0);
                tex.Apply(false);
                int white = 0;
                foreach (var p in tex.GetPixels32()) if (p.r > 220 && p.g > 220 && p.b > 200) white++;
                Debug.Log("[T8.6] near-white pixels " + white + " of " + (window.width * window.height));
                Assert.That(white, Is.LessThan(window.width * window.height / 500), "no near-white quads at frame 32");
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
            }
        }

        // T8.8 (FR-2, FR-3, plan D37): angelus.str layers 1 and 8 use One / Zero on colour-keyed BMPs; the keyed texels must draw
        // nothing, so the 64 px quad of frame 59 shows the bell only, not the texture's RGB under the key.
        [Test]
        public void AngelusFrame59_KeyedBackground_DrawsNothing_FR3()
        {
            Assert.That(CountNonBackdrop("texture/effect/angelus.str", 59), Is.LessThan(256 * 256 / 25),
                "only the bell, not the quad's background");
        }

        // T8.9 (FR-7, plan D38): the warp sparkle, camera-facing on pok1.tga, drew nothing because its serialized SizeScale was an
        // empty curve (size 0). At frame 38 (alpha 1) the glow must show.
        [Test]
        public void WarpSparkleFrame38_Draws_FR7()
        {
            Assert.That(CountNonBackdrop("texture/effect/_authored/warp_portal/sparkle.quad", 38), Is.GreaterThan(100),
                "the sparkle glow is drawn");
        }

        // T8.10 (FR-7, plan D39): the sparkle's glow ends smoothly: the ring just outside the glow (the clipped alpha tail of
        // pok1.tga) equals the backdrop, no square outline, while the centre is bright.
        [Test]
        public void WarpSparkleFrame38_NoSquareOutline_FR7()
        {
            var px = RenderPixels("texture/effect/_authored/warp_portal/sparkle.quad", 38, out int size);
            var bg = px[0];
            int cx = 0, cy = 0, best = -1;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                var p = px[y * size + x]; int v = p.r + p.g + p.b;
                if (v > best) { best = v; cx = x; cy = y; }
            }
            Assert.That(best / 3 - (bg.r + bg.g + bg.b) / 3, Is.GreaterThan(60), "bright centre");
            // quad edge = 50 px / 35 per cell at the stage's scale; scan a square ring of half side r around the peak: the tail
            // outside the glow must stay within 3 levels of the backdrop at the far ring (where only the clipped tail lived)
            int worst = 0;
            for (int r = 20; r <= 40; r += 4)
                for (int t = -r; t <= r; t += 2)
                    foreach (var (x, y) in new[] { (cx + t, cy - r), (cx + t, cy + r), (cx - r, cy + t), (cx + r, cy + t) })
                    {
                        if (x < 0 || y < 0 || x >= size || y >= size) continue;
                        var p = px[y * size + x];
                        worst = Mathf.Max(worst, Mathf.Abs(p.r - bg.r) + Mathf.Abs(p.g - bg.g) + Mathf.Abs(p.b - bg.b));
                    }
            Debug.Log("[T8.10] worst ring deviation " + worst + " centre " + cx + "," + cy);
            Assert.That(worst, Is.LessThanOrEqualTo(9), "backdrop-equal outside the glow");
        }

        // T8.11 (FR-6, FR-11, plan D40): switching the effect leaves nothing of the previous one on the stage. The pooled slot's
        // object is reused by the next play; a sprite or model part never writes its mesh, so the last STR / authored frame stayed.
        const string StrKey = "texture/effect/angelus.str";
        const string QuadKey = "texture/effect/_authored/warp_portal/sparkle.quad";
        const string SpriteKey = "sprite/이팩트/fireball.act";

        [TestCase(StrKey, 59, SpriteKey, 10)]
        [TestCase(QuadKey, 38, SpriteKey, 10)]
        [TestCase(SpriteKey, 10, StrKey, 59)]
        [TestCase(QuadKey, 38, StrKey, 59)]
        // (a mesh effect after a mesh effect is not compared: the authored sparkle seeds its random start from the slot generation)
        public void SwitchEffect_RendersLikeAFreshStage_FR11(string first, int firstFrame, string second, int secondFrame)
        {
            var fresh = RenderPixels(second, secondFrame, out int size);
            stage.Dispose(); stage = null;

            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            stage = new EffectPreviewStage(EffectCatalog.Create(index, new AssetDatabaseEffectSource()));
            stage.Distance = 10f;
            var h1 = stage.Play(first, loop: true);
            Assert.That(stage.Runtime.IsActive(h1), Is.True, first);
            stage.Tick(0.01f);
            stage.Runtime.Seek(h1, firstFrame / 60f);
            stage.Tick(0f);
            stage.Render(new Rect(0, 0, 256, 256));
            stage.Runtime.Stop(h1);

            var after = RenderPixels(stage, second, secondFrame);
            int differing = 0;
            for (int i = 0; i < fresh.Length; i++)
            {
                var a = fresh[i]; var b = after[i];
                if (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 12) differing++;
            }
            Assert.That(differing, Is.EqualTo(0), "pixels of " + first + " left on the stage after switching to " + second);
        }

        // stopped and nothing else playing: the stage is the backdrop again
        [TestCase(StrKey, 59)]
        [TestCase(QuadKey, 38)]
        public void StopEffect_LeavesOnlyTheBackdrop_FR6(string key, int frame)
        {
            Assert.That(CountNonBackdrop(key, frame), Is.GreaterThan(100), "the effect draws before the stop");
            stage.Runtime.StopAll();
            var px = RenderPixels(stage, null, 0);
            var bg = px[0];
            int n = 0;
            foreach (var p in px) if (Mathf.Abs(p.r - bg.r) + Mathf.Abs(p.g - bg.g) + Mathf.Abs(p.b - bg.b) > 12) n++;
            Assert.That(n, Is.EqualTo(0), "nothing drawn after StopAll");
        }

        // ---- T16.6: entidades de preview e indicador de tremor, com assets montados no código ----

        const string CodeKey = "texture/effect/_imported/1/0.part";

        sealed class CodeSource : IEffectAssetSource
        {
            public EffectAsset Asset;
            public void Load(EffectAssetRef r, System.Action<EffectAsset> done) => done(Asset);
            public void Release(EffectAssetRef r) { }
        }

        readonly System.Collections.Generic.List<Object> created = new System.Collections.Generic.List<Object>();

        [TearDown]
        public void DestroyCreated()
        {
            stage?.Dispose();     // antes dos assets que o runtime ainda usa
            stage = null;
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        T Track<T>(T o) where T : Object { created.Add(o); return o; }

        EffectHandle PlayCodeAsset(EffectAsset asset, in EffectContext context)
        {
            asset.Path = CodeKey;
            var index = Track(ScriptableObject.CreateInstance<EffectCatalogIndex>());
            index.Keys = new[] { CodeKey };
            index.Assets = new[] { new EffectAssetRef { Guid = "g" } };
            index.SourceMissing = new bool[1];
            stage = new EffectPreviewStage(EffectCatalog.Create(index, new CodeSource { Asset = asset }));
            Assert.That(stage.Catalog.TryResolve(CodeKey, out var entry), Is.True);
            return stage.Runtime.Play(entry, context);
        }

        // Pivô em mundo do primeiro quad: o do vértice é relativo ao objeto da instância.
        Vector3 FirstPivot(EffectHandle h)
        {
            var inst = stage.Runtime.InstanceOf(h);
            Assert.That(inst, Is.Not.Null, "active instance");
            return inst.Position + inst.GetWriter().Vertices[0].Pivot;
        }

        [Test]
        public void AttachedPart_FollowsTheTargetMarker_FR13()
        {
            var size = new EffectAxis
            {
                Start = new EffectRange { Min = 35f, Max = 35f },
                End = new EffectRange { Min = 35f, Max = 35f },
            };
            var asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Kind = EffectKind.Part;
            asset.Row = new EffectRowData { SizeX = size, SizeY = size, TextureCount = 1, AttachedEntity = true };
            asset.Textures = new[] { Track(new Texture2D(2, 2)) };
            asset.TextureNames = new[] { "a" };
            var h = PlayCodeAsset(asset, new EffectContext(EffectEnd.Entity(EffectPreviewStage.TargetId),
                EffectEnd.Entity(EffectPreviewStage.CasterId)));

            Assert.That(stage.TryGetPosition(EffectPreviewStage.CasterId, out var caster), Is.True);
            Assert.That(stage.TryGetPosition(EffectPreviewStage.TargetId, out var target), Is.True);
            Assert.That(stage.TryGetPosition(3u, out _), Is.False, "only the two markers");
            Assert.That(Vector3.Distance(caster, target), Is.EqualTo(5 * EffectPreviewStage.GridCell).Within(1e-4f), "5 cells apart");
            Assert.That(caster.y, Is.EqualTo(0f));
            Assert.That(target.y, Is.EqualTo(0f));

            stage.Tick(0.1f);
            Assert.That(Vector3.Distance(FirstPivot(h), target), Is.LessThan(1e-4f), "on the target");

            var moved = target + new Vector3(1.5f, 0f, 1f);
            stage.MoveEntity(EffectPreviewStage.TargetId, moved);
            stage.Tick(0.1f);
            Assert.That(Vector3.Distance(FirstPivot(h), moved), Is.LessThan(1e-4f), "follows the target");
        }

        [Test]
        public void ShakeIndicator_OnOnlyDuringTheWindow_FR14()
        {
            var asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Kind = EffectKind.Shake;
            asset.Shake = new EffectShakeData { DelayMs = 200f, DurationMs = 300f };
            var h = PlayCodeAsset(asset, new EffectContext(EffectEnd.Entity(EffectPreviewStage.TargetId)));

            Assert.That(stage.IsShaking, Is.False, "at the start");
            stage.Tick(0.1f);
            Assert.That(stage.IsShaking, Is.False, "before the delay");
            stage.Tick(0.2f);
            Assert.That(stage.IsShaking, Is.True, "inside the window");
            stage.Runtime.TimeScale = 0f;
            stage.Tick(0.5f);
            Assert.That(stage.IsShaking, Is.True, "paused inside the window");
            stage.Runtime.TimeScale = 1f;
            stage.Tick(0.3f);
            Assert.That(stage.Runtime.IsActive(h), Is.False);
            Assert.That(stage.IsShaking, Is.False, "after the window");
        }

        // T16.7 (plano 4.12): o runtime do palco vê a câmera da órbita
        [Test]
        public void Tick_RuntimeViewFollowsTheOrbitCamera_FR13()
        {
            var asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Kind = EffectKind.Shake;
            asset.Shake = new EffectShakeData { DelayMs = 0f, DurationMs = 100f };
            PlayCodeAsset(asset, new EffectContext(EffectEnd.Entity(EffectPreviewStage.TargetId)));

            stage.Yaw = 90f;
            stage.Tick(0f);
            var view = stage.Runtime.View;
            Assert.That(view.YawDegrees, Is.EqualTo(90f).Within(1e-3f));
            Assert.That(Vector3.Distance(view.Right, stage.CameraRotation * Vector3.right), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(view.Up, stage.CameraRotation * Vector3.up), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(view.Forward, stage.CameraRotation * Vector3.forward), Is.LessThan(1e-4f));
        }

        // renders the stage after (optionally) playing key at frame; null key renders as is
        Color32[] RenderPixels(EffectPreviewStage s, string key, int frame)
        {
            if (key != null)
            {
                var handle = s.Play(key, loop: true);
                Assert.That(s.Runtime.IsActive(handle), Is.True, key);
                s.Tick(0.01f);
                s.Runtime.Seek(handle, frame / 60f);
                s.Tick(0f);
            }
            var window = s.Render(new Rect(0, 0, 256, 256));
            var rt = RenderTexture.GetTemporary(window.width, window.height, 0, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(window.width, window.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(window, rt);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, window.width, window.height), 0, 0);
                tex.Apply(false);
                return tex.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
            }
        }

        Color32[] RenderPixels(string key, int frame, out int size)
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            stage = new EffectPreviewStage(EffectCatalog.Create(index, new AssetDatabaseEffectSource()));
            stage.Distance = 10f;
            var handle = stage.Play(key, loop: true);
            Assert.That(stage.Runtime.IsActive(handle), Is.True, key);
            stage.Tick(0.01f);
            stage.Runtime.Seek(handle, frame / 60f);
            stage.Tick(0f);
            var window = stage.Render(new Rect(0, 0, 256, 256));
            size = window.width;
            var rt = RenderTexture.GetTemporary(window.width, window.height, 0, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(window.width, window.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(window, rt);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, window.width, window.height), 0, 0);
                tex.Apply(false);
                return tex.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
            }
        }

        int CountNonBackdrop(string key, int frame)
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            Assert.That(index, Is.Not.Null);
            stage = new EffectPreviewStage(EffectCatalog.Create(index, new AssetDatabaseEffectSource()));
            stage.Distance = 10f;
            var handle = stage.Play(key, loop: true);
            Assert.That(stage.Runtime.IsActive(handle), Is.True, key);
            stage.Tick(0.01f);
            stage.Runtime.Seek(handle, frame / 60f);
            stage.Tick(0f);
            var window = stage.Render(new Rect(0, 0, 256, 256));
            var rt = RenderTexture.GetTemporary(window.width, window.height, 0, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(window.width, window.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(window, rt);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, window.width, window.height), 0, 0);
                tex.Apply(false);
                var px = tex.GetPixels32();
                var bg = px[0];
                int n = 0;
                foreach (var p in px) if (Mathf.Abs(p.r - bg.r) + Mathf.Abs(p.g - bg.g) + Mathf.Abs(p.b - bg.b) > 30) n++;
                Debug.Log("[T8.8] non-backdrop pixels " + n + " of " + px.Length + " (" + key + " f" + frame + ")");
                return n;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
