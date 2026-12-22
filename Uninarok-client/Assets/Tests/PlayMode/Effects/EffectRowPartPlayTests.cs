using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Catalog;
using Uninarok.Sprites;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Uninarok.Effects.PlayTests
{
    // SPEC-0012 FR-12, FR-13, FR-9 (plano 4.13): o EffectRowPart desenha as linhas `part`, `ring` e `spr`. Assets montados no
    // código, entidades de teste, e o runtime avançado à mão: nada depende do tempo dos frames.
    public class EffectRowPartPlayTests
    {
        const uint Target = 1, Caster = 2;
        const string Key = "texture/effect/_imported/1/0.part";

        sealed class Source : IEffectAssetSource
        {
            public EffectAsset Asset;
            public void Load(EffectAssetRef r, Action<EffectAsset> done) => done(Asset);
            public void Release(EffectAssetRef r) { }
        }

        sealed class Entities : IEffectEntities
        {
            public readonly Dictionary<uint, Vector3> At = new Dictionary<uint, Vector3>();
            public bool TryGetPosition(uint id, out Vector3 feet) => At.TryGetValue(id, out feet);
        }

        readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        Entities entities;
        EffectAsset asset;
        EffectRowData row;
        GameObject root;
        EffectRuntime runtime;
        SpriteCatalog spriteCatalog;

        T Track<T>(T o) where T : UnityEngine.Object
        {
            created.Add(o);
            return o;
        }

        [SetUp]
        public void SetUp()
        {
            var settings = Track(ScriptableObject.CreateInstance<EffectSettings>());
            settings.Shader = Shader.Find("Uninarok/RoEffect");

            // 1 s, 35 x 35 pixels (uma célula), parada na âncora.
            row = new EffectRowData { SizeX = Fixed(35f), SizeY = Fixed(35f), TextureCount = 1 };
            asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Path = Key;
            asset.Kind = EffectKind.Part;
            asset.Row = row;
            asset.Textures = new[] { Track(new Texture2D(2, 2)), Track(new Texture2D(2, 2)), Track(new Texture2D(2, 2)) };
            asset.TextureNames = new[] { "a", "b", "c" };

            var index = Track(ScriptableObject.CreateInstance<EffectCatalogIndex>());
            index.Keys = new[] { Key };
            index.Assets = new[] { new EffectAssetRef { Guid = "g" } };
            index.SourceMissing = new bool[1];

            entities = new Entities();
            entities.At[Target] = new Vector3(10f, 0f, 10f);
            entities.At[Caster] = new Vector3(0f, 0f, 10f);

            root = new GameObject("EffectRowPartPlayTestsRoot");
            runtime = new EffectRuntime(EffectCatalog.Create(index, new Source { Asset = asset }), settings, root.transform, 4)
            {
                Entities = entities,
            };
        }

        [TearDown]
        public void TearDown()
        {
            runtime.Dispose();
            spriteCatalog?.Release();
            spriteCatalog = null;
            UnityEngine.Object.DestroyImmediate(root);
            foreach (var o in created)
                if (o != null) UnityEngine.Object.DestroyImmediate(o);
            created.Clear();
        }

        static EffectAxis Fixed(float v) => Axis(v, v);

        static EffectAxis Axis(float start, float end) => new EffectAxis
        {
            Start = new EffectRange { Min = start, Max = start },
            End = new EffectRange { Min = end, Max = end },
        };

        EffectHandle Play(bool loop = false) => runtime.Play(new EffectRef(0),
            new EffectContext(EffectEnd.Entity(Target), EffectEnd.Entity(Caster), 1, 7u), loop);

        EffectMeshWriter Writer(EffectHandle h) => runtime.InstanceOf(h).GetWriter();

        // Índices dos quads desenhados (o primeiro vértice de um quad oculto é zero).
        static List<int> Drawn(EffectMeshWriter w)
        {
            var drawn = new List<int>();
            for (int q = 0; q < w.VertexCount / 4; q++)
                if (!w.Vertices[q * 4].Equals(default(EffectVertex))) drawn.Add(q);
            return drawn;
        }

        // Pivô em mundo de um quad: o do vértice é relativo ao objeto da instância.
        Vector3 Pivot(EffectHandle h, int quad) => runtime.InstanceOf(h).Position + Writer(h).Vertices[quad * 4].Pivot;

        static void AssertNear(Vector3 expected, Vector3 actual, string message = null)
            => Assert.That(Vector3.Distance(expected, actual), NUnit.Framework.Is.LessThan(1e-4f),
                $"{message}: expected {expected:F4}, was {actual:F4}");

        [TestCase(true)]
        [TestCase(false)]
        public void Copy_FollowsTheEntityOnlyWithAttachedEntity(bool attached)
        {
            row.AttachedEntity = attached;
            var born = entities.At[Target];
            var h = Play();
            entities.At[Target] = born + new Vector3(3f, 0f, 0f);      // andou antes do primeiro desenho
            runtime.Tick(0.1f);

            Assert.AreEqual(1, Drawn(Writer(h)).Count);
            AssertNear(attached ? entities.At[Target] : born, Pivot(h, 0));

            entities.At[Target] = born + new Vector3(6f, 0f, 0f);
            runtime.Tick(0.1f);
            AssertNear(attached ? entities.At[Target] : born, Pivot(h, 0), "second tick");
        }

        [Test]
        public void LaterCopy_CapturesTheAnchorWhenItIsBorn()
        {
            row.Duplicate = 2;
            row.TimeBetweenDupli = 500f;
            var first = entities.At[Target];
            var h = Play();
            runtime.Tick(0.1f);
            var second = entities.At[Target] = first + new Vector3(2f, 0f, 0f);
            runtime.Tick(0.5f);
            entities.At[Target] = first + new Vector3(9f, 0f, 0f);
            runtime.Tick(0.1f);

            var drawn = Drawn(Writer(h));
            Assert.AreEqual(2, drawn.Count);
            AssertNear(first, Pivot(h, drawn[0]), "copy 0");
            AssertNear(second, Pivot(h, drawn[1]), "copy 1");
        }

        [Test]
        public void Trajectory_CapturesBothEndsAtBirth()
        {
            row.Trajectory = EffectTrajectory.ToSrc;       // do conjurador à âncora
            row.AttachedEntity = true;                     // não vale para um trajeto
            Vector3 start = entities.At[Caster], end = entities.At[Target];
            var h = Play();
            entities.At[Caster] = start + new Vector3(0f, 0f, 5f);
            entities.At[Target] = end + new Vector3(0f, 0f, -5f);
            runtime.Tick(0.5f);

            AssertNear(Vector3.Lerp(start, end, 0.5f), Pivot(h, 0));
        }

        [Test]
        public void Duplicate8_DrawsEightQuads_AtItsIntervals()
        {
            row.Duplicate = 8;
            row.TimeBetweenDupli = 100f;
            row.Duration = new EffectRange { Min = 2000f, Max = 2000f };
            var h = Play();

            runtime.Tick(0.25f);
            Assert.AreEqual(3, Drawn(Writer(h)).Count, "copies born by 0.25 s");
            runtime.Tick(0.5f);
            Assert.AreEqual(8, Drawn(Writer(h)).Count);
        }

        [Test]
        public void FileList_SwapsTheTexture()
        {
            row.FirstTexture = 1;
            row.TextureCount = 2;
            row.FrameDelay = 100f;
            var h = Play();
            var materials = runtime.InstanceOf(h).Object.GetComponent<MeshRenderer>();

            runtime.Tick(0.05f);
            var drawn = Drawn(Writer(h));
            Assert.AreEqual(1, drawn.Count);
            Assert.AreSame(asset.Textures[1], materials.sharedMaterials[drawn[0] / (Writer(h).VertexCount / 4 / 2)].mainTexture);

            runtime.Tick(0.1f);
            drawn = Drawn(Writer(h));
            Assert.AreEqual(1, drawn.Count);
            Assert.AreSame(asset.Textures[2], materials.sharedMaterials[drawn[0] / (Writer(h).VertexCount / 4 / 2)].mainTexture);
        }

        [Test]
        public void OneShot_EndsAtTheSamplerLength()
        {
            row.Duplicate = 3;
            row.TimeBetweenDupli = 200f;
            row.DelayStart = 100f;
            var h = Play();                                // 0,1 + 2 × 0,2 + 1 = 1,5 s

            Assert.AreEqual(1.5f, runtime.InstanceOf(h).Length, 1e-5f);
            runtime.Tick(1.45f);
            Assert.IsTrue(runtime.IsActive(h));
            Assert.AreEqual(1, Drawn(Writer(h)).Count, "only the last copy is left");
            runtime.Tick(0.1f);
            Assert.IsFalse(runtime.IsActive(h));
        }

        [Test]
        public void Repeat_WaitsRepeatDelayAndDelayLate_AndSkipsDelayStart()
        {
            row.Repeat = true;
            row.DelayStart = 500f;
            row.RepeatDelay = 200f;
            row.DelayLate = 100f;
            var h = Play();                                // vivo em [0,5; 1,5], de novo em [1,8; 2,8]

            runtime.Tick(0.4f);
            Assert.AreEqual(0, Drawn(Writer(h)).Count, "delayStart");
            runtime.Tick(0.2f);
            Assert.AreEqual(1, Drawn(Writer(h)).Count, "first cycle at 0.6 s");
            runtime.Tick(1f);
            Assert.AreEqual(0, Drawn(Writer(h)).Count, "waiting at 1.6 s");
            runtime.Tick(0.3f);
            Assert.AreEqual(1, Drawn(Writer(h)).Count, "second cycle at 1.9 s");
            Assert.IsTrue(runtime.IsActive(h));
        }

        [Test]
        public void NegativeRepeatDelay_OverlapsTwoCycles()
        {
            row.Repeat = true;
            row.RepeatDelay = -500f;
            var h = Play();                                // um ciclo novo a cada 0,5 s, cada cópia vive 1 s

            runtime.Tick(0.25f);
            Assert.AreEqual(1, Drawn(Writer(h)).Count);
            runtime.Tick(0.5f);
            Assert.AreEqual(2, Drawn(Writer(h)).Count);
        }

        [Test]
        public void Ring_DrawsItsShownSides_AndTheCameraYawTurnsItsOffset()
        {
            asset.Kind = EffectKind.Ring;
            row.TotalSides = 8;
            row.ShownSides = 6;
            row.RingOffset = new Vector3(0f, 2f, 0f);      // duas células ao longo de z
            row.RotateWithCamera = true;
            row.TopSize = row.BottomSize = 0f;             // todos os cantos caem no eixo do cilindro
            runtime.View = new EffectView { Right = Vector3.back, Up = Vector3.up, Forward = Vector3.right, YawDegrees = 90f };
            var h = Play();
            runtime.Tick(0.1f);

            var w = Writer(h);
            Assert.AreEqual(6, Drawn(w).Count);
            AssertNear(new Vector3(2f * EffectUnits.GatCell, 0f, 0f), w.Vertices[3].Position, "bottom corner, object space");
            Assert.AreEqual(0f, w.Vertices[3].Uv.y, "bottom v: base da imagem");
            Assert.AreEqual(1f, w.Vertices[0].Uv.y, "top v: topo da imagem");
            Assert.AreEqual(1f, w.Vertices[5 * 4 + 1].Uv.x, 1e-5f, "u spans the shown sides");
        }

        [Test]
        public void Stop_ClearsTheMesh()
        {
            row.Duplicate = 4;
            row.TimeBetweenDupli = 100f;
            var h = Play();
            runtime.Tick(0.5f);
            var w = Writer(h);
            Assert.AreEqual(4, Drawn(w).Count);
            var instance = runtime.InstanceOf(h).Object;

            runtime.Stop(h);

            Assert.IsFalse(runtime.IsActive(h));
            Assert.AreEqual(0, Drawn(w).Count);
            Assert.IsFalse(instance.activeSelf);
        }

        // Uma linha `spr` sobre uma animação de teste: duas folhas, quadro 0 com duas camadas e quadro 1 com uma, 100 ms cada.
        SpriteAnimation UseSpr()
        {
            var animation = Track(ScriptableObject.CreateInstance<SpriteAnimation>());
            var sheets = new[] { Track(new Texture2D(4, 4)), Track(new Texture2D(4, 4)) };
            animation.Sprites = new[]
            {
                Track(Sprite.Create(sheets[0], new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 1f)),
                Track(Sprite.Create(sheets[1], new Rect(2f, 2f, 2f, 2f), new Vector2(0.5f, 0.5f), 1f)),
            };
            animation.FileActionCount = 1;
            animation.ActionMap = new short[] { 0 };
            animation.Actions = new[] { new SpriteAnimation.ActionData { FirstFrame = 0, FrameCount = 2, FrameMs = 100f } };
            animation.Frames = new[]
            {
                new SpriteAnimation.FrameData { FirstLayer = 0, LayerCount = 2, EventId = -1 },
                new SpriteAnimation.FrameData { FirstLayer = 2, LayerCount = 1, EventId = -1 },
            };
            var white = new Color32(255, 255, 255, 255);
            animation.Layers = new[]
            {
                new SpriteAnimation.LayerData { Slot = 0, OffsetX = 10, OffsetY = 4, ScaleX = 1f, ScaleY = 1f, Tint = white },
                new SpriteAnimation.LayerData { Slot = 1, Mirror = true, ScaleX = 1f, ScaleY = 1f, Tint = white },
                new SpriteAnimation.LayerData { Slot = 0, ScaleX = 1f, ScaleY = 1f, Tint = white },
            };
            animation.MaxLayers = 2;
            runtime.SpriteAnimations.Resolver = name => name == "test" ? animation : null;

            asset.Kind = EffectKind.Spr;
            row.IsSpr = true;
            row.SpriteName = "test";
            return animation;
        }

        [Test]
        public void Spr_DrawsEachLayerOnItsAtlasPage()
        {
            var animation = UseSpr();
            row.Scale = 0.5f;
            row.YOffset = -35f;                            // uma célula para cima (o `head` já vem somado aqui)
            row.Head = true;
            var h = Play();
            runtime.Tick(0.05f);

            var w = Writer(h);
            var drawn = Drawn(w);
            CollectionAssert.AreEqual(new[] { 0, 2 }, drawn, "one quad on each page");
            var materials = runtime.InstanceOf(h).Object.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.AreSame(animation.Sprites[0].texture, materials[0].mainTexture);
            Assert.AreSame(animation.Sprites[1].texture, materials[1].mainTexture);
            AssertNear(entities.At[Target] + Vector3.up * EffectUnits.GatCell, Pivot(h, 0));
            AssertNear(new Vector3(4.5f, -1.5f, 0f), w.Vertices[0].Position, "offset and scale, top left");
            AssertNear(new Vector3(0.5f, 0.5f, 0f), w.Vertices[drawn[1] * 4].Position, "mirrored, top left");
            Assert.AreEqual(new Vector2(0f, 0.5f), w.Vertices[0].Uv);
            Assert.AreEqual(new Vector2(0.5f, 1f), w.Vertices[drawn[1] * 4].Uv);

            runtime.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { 0 }, Drawn(w), "second frame");
            runtime.Tick(0.1f);
            Assert.IsFalse(runtime.IsActive(h), "two frames of 100 ms");
        }

        [Test]
        public void Spr_RepeatWithDuration_EndsAtTheDuration_AndWithoutIt_Loops()
        {
            UseSpr();
            row.Repeat = true;
            row.HasDuration = true;
            row.Duration = new EffectRange { Min = 500f, Max = 500f };
            var timed = Play();
            row.HasDuration = false;
            var endless = Play();

            runtime.Tick(0.45f);
            Assert.IsTrue(runtime.IsActive(timed));
            runtime.Tick(0.1f);
            Assert.IsFalse(runtime.IsActive(timed));
            Assert.IsTrue(runtime.IsActive(endless));
            Assert.AreEqual(1, Drawn(Writer(endless)).Count, "0.55 s into a 0.2 s cycle: second frame");
        }

        [Test]
        public void PartWithSprite_SizeIsAFactorOfTheNaturalSize()
        {
            UseSpr();
            asset.Kind = EffectKind.Part;
            row.IsSpr = false;
            row.FirstFrame = 1;                            // parado no quadro 1 sem playSprite
            row.SizeX = Fixed(200f);
            row.SizeY = Fixed(50f);
            var h = Play();
            runtime.Tick(0.5f);

            var w = Writer(h);
            Assert.AreEqual(1, Drawn(w).Count);
            AssertNear(new Vector3(-2f, 0.5f, 0f), w.Vertices[0].Position);
            Assert.AreEqual(1f, runtime.InstanceOf(h).Length, 1e-5f, "the life is the part's");
        }

        [Test]
        public void Spr_WithoutItsSprite_PlaysThePlaceholderWithOneWarning()
        {
            UseSpr();
            row.SpriteName = "missing";
            var warnings = new List<string>();
            runtime.Warned += (key, message) => warnings.Add(message);
            var h = Play();
            Play();

            Assert.IsInstanceOf<PlaceholderPart>(runtime.InstanceOf(h).Part);
            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("missing", warnings[0]);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Spr_Restart_ReplacesTheEarlierPlayOnTheSameAnchor(bool restart)
        {
            UseSpr();
            row.Restart = restart;
            var first = Play();
            var elsewhere = runtime.Play(new EffectRef(0), new EffectContext(EffectEnd.Entity(Caster)));
            var second = Play();

            Assert.AreEqual(!restart, runtime.IsActive(first));
            Assert.IsTrue(runtime.IsActive(elsewhere), "another anchor");
            Assert.IsTrue(runtime.IsActive(second));
        }

        [UnityTest]
        [Category("NeedsData")]
        public IEnumerator Spr_ImportedSprite_DrawsTheQuadsOfItsFrame()
        {
            const string Name = "05vallentine";            // quadros de 4 e 5 camadas, 100 ms cada
            if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Effects)) == null)
                Assert.Ignore("NeedsData: the effect sprite catalog is not imported (SPEC-0008)");
            var load = SpriteCatalog.LoadAsync(SpriteCatalogCategory.Effects);
            yield return load;
            if (load.Status != AsyncOperationStatus.Succeeded)
                Assert.Ignore("NeedsData: the effect sprite catalog did not load through Addressables");
            spriteCatalog = load.Result;
            if (!spriteCatalog.TryGetEffect(Name, out var reference) || !reference.HasAnimation)
                Assert.Ignore("NeedsData: '" + Name + "' is not in the effect sprite catalog");
            runtime.SpriteCatalog = spriteCatalog;

            asset.Kind = EffectKind.Spr;
            row.IsSpr = true;
            row.SpriteName = Name;
            var h = Play();
            Assert.IsTrue(runtime.SpriteAnimations.TryGet(Name, out var animation, out var problem), problem);
            var action = animation.Actions[animation.ActionMap[0]];

            float age = 0f;
            var counts = new HashSet<int>();
            for (int frame = 0; frame < action.FrameCount; frame++)
            {
                float at = (frame + 0.5f) * action.FrameMs / 1000f;
                runtime.Tick(at - age);
                age = at;

                var data = animation.Frames[action.FirstFrame + frame];
                int expected = 0;
                for (int i = 0; i < data.LayerCount; i++)
                {
                    int slot = animation.Layers[data.FirstLayer + i].Slot;
                    if (slot >= 0 && animation.Sprites[slot] != null) expected++;
                }
                Assert.AreEqual(expected, Drawn(Writer(h)).Count, "frame " + frame);
                counts.Add(expected);
            }
            Assert.Greater(counts.Count, 1, "the sprite changes its layer count");
        }

        // FR-12, FR-13 (plano D54): um ACT estático só tem o sprite parado no catálogo.
        [UnityTest]
        [Category("NeedsData")]
        public IEnumerator Part_ImportedStillSprite_DrawsOneQuadWithItsTexture()
        {
            const string Name = "particle4";
            if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Effects)) == null)
                Assert.Ignore("NeedsData: the effect sprite catalog is not imported (SPEC-0008)");
            var load = SpriteCatalog.LoadAsync(SpriteCatalogCategory.Effects);
            yield return load;
            if (load.Status != AsyncOperationStatus.Succeeded)
                Assert.Ignore("NeedsData: the effect sprite catalog did not load through Addressables");
            spriteCatalog = load.Result;
            if (!spriteCatalog.TryGetEffect(Name, out var reference))
                Assert.Ignore("NeedsData: '" + Name + "' is not in the effect sprite catalog");
            Assert.IsTrue(reference.HasStill && !reference.HasAnimation, "a still sprite");
            runtime.SpriteCatalog = spriteCatalog;

            row.SpriteName = Name;
            row.SizeX = row.SizeY = Fixed(100f);
            var h = Play();
            runtime.Tick(0.1f);

            Assert.IsTrue(runtime.SpriteAnimations.TryGet(Name, out var animation, out var problem), problem);
            var sprite = animation.Sprites[0];
            Assert.AreEqual(1, Drawn(Writer(h)).Count);
            var materials = runtime.InstanceOf(h).Object.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.AreSame(sprite.texture, materials[0].mainTexture);
            // O quad tem o tamanho natural do sprite em torno do pivô dele.
            var corner = Writer(h).Vertices[0].Position;
            Assert.That(corner.x, NUnit.Framework.Is.EqualTo(-sprite.pivot.x / sprite.pixelsPerUnit).Within(1e-4f));
            Assert.That(corner.y, NUnit.Framework.Is.EqualTo((sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit).Within(1e-4f));

            Assert.That(() => runtime.Tick(0.1f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Spr_Tick_DoesNotAllocate()
        {
            UseSpr();
            row.Duplicate = 4;
            row.TimeBetweenDupli = 50f;
            row.Repeat = true;
            Play();
            runtime.Tick(0.1f);

            Assert.That(() => runtime.Tick(0.1f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            row.Duplicate = 4;
            row.TimeBetweenDupli = 100f;
            row.Repeat = true;
            Play();
            runtime.Tick(0.3f);

            Assert.That(() => runtime.Tick(0.3f), Is.Not.AllocatingGCMemory());
        }
    }
}
