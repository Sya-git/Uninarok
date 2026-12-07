using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Uninarok.Effects.PlayTests
{
    // SPEC-0012 FR-12, FR-13, FR-9 (plano 4.13): o EffectRowPart desenha as linhas `part` e `ring`. Assets montados no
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
            Assert.AreEqual(1f, w.Vertices[3].Uv.y, "v 1 at the bottom");
            Assert.AreEqual(0f, w.Vertices[0].Uv.y, "v 0 at the top");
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
