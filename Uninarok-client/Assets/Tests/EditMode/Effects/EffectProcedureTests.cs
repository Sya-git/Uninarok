using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Sprites;
using UnityEditor;
using UnityEngine;

namespace Uninarok.Effects.Tests
{
    /// <summary>
    /// Os procedurais por família com molduras montadas em código (SPEC-0012 FR-13, FR-10; plano 4.14, 6, D52, D53). Os quads
    /// são lidos da malha e identificados pela textura do material da submalha: nada depende da ordem de lotes ou de quads.
    /// A matriz mundo → objeto é a identidade. Valores das famílias vêm da referência; 1 unidade RO = 0,1 unidade Unity.
    /// </summary>
    public class EffectProcedureTests
    {
        const string SettingsPath = "Assets/Settings/Effects/EffectSettings.asset";
        const float Ro = 0.1f;
        const uint Seed = 1234u;

        struct Quad
        {
            public Vector2 Uv0, Uv1;                       // das pontas P0 e P1
            public Texture Texture;
            public Vector3 P0, P1, P2, P3, Pivot;
            public Color32 Color;
            public Vector3 Center => (P0 + P1 + P2 + P3) * 0.25f;
        }

        GameObject go;
        EffectMeshWriter writer;
        EffectSettings settings;
        EffectMaterials materials;
        EffectSpriteAnimations sprites;
        Texture2D spritePage, angelPage, arrowPage;
        readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        // a moldura corrente: cada teste ajusta o que precisa
        EffectAsset asset;
        IEffectProcedure procedure;
        int hits;
        float lengthSeconds;
        Vector3 anchorNow, anchorBirth, otherNow, otherBirth;
        Vector2 anchorFacing;
        float yaw;

        [SetUp]
        public void SetUp()
        {
            go = Track(new GameObject("EffectProcedureTests") { hideFlags = HideFlags.HideAndDontSave });
            writer = new EffectMeshWriter(go.AddComponent<MeshFilter>(), go.AddComponent<MeshRenderer>());
            settings = Track(ScriptableObject.CreateInstance<EffectSettings>());
            var real = AssetDatabase.LoadAssetAtPath<EffectSettings>(SettingsPath);
            settings.Shader = real.Shader;
            settings.PlaceholderTexture = real.PlaceholderTexture;
            materials = new EffectMaterials(settings);

            spritePage = Track(new Texture2D(4, 4));
            var animation = Track(ScriptableObject.CreateInstance<SpriteAnimation>());
            animation.Sprites = new[]
            {
                Track(Sprite.Create(spritePage, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect)),
            };
            animation.PixelsPerUnit = 4f;
            animation.FileActionCount = 1;
            animation.ActionMap = new short[] { 0 };
            animation.Actions = new[] { new SpriteAnimation.ActionData { FirstFrame = 0, FrameCount = 1, FrameMs = 100f } };
            animation.Frames = new[] { new SpriteAnimation.FrameData { FirstLayer = 0, LayerCount = 1, EventId = -1 } };
            animation.Layers = new[]
            {
                new SpriteAnimation.LayerData { Slot = 0, ScaleX = 1f, ScaleY = 1f, Tint = new Color32(255, 255, 255, 255) },
            };
            animation.MaxLayers = 1;
            // "angel": três quadros de larguras 1, 2 e 3 pixels (4 por unidade) numa página própria, para ver o quadro desenhado.
            angelPage = Track(new Texture2D(8, 4));
            var angel = Track(ScriptableObject.CreateInstance<SpriteAnimation>());
            angel.Sprites = new Sprite[3];
            angel.Frames = new SpriteAnimation.FrameData[3];
            angel.Layers = new SpriteAnimation.LayerData[3];
            for (int i = 0; i < 3; i++)
            {
                angel.Sprites[i] = Track(Sprite.Create(angelPage, new Rect(0f, 0f, i + 1, 4f), new Vector2(0.5f, 0.5f), 4f, 0,
                    SpriteMeshType.FullRect));
                angel.Frames[i] = new SpriteAnimation.FrameData { FirstLayer = i, LayerCount = 1, EventId = -1 };
                angel.Layers[i] = new SpriteAnimation.LayerData { Slot = (short)i, ScaleX = 1f, ScaleY = 1f, Tint = new Color32(255, 255, 255, 255) };
            }
            angel.PixelsPerUnit = 4f;
            angel.FileActionCount = 1;
            angel.ActionMap = new short[] { 0 };
            angel.Actions = new[] { new SpriteAnimation.ActionData { FirstFrame = 0, FrameCount = 3, FrameMs = 100f } };
            angel.MaxLayers = 1;
            // "arrow": oito ações de um quadro, a ação a com a + 1 pixels de largura (ver a ação desenhada pela largura).
            arrowPage = Track(new Texture2D(8, 4));
            var arrow = Track(ScriptableObject.CreateInstance<SpriteAnimation>());
            arrow.Sprites = new Sprite[8];
            arrow.Frames = new SpriteAnimation.FrameData[8];
            arrow.Layers = new SpriteAnimation.LayerData[8];
            arrow.Actions = new SpriteAnimation.ActionData[8];
            arrow.ActionMap = new short[8];
            for (int i = 0; i < 8; i++)
            {
                arrow.Sprites[i] = Track(Sprite.Create(arrowPage, new Rect(0f, 0f, i + 1, 4f), new Vector2(0.5f, 0.5f), 4f, 0,
                    SpriteMeshType.FullRect));
                arrow.Frames[i] = new SpriteAnimation.FrameData { FirstLayer = i, LayerCount = 1, EventId = -1 };
                arrow.Layers[i] = new SpriteAnimation.LayerData { Slot = (short)i, ScaleX = 1f, ScaleY = 1f, Tint = new Color32(255, 255, 255, 255) };
                arrow.Actions[i] = new SpriteAnimation.ActionData { FirstFrame = i, FrameCount = 1, FrameMs = 100f };
                arrow.ActionMap[i] = (short)i;
            }
            arrow.PixelsPerUnit = 4f;
            arrow.FileActionCount = 8;
            arrow.MaxLayers = 1;
            sprites = new EffectSpriteAnimations
            {
                Resolver = name => name == "fireball" || name == "particle4" || name == "particle1" ? animation
                    : name == "angel" ? angel : name == "arrow" ? arrow : null,
            };

            anchorNow = anchorBirth = otherNow = otherBirth = Vector3.zero;
            anchorFacing = Vector2.zero;
            yaw = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            writer.Dispose();
            materials.Dispose();
            sprites.Clear();
            for (int i = created.Count - 1; i >= 0; i--)
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            created.Clear();
        }

        T Track<T>(T o) where T : UnityEngine.Object
        {
            created.Add(o);
            return o;
        }

        // ---- montagem ----

        void Bind(IEffectProcedure p, string name, EffectProcedureParams parameters, byte dst, int textureCount, int hitCount)
        {
            asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Kind = EffectKind.Procedural;
            asset.Authored = new AuthoredData { Procedure = name, Params = parameters, SrcBlend = 5, DstBlend = dst };
            asset.Textures = new Texture2D[textureCount];
            for (int i = 0; i < textureCount; i++) asset.Textures[i] = Track(new Texture2D(2, 2));
            procedure = p;
            hits = hitCount;

            writer.BeginLayout();
            var layout = new EffectLayoutBuilder(writer, materials, asset, sprites);
            Assert.IsTrue(p.Layout(asset, hitCount, ref layout, out lengthSeconds, out string problem), problem);
            Assert.IsTrue(writer.EndLayout(new Bounds(Vector3.zero, Vector3.one)));
        }

        EffectProcedureFrame Frame(int tick, int cycle = 0)
        {
            var rotation = Quaternion.Euler(45f, yaw, 0f);
            var view = new EffectView
            {
                Right = rotation * Vector3.right, Up = rotation * Vector3.up, Forward = rotation * Vector3.forward, YawDegrees = yaw,
            };
            return new EffectProcedureFrame(asset, asset.Authored.Params, (tick + 0.5f) * settings.ProcedureTickSeconds, lengthSeconds,
                cycle, hits, tick, Seed, anchorNow, anchorBirth, otherNow, otherBirth, false, false, view, settings, anchorFacing);
        }

        void Write(in EffectProcedureFrame frame)
        {
            var draw = new EffectDrawSpan(writer, Matrix4x4.identity);
            procedure.Write(frame, ref draw);
            draw.End();
            writer.Upload();
        }

        /// <summary>Os quads visíveis do tick (os ocultos têm área zero).</summary>
        List<Quad> Draw(int tick, int cycle = 0)
        {
            Write(Frame(tick, cycle));
            var result = new List<Quad>();
            var shared = go.GetComponent<MeshRenderer>().sharedMaterials;
            var vertices = writer.Vertices;
            for (int s = 0; s < writer.SubMeshCount; s++)
            {
                var sub = writer.Mesh.GetSubMesh(s);
                var texture = shared[s].GetTexture("_BaseMap");
                for (int v = sub.firstVertex; v < sub.firstVertex + sub.vertexCount; v += 4)
                {
                    var q = new Quad
                    {
                        Texture = texture,
                        P0 = vertices[v].Position, P1 = vertices[v + 1].Position,
                        P2 = vertices[v + 2].Position, P3 = vertices[v + 3].Position,
                        Pivot = vertices[v].Pivot, Color = vertices[v].Color,
                        Uv0 = vertices[v].Uv, Uv1 = vertices[v + 1].Uv,
                    };
                    if (q.Color.a == 0 || (q.P0 == q.P1 && q.P1 == q.P2 && q.P2 == q.P3)) continue;
                    result.Add(q);
                }
            }
            return result;
        }

        static List<Quad> With(List<Quad> quads, Texture texture) => quads.FindAll(q => q.Texture == texture);

        static Vector3[] Corners(in Quad q) => new[] { q.P0, q.P1, q.P2, q.P3 };

        EffectVertex[] Snapshot()
        {
            var copy = new EffectVertex[writer.VertexCount];
            for (int i = 0; i < copy.Length; i++) copy[i] = writer.Vertices[i];
            return copy;
        }

        void AssertSameFrameWritesTheSame(int tick)
        {
            Assert.IsNotEmpty(Draw(tick));
            var first = Snapshot();
            Draw(tick + 7);
            Draw(tick);
            CollectionAssert.AreEqual(first, Snapshot());
        }

        void AssertWriteAllocatesNothing(int tick)
        {
            var frame = Frame(tick);
            Write(frame);
            Assert.That(() => System.GC.KeepAlive(new byte[64]), UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()); // controle: a medição enxerga uma alocação
            Assert.That(() =>
            {
                for (int i = 0; i < 100; i++) Write(frame);
            }, new NUnit.Framework.Constraints.NotConstraint(UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()), "B em 100 escritas (FR-9)");
        }

        static void AssertNear(Vector3 expected, Vector3 actual, float tolerance, string message)
            => Assert.LessOrEqual(Vector3.Distance(expected, actual), tolerance, message + ": " + expected + " x " + actual);

        // ---- projectile (Fire Ball, 24) ----

        const float Distance = 4.5f;                                  // 9 células
        static readonly int[] Launches = { 20, 24, 28, 32 };
        static readonly byte[] LookAlphas = { 254, 180, 130, 80 };

        void BindProjectile(float headingDegrees, float nearCells = 0f, bool hitOnArrival = false)
        {
            otherBirth = new Vector3(1f, 2f, 1f);
            float rad = headingDegrees * Mathf.Deg2Rad;               // rumo de bússola: 0 = +z, 90 = +x
            anchorBirth = otherBirth + new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * Distance;
            anchorNow = anchorBirth + new Vector3(3f, 0f, -2f);       // as pontas de agora não contam
            otherNow = otherBirth + new Vector3(-2f, 0f, 3f);
            var looks = new Color[4];
            for (int i = 0; i < looks.Length; i++)
                looks[i] = i == 0 ? new Color32(255, 255, 255, LookAlphas[i]) : new Color32(246, 199, 76, LookAlphas[i]);
            Bind(new ProjectileProcedure(), "projectile", new ProjectileParams
            {
                SpriteName = "fireball", Action = 0, LaunchTicks = (int[])Launches.Clone(), FlightTicks = 20, RiseCells = 3f,
                Scale = 1.3f, Looks = looks, NearCells = nearCells, TurnToBearing = true, HitOnArrival = hitOnArrival,
            }, 6, 0, 1);
        }

        static List<Quad> Ball(List<Quad> quads, int index) => quads.FindAll(q => Mathf.Abs(q.Color.a - LookAlphas[index]) <= 1);

        [Test]
        public void Projectile_LeavesOtherBirthAndReachesAnchorBirth_FR13()
        {
            BindProjectile(37.5f);
            var rise = new Vector3(0f, 3f * EffectUnits.GatCell, 0f);
            float skew = 2f * Distance * Mathf.Sin(1f * Mathf.Deg2Rad) + 1e-3f;      // até 2° de desvio do rumo (D53)

            Assert.IsEmpty(Draw(19));
            var start = Draw(20);
            Assert.AreEqual(1, start.Count);
            AssertNear(otherBirth + rise, start[0].Pivot, 1e-3f, "sai de OtherBirth");
            AssertNear(Vector3.Lerp(otherBirth, anchorBirth, 0.5f) + rise, Ball(Draw(30), 0)[0].Pivot, skew, "meio do voo");
            AssertNear(anchorBirth + rise, Ball(Draw(40), 0)[0].Pivot, skew, "chega a AnchorBirth no tick 20 + voo");
            Assert.IsEmpty(Ball(Draw(41), 0));
            Assert.GreaterOrEqual(lengthSeconds, 52 * settings.ProcedureTickSeconds - 1e-4f, "até o último chegar");
        }

        [Test]
        public void Projectile_OneObjectPerLaunchTick_FR13()
        {
            BindProjectile(37.5f);
            for (int i = 0; i < Launches.Length; i++)
            {
                Assert.AreEqual(i, Draw(Launches[i] - 1).Count, "antes do lançamento " + i);
                var quads = Draw(Launches[i]);
                Assert.AreEqual(i + 1, quads.Count, "no lançamento " + i);
                Assert.AreEqual(1, Ball(quads, i).Count, "aparência " + i);
            }
            Assert.AreEqual(3, Draw(41).Count, "o primeiro já chegou");
            Assert.IsEmpty(Draw(53));
            Assert.IsFalse(procedure.UsesHitsOf(asset));
            Assert.Less(procedure.HitTick(asset, 0, Seed), 0);
        }

        [Test]
        public void Projectile_TurnsByBearingMinusViewYaw_FR13()
        {
            foreach (float heading in new[] { 0f, 90f, 37.5f, 213.7f })
            {
                BindProjectile(heading);
                foreach (float viewYaw in new[] { 0f, 45f, 300f })
                {
                    yaw = viewYaw;
                    var q = Draw(25)[0];
                    var top = q.P1 - q.P0;                            // aresta de cima: aponta para +x sem giro
                    float turn = Mathf.Atan2(top.y, top.x) * Mathf.Rad2Deg;
                    Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(viewYaw - heading, turn)), 1.01f,
                        "rumo " + heading + ", vista " + viewYaw + ": " + turn);
                }
            }
        }

        [Test]
        public void Projectile_GoneNearTheAim_FR13()
        {
            BindProjectile(0f, nearCells: 0.6f);                      // 0,3 u: some a 2 passos da mira
            Assert.AreEqual(1, Ball(Draw(38), 0).Count);
            Assert.IsEmpty(Ball(Draw(39), 0));
            Assert.IsEmpty(Ball(Draw(40), 0));
        }

        [Test]
        public void Projectile_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindProjectile(37.5f);
            AssertSameFrameWritesTheSame(33);
            AssertWriteAllocatesNothing(33);
        }

        // Revisão 2026-12-10 (D59): com HitOnArrival, todo golpe chega com o último lançamento (a Fire Ball dá o golpe ao chegar).
        [Test]
        public void Projectile_HitOnArrival_EveryHitIsTheLastArrival_FR13()
        {
            BindProjectile(37.5f, hitOnArrival: true);
            Assert.IsTrue(procedure.UsesHitsOf(asset));
            for (int hit = 0; hit < 3; hit++) Assert.AreEqual(32 + 20, procedure.HitTick(asset, hit, Seed), "golpe " + hit);

            BindProjectile(37.5f);
            Assert.IsFalse(procedure.UsesHitsOf(asset), "sem HitOnArrival, como hoje");
            Assert.AreEqual(-1, procedure.HitTick(asset, 0, Seed));
        }

        // Revisão 2026-12-10 (D60): as flechas da Chuva de Flechas (rustnarok arrows.rs): esperam, voam reto da outra ponta
        // (RiseCells acima) a cada ponto (PointRiseCells acima), a âncora e as células em volta, e a ação segue o rumo.
        static readonly Vector2Int[] Around =
        {
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
        };
        const int ArrowWait = 27, ArrowFlight = 12;

        void BindArrows(bool aimAnchor, Vector2Int[] around, Vector3 anchor, bool byDirection = true, bool hitOnArrival = false)
        {
            otherBirth = new Vector3(1f, 2f, 1f);
            anchorBirth = anchor;
            anchorNow = anchorBirth + new Vector3(3f, 0f, -2f);
            otherNow = otherBirth + new Vector3(-2f, 0f, 3f);
            Bind(new ProjectileProcedure(), "projectile", new ProjectileParams
            {
                SpriteName = "arrow", Action = 0, LaunchTicks = new[] { 0 }, FlightTicks = ArrowFlight, RiseCells = 2f, Scale = 1f,
                Looks = new[] { Color.white }, AroundCells = around, AimAnchor = aimAnchor, PointRiseCells = 4f,
                WaitTicks = ArrowWait, ActionByDirection = byDirection, HitOnArrival = hitOnArrival,
            }, 6, 0, 1);
        }

        [Test]
        public void Projectile_Points_WaitThenFlyToTheAnchorAndEachCellAround_FR10()
        {
            var anchor = new Vector3(4f, 2.5f, 6f);
            BindArrows(true, Around, anchor);
            var rise = Vector3.up * (2f * EffectUnits.GatCell);
            var pointRise = Vector3.up * (4f * EffectUnits.GatCell);
            var targets = new List<Vector3> { anchor + pointRise };
            foreach (var c in Around) targets.Add(anchor + new Vector3(c.x, 0f, c.y) * EffectUnits.GatCell + pointRise);

            Assert.IsEmpty(Draw(ArrowWait - 1), "espera antes do voo");
            var start = Draw(ArrowWait);
            Assert.AreEqual(9, start.Count, "a âncora e as oito células, todas no mesmo tick");
            foreach (var q in start) AssertNear(otherBirth + rise, q.Pivot, 1e-4f, "saem da outra ponta");

            var middle = Draw(ArrowWait + ArrowFlight / 2);
            Assert.AreEqual(9, middle.Count);
            foreach (var target in targets)
                Assert.IsTrue(middle.Exists(q => Vector3.Distance(q.Pivot, Vector3.Lerp(otherBirth + rise, target, 0.5f)) < 1e-3f), "meio do voo a " + target);

            var arrival = Draw(ArrowWait + ArrowFlight);
            foreach (var target in targets)
                Assert.IsTrue(arrival.Exists(q => Vector3.Distance(q.Pivot, target) < 1e-3f), "chega a " + target);
            Assert.IsEmpty(Draw(ArrowWait + ArrowFlight + 1));
            Assert.GreaterOrEqual(lengthSeconds, (ArrowWait + ArrowFlight + 1) * settings.ProcedureTickSeconds - 1e-4f);
        }

        [Test]
        public void Projectile_Points_WithoutAimAnchor_OnlyTheCellsAround_AndHitOnArrivalCountsTheWait_FR10()
        {
            BindArrows(false, Around, new Vector3(4f, 2f, 6f), hitOnArrival: true);
            Assert.AreEqual(8, Draw(ArrowWait + 2).Count);
            Assert.AreEqual(ArrowWait + ArrowFlight, procedure.HitTick(asset, 0, Seed), "a chegada conta a espera");
        }

        // A ação mostrada segue a regra das unidades (UnitFacing): 0 de frente para a câmera, depois no sentido horário.
        int ShownAction(Vector3 towards, float viewYaw)
        {
            BindArrows(true, new Vector2Int[0], otherBirth + towards);
            yaw = viewYaw;
            var q = Draw(ArrowWait + 1);
            Assert.AreEqual(1, q.Count);
            return Mathf.RoundToInt(Vector3.Distance(q[0].P0, q[0].P1) * 4f) - 1;   // largura em pixels − 1 = ação
        }

        [Test]
        public void Projectile_ActionByDirection_FollowsTheFlightAsTheCameraSeesIt_FR10()
        {
            otherBirth = new Vector3(1f, 2f, 1f);
            Assert.AreEqual(0, ShownAction(new Vector3(0f, 0f, -3f), 0f), "para o sul, de frente");
            Assert.AreEqual(4, ShownAction(new Vector3(0f, 0f, 3f), 0f), "para o norte, de costas");
            Assert.AreEqual(6, ShownAction(new Vector3(3f, 0f, 0f), 0f), "para o leste");
            Assert.AreEqual(2, ShownAction(new Vector3(-3f, 0f, 0f), 0f), "para o oeste");
            Assert.AreEqual(4, ShownAction(new Vector3(3f, 0f, 0f), 90f), "leste com a câmera olhando para o leste");
        }

        [Test]
        public void Projectile_PointsSameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindArrows(true, Around, new Vector3(4f, 2f, 6f));
            AssertSameFrameWritesTheSame(ArrowWait + 3);
            AssertWriteAllocatesNothing(ArrowWait + 3);
        }

        // A pedra do Arremessar Pedra (308; rustnarok prims/throw.rs, STONE_FLING): sem sprite, um quadrado de textura voltado
        // à câmera que gira por passo e sobe num arco acima da reta (SPEC-0014 FR-10, PLAN-0014 4.9 "Ladrão").
        static readonly byte[] StoneAlphas = { 55, 80, 105, 255 };

        void BindStone()
        {
            otherBirth = new Vector3(1f, 2f, 1f);
            anchorBirth = otherBirth + new Vector3(2f * EffectUnits.GatCell, 0f, 0f);    // duas células a +x
            anchorNow = anchorBirth + new Vector3(3f, 0f, -2f);
            otherNow = otherBirth + new Vector3(-2f, 0f, 3f);
            var looks = new Color[4];
            for (int i = 0; i < looks.Length; i++) looks[i] = new Color32(255, 255, 255, StoneAlphas[i]);
            Bind(new ProjectileProcedure(), "projectile", new ProjectileParams
            {
                SpriteName = "", Texture = 0, LaunchTicks = new[] { 0, 1, 2, 3 }, FlightTicks = 8, RiseCells = 1.6f, Scale = 0.75f,
                Looks = looks, HopCells = 2f, SpinPerTick = 45f,
            }, 6, 1, 1);
        }

        List<Quad> Stone(List<Quad> quads, int index) => quads.FindAll(q => q.Texture == asset.Textures[0] && q.Color.a == StoneAlphas[index]);

        [Test]
        public void Projectile_TextureFliesInAnArcFromOtherBirthToAnchorBirth_FR10()
        {
            BindStone();
            var rise = new Vector3(0f, 1.6f * EffectUnits.GatCell, 0f);
            var start = Draw(0);
            Assert.AreEqual(1, start.Count, "só o primeiro no tick 0");
            Assert.AreEqual(asset.Textures[0], start[0].Texture, "a textura, sem sprite");
            AssertNear(otherBirth + rise, start[0].Pivot, 1e-4f, "sai de OtherBirth");
            Assert.AreEqual(2f * 0.75f * Ro, Vector3.Distance(start[0].P0, start[0].P1), 1e-4f, "lado = 2 × Scale em unidades RO");
            // No meio do voo (passo 4 de 8) o arco é a altura toda; na chegada volta à reta (até 2° de desvio do rumo, D53).
            float skew = 2f * 2f * EffectUnits.GatCell * Mathf.Sin(1f * Mathf.Deg2Rad) + 1e-3f;
            var middle = Stone(Draw(4), 0)[0];
            AssertNear(Vector3.Lerp(otherBirth, anchorBirth, 0.5f) + rise + Vector3.up * (2f * EffectUnits.GatCell), middle.Pivot, skew, "topo do arco");
            Assert.AreEqual(otherBirth.y + rise.y + 2f * EffectUnits.GatCell, middle.Pivot.y, 1e-4f, "altura do topo");
            AssertNear(anchorBirth + rise, Stone(Draw(8), 0)[0].Pivot, skew, "chega a AnchorBirth");
            Assert.IsEmpty(Stone(Draw(9), 0), "depois de chegar");
            Assert.AreEqual(4, Draw(3).Count, "os quatro lançados");
            Assert.AreEqual(1, Stone(Draw(11), 3).Count, "o último lançado chega no tick 11");
            Assert.IsEmpty(Draw(12));
        }

        [Test]
        public void Projectile_TextureSpinsPerStep_FR10()
        {
            BindStone();
            float Turn(int tick)
            {
                var q = Stone(Draw(tick), 0)[0];
                var top = q.P1 - q.P0;
                return Mathf.Atan2(top.y, top.x) * Mathf.Rad2Deg;
            }
            Assert.AreEqual(45f, Mathf.Abs(Mathf.DeltaAngle(Turn(0), Turn(1))), 0.01f, "45° por passo");
            Assert.AreEqual(90f, Mathf.Abs(Mathf.DeltaAngle(Turn(0), Turn(2))), 0.01f);
        }

        [Test]
        public void Projectile_TextureSameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindStone();
            AssertSameFrameWritesTheSame(3);
            AssertWriteAllocatesNothing(3);
        }

        // ---- fall_per_hit (Fire Bolt, 31) ----

        const int ArrowTextures = 6, RingTextureIndex = 6, LandedTicks = 70 - 45;   // LifeTicks − LandedAge

        void BindFall(int hitCount, string sparkSprite = "particle4")
        {
            anchorNow = anchorBirth = new Vector3(3f, 2f, 5f);
            otherNow = otherBirth = new Vector3(-4f, 2f, 1f);
            Bind(new FallPerHitProcedure(), "fall_per_hit", new FallPerHitParams
            {
                FirstTexture = 0, TextureCount = ArrowTextures, FirstTick = 12, EveryTicks = 10, MaxObjects = 50, SpeedRo = 2.75f,
                LifeTicks = 70, LandedAge = 45, FadeFrom = 50, HalfLength = 14f, HalfWidth = 3.5f,
                StartBoxMin = new Vector3(25f, 60f, 15f), StartBoxMax = new Vector3(34f, 60f, 24f), AimSpread = 2f, LengthTicks = 160,
                RingTexture = RingTextureIndex, RingLife = 30, RingStep = 1.2f, RingWidth = 10f, RingSides = 24, RingLift = 0.2f,
                SparkSprite = sparkSprite, SparkEvery = 4,
                SparkLife = new EffectRange { Min = 6f, Max = 30f },
                SparkSpeed = new EffectRange { Min = 0.6f, Max = 1.5f },
                SparkScale = new EffectRange { Min = 0.2f, Max = 0.5f },
            }, 2, ArrowTextures + 1, hitCount);
        }

        List<Quad> Arrows(List<Quad> quads) => quads.FindAll(q =>
        {
            int i = Array.IndexOf(asset.Textures, q.Texture as Texture2D);
            return i >= 0 && i < ArrowTextures;
        });

        List<Quad> Ring(int tick) => With(Draw(tick), asset.Textures[RingTextureIndex]);

        [Test]
        public void FallPerHit_OneCrossedArrowPerHit_FR13()
        {
            BindFall(1);
            Assert.IsTrue(procedure.UsesHitsOf(asset));
            Assert.AreEqual(160 * settings.ProcedureTickSeconds, lengthSeconds, 1e-4f);
            Assert.IsEmpty(Arrows(Draw(11)));
            var first = Arrows(Draw(12));
            Assert.AreEqual(2, first.Count, "duas faixas cruzadas");
            AssertNear(first[0].Center, first[1].Center, 1e-3f, "mesmo centro");
            var from = first[0].Center - anchorNow;                   // nasce na caixa inicial, dada em unidades RO
            Assert.That(from.x, Is.InRange(2.1f, 3.45f));
            Assert.That(from.y, Is.InRange(5.5f, 6.05f));
            Assert.That(from.z, Is.InRange(1.2f, 2.45f));
            Assert.AreNotSame(first[0].Texture, Arrows(Draw(13))[0].Texture, "a textura troca por tick");
            Assert.AreSame(first[0].Texture, Arrows(Draw(12 + ArrowTextures))[0].Texture);
            Assert.AreEqual(2, Arrows(Draw(55)).Count, "um golpe, uma flecha");

            BindFall(5);
            for (int hit = 0; hit < 5; hit++)
                Assert.AreEqual(2 * (hit + 1), Arrows(Draw(12 + 10 * hit)).Count, "golpe " + hit);
            Assert.AreEqual(10, Arrows(Draw(55)).Count);
        }

        [Test]
        public void FallPerHit_HitTickIsWhenTheArrowReachesTheAnchor_FR13()
        {
            BindFall(5);
            var lands = new int[5];
            for (int hit = 0; hit < lands.Length; hit++)
            {
                lands[hit] = procedure.HitTick(asset, hit, Seed);
                Assert.That(lands[hit] - (12 + 10 * hit), Is.InRange(20, 30), "queda do golpe " + hit);
            }
            for (int tick = 0; tick < 160; tick++)
            {
                int expected = 0;
                foreach (int land in lands)
                    if (tick >= land && tick < land + LandedTicks) expected++;
                int landed = Arrows(Draw(tick)).FindAll(q => q.Center.y <= anchorNow.y + 1e-3f).Count;
                Assert.AreEqual(2 * expected, landed, "faixas pousadas no tick " + tick);
            }
        }

        [Test]
        public void FallPerHit_FollowsAnchorNow_FR13()
        {
            BindFall(5);
            var before = Draw(45);
            var arrows = Arrows(before);
            var ring = With(before, asset.Textures[RingTextureIndex]);
            Assert.IsNotEmpty(arrows);
            Assert.IsNotEmpty(ring);
            var delta = new Vector3(2f, 0.5f, -3f);
            anchorNow += delta;                                       // AnchorBirth fica
            var after = Draw(45);
            var movedArrows = Arrows(after);
            var movedRing = With(after, asset.Textures[RingTextureIndex]);
            Assert.AreEqual(arrows.Count, movedArrows.Count);
            Assert.AreEqual(ring.Count, movedRing.Count);
            for (int i = 0; i < arrows.Count; i++) AssertNear(arrows[i].Center + delta, movedArrows[i].Center, 1e-3f, "flecha " + i);
            for (int i = 0; i < ring.Count; i++) AssertNear(ring[i].Center + delta, movedRing[i].Center, 1e-3f, "anel " + i);
        }

        [Test]
        public void FallPerHit_OpensAFlatRingOnLanding_FR13()
        {
            BindFall(1);
            int land = procedure.HitTick(asset, 0, Seed);
            Assert.IsEmpty(Ring(land - 1));
            var open = Ring(land + 1);
            Assert.AreEqual(24, open.Count);
            var centre = Vector3.zero;
            foreach (var q in open)
            {
                centre += q.Center / open.Count;
                foreach (var p in Corners(q))
                    Assert.AreEqual(anchorNow.y + 0.2f * Ro, p.y, 1e-4f, "plano, um pouco acima do chão");
            }
            AssertNear(anchorNow + Vector3.up * (0.2f * Ro), centre, 1e-3f, "nos pés da âncora");

            float inner = float.MaxValue, outer = 0f;
            foreach (var q in Ring(land + 21))
                foreach (var p in Corners(q))
                {
                    float r = new Vector2(p.x - anchorNow.x, p.z - anchorNow.z).magnitude;
                    inner = Mathf.Min(inner, r);
                    outer = Mathf.Max(outer, r);
                }
            Assert.That(outer, Is.InRange(1.6f, 1.9f), "borda aberta");
            Assert.AreEqual(10f * Ro, outer - inner, 1e-3f, "largura do anel");
            Assert.IsEmpty(Ring(land + 32));
        }

        [Test]
        public void FallPerHit_SparksEveryFewTicks_FR13()
        {
            BindFall(5);
            for (int tick = 0; tick <= 60; tick++)
            {
                int least = 0, most = 0;                              // a vida de cada faísca é sorteada em 6..30
                for (int born = 4; born <= tick; born += 4)
                {
                    if (tick - born < 6) least++;
                    if (tick - born < 30) most++;
                }
                Assert.That(With(Draw(tick), spritePage).Count, Is.InRange(least, most), "faíscas no tick " + tick);
            }

            BindFall(5, sparkSprite: "");                             // Cold Bolt: sem faíscas
            Assert.IsEmpty(With(Draw(40), spritePage));
        }

        [Test]
        public void FallPerHit_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindFall(5);
            AssertSameFrameWritesTheSame(45);
            AssertWriteAllocatesNothing(45);
        }

        // ---- rising_bands (curas 312 e 320) ----

        const int BandTexture = 0, SparkleTexture = 1, FlashTexture = 2;

        static RisingBandPass Pass(float radius, float radiusRandom, float height, float heightRandom, bool perSegment, int waveSpeed)
            => new RisingBandPass
            {
                Radius = radius, RadiusRandom = radiusRandom, Height = height, HeightRandom = heightRandom,
                HeightPerSegment = perSegment, LeanDegrees = 90f, RandomStart = true, WaveSpeed = waveSpeed,
            };

        void BindBands(int effect)
        {
            anchorNow = anchorBirth = new Vector3(3f, 2f, 5f);
            bool white = effect == 320;
            var band = new RisingBand
            {
                Texture = BandTexture, Color = white ? Color.white : (Color)new Color32(0x8C, 0xD2, 0x8C, 255),
                FadeAge = white ? 30 : 60, Segments = 21, SegmentStepDegrees = 18f, SharedHeightDraw = white,
                Passes = white
                    ? new[] { Pass(4.5f, 0.5f, 40f, 20f, false, 4), Pass(4.7f, 0.5f, 40f, 20f, false, 3) }
                    : new[] { Pass(4.6f, 0f, 40f, 0f, false, 4), Pass(4.8f, 0f, 40f, 20f, true, 3) },
            };
            Bind(new RisingBandsProcedure(), "rising_bands", new RisingBandsParams
            {
                LengthTicks = 100,
                Bands = new[] { band },
                Sparkles = new RisingSparkles
                {
                    EveryTicks = 6, LastTick = white ? 25 : 50, Count = 4, Texture = SparkleTexture,
                    FlashTexture = white ? FlashTexture : -1, Color = new Color32(0xDC, 0xFA, 0xDC, 255),
                    Spread = 6f, Size = 2f, SizeRandom = 1f, Rise = white ? 0.4f : 0.3f, RiseRandom = 0.4f,
                },
            }, 2, 3, 1);                                              // 3 texturas no asset; o 312 usa só 2
        }

        // As regras por tick da referência, reescritas como simulação.
        static int BandAlpha(int tick, int fadeAge)
        {
            int alpha = 0;
            for (int e = 0; e <= tick; e++)
            {
                if (e >= fadeAge) alpha = Math.Max(alpha - 2, 0);
                else if (e < 16) alpha = Math.Min(alpha + 5, 180);
            }
            return alpha;
        }

        static int SparkleAlpha(int age)
        {
            int alpha = 0;
            for (int e = 0; e <= age; e++)
            {
                if (e <= 10) alpha += 15;
                alpha = Math.Max(alpha - 3, 0);
            }
            return alpha;
        }

        [Test]
        public void RisingBands_OneBatchPerUsedTexture_FR13()
        {
            foreach (int effect in new[] { 312, 320 })
            {
                BindBands(effect);
                int used = effect == 312 ? 2 : 3;
                Assert.AreEqual(used, writer.SubMeshCount, effect.ToString());
                Draw(0);                                              // aplica os materiais no renderer
                var shared = go.GetComponent<MeshRenderer>().sharedMaterials;
                var bound = new Texture[shared.Length];
                for (int i = 0; i < shared.Length; i++) bound[i] = shared[i].GetTexture("_BaseMap");
                var expected = new Texture[used];
                Array.Copy(asset.Textures, expected, used);
                CollectionAssert.AreEquivalent(expected, bound);
                Assert.AreEqual(100 * settings.ProcedureTickSeconds, lengthSeconds, 1e-4f);
                Assert.IsFalse(procedure.UsesHitsOf(asset));
                Assert.Less(procedure.HitTick(asset, 0, Seed), 0);
            }
        }

        [Test]
        public void RisingBands_SegmentsAndAlphaMatchTheTickSimulation_FR13()
        {
            foreach (int effect in new[] { 312, 320 })
            {
                BindBands(effect);
                int fadeAge = effect == 312 ? 60 : 30;
                for (int tick = 0; tick < 100; tick++)
                {
                    int alpha = BandAlpha(tick, fadeAge);
                    var quads = With(Draw(tick), asset.Textures[BandTexture]);
                    Assert.AreEqual(alpha > 0 ? 40 : 0, quads.Count, effect + ": 2 passadas de 20 quads no tick " + tick);
                    foreach (var q in quads) Assert.AreEqual(alpha, q.Color.a, 1.01, effect + ": alpha no tick " + tick);
                }
            }
        }

        [Test]
        public void RisingBands_SparklesAndFlashesPerTick_FR13()
        {
            foreach (int effect in new[] { 312, 320 })
            {
                BindBands(effect);
                int last = effect == 312 ? 50 : 25;
                for (int tick = 0; tick < 100; tick++)
                {
                    var alphas = new List<int>();
                    int flashes = 0;
                    for (int born = 0; born <= Math.Min(tick, last); born += 6)
                    {
                        int age = tick - born, alpha = SparkleAlpha(age);
                        if (alpha <= 0) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            alphas.Add(alpha);
                            if (effect == 320 && age > 10 && (age + 7 * k == 35 || age + 7 * k == 36)) flashes++;
                        }
                    }

                    var drawn = Draw(tick);
                    var flash = With(drawn, asset.Textures[FlashTexture]);
                    var all = With(drawn, asset.Textures[SparkleTexture]);
                    all.AddRange(flash);
                    Assert.AreEqual(flashes, flash.Count, effect + ": clarões no tick " + tick);
                    Assert.AreEqual(alphas.Count, all.Count, effect + ": brilhos no tick " + tick);
                    all.Sort((a, b) => a.Color.a.CompareTo(b.Color.a));
                    alphas.Sort();
                    for (int i = 0; i < alphas.Count; i++)
                        Assert.AreEqual(alphas[i], all[i].Color.a, 1.01, effect + ": alpha do brilho no tick " + tick);
                }
            }
        }

        [Test]
        public void RisingBands_RiseAroundAnchorNow_FR13()
        {
            BindBands(312);
            var before = Draw(5);
            var band = With(before, asset.Textures[BandTexture]);
            var sparkles = With(before, asset.Textures[SparkleTexture]);
            Assert.AreEqual(40, band.Count);
            Assert.AreEqual(4, sparkles.Count);
            foreach (var q in band)
            {
                int ground = 0;
                foreach (var p in Corners(q))
                {
                    if (Mathf.Abs(p.y - anchorNow.y) > 1e-4f) continue;
                    ground++;
                    float r = new Vector2(p.x - anchorNow.x, p.z - anchorNow.z).magnitude;
                    Assert.IsTrue(Mathf.Abs(r - 4.6f * Ro) < 1e-3f || Mathf.Abs(r - 4.8f * Ro) < 1e-3f, "raio " + r);
                }
                Assert.AreEqual(2, ground, "a base de cada segmento fica no chão");
            }
            foreach (var q in sparkles)
            {
                var offset = q.Pivot - anchorNow;
                Assert.LessOrEqual(Mathf.Abs(offset.x), 6f * Ro + 1e-4f);
                Assert.LessOrEqual(Mathf.Abs(offset.z), 6f * Ro + 1e-4f);
                Assert.That(offset.y, Is.InRange(6 * 0.3f * Ro - 1e-4f, 6 * 0.7f * Ro + 1e-4f), "subiu 6 passos");
            }

            var delta = new Vector3(2f, 0.5f, -3f);
            anchorNow += delta;
            var after = Draw(5);
            var movedBand = With(after, asset.Textures[BandTexture]);
            var movedSparkles = With(after, asset.Textures[SparkleTexture]);
            Assert.AreEqual(band.Count, movedBand.Count);
            Assert.AreEqual(sparkles.Count, movedSparkles.Count);
            for (int i = 0; i < band.Count; i++) AssertNear(band[i].Center + delta, movedBand[i].Center, 1e-3f, "faixa " + i);
            for (int i = 0; i < sparkles.Count; i++)
                AssertNear(sparkles[i].Pivot + delta, movedSparkles[i].Pivot, 1e-3f, "brilho " + i);
        }

        [Test]
        public void RisingBands_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            foreach (int effect in new[] { 312, 320 })
            {
                BindBands(effect);
                AssertSameFrameWritesTheSame(26);
                AssertWriteAllocatesNothing(26);
            }
        }

        // O 325 tem dois conjuntos de brilhos: um a cada 6 ticks e outro a cada 9 a partir do tick 2 (SPEC-0014 FR-10).
        void BindTwoSparkleSets()
        {
            anchorNow = anchorBirth = new Vector3(3f, 2f, 5f);
            var first = new RisingSparkles
            {
                EveryTicks = 6, LastTick = 50, Count = 4, Texture = SparkleTexture, FlashTexture = FlashTexture,
                Color = Color.white, Spread = 6f, Size = 2f, SizeRandom = 1f, Rise = 0.6f, RiseRandom = 0.4f,
            };
            var second = first;
            second.FirstTick = 2;
            second.EveryTicks = 9;
            second.LastTick = 47;
            Bind(new RisingBandsProcedure(), "rising_bands", new RisingBandsParams
            {
                LengthTicks = 100,
                Bands = new[]
                {
                    new RisingBand
                    {
                        Texture = BandTexture, Color = Color.white, FadeAge = 40, Segments = 21, SegmentStepDegrees = 18f,
                        Passes = new[] { Pass(4.6f, 0f, 60f, 0f, false, 4) },
                    },
                },
                Sparkles = first,
                SecondSparkles = second,
            }, 2, 3, 1);
        }

        [Test]
        public void RisingBands_SecondSparkleSetHasItsOwnRhythm_FR10()
        {
            BindTwoSparkleSets();
            for (int tick = 0; tick < 100; tick++)
            {
                var alphas = new List<int>();
                int flashes = 0;
                foreach (var (from, every, last) in new[] { (0, 6, 50), (2, 9, 47) })
                    for (int born = from; born <= Math.Min(tick, last); born += every)
                    {
                        int age = tick - born, alpha = SparkleAlpha(age);
                        if (alpha <= 0) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            alphas.Add(alpha);
                            if (age > 10 && (age + 7 * k == 35 || age + 7 * k == 36)) flashes++;
                        }
                    }

                var drawn = Draw(tick);
                var flash = With(drawn, asset.Textures[FlashTexture]);
                var all = With(drawn, asset.Textures[SparkleTexture]);
                all.AddRange(flash);
                Assert.AreEqual(flashes, flash.Count, "clarões no tick " + tick);
                Assert.AreEqual(alphas.Count, all.Count, "brilhos no tick " + tick);
                all.Sort((a, b) => a.Color.a.CompareTo(b.Color.a));
                alphas.Sort();
                for (int i = 0; i < alphas.Count; i++)
                    Assert.AreEqual(alphas[i], all[i].Color.a, 1.01, "alpha do brilho no tick " + tick);
            }
            AssertSameFrameWritesTheSame(40);
            AssertWriteAllocatesNothing(40);
        }

        // ---- rising_bands: auras de cast (SPEC-0014 FR-10; 54 a 57 e 59 giram, 12 e 58 florescem) ----

        const int AuraLength = 70;
        static readonly int[] BloomFirstAlphas = { 180, 135, 90, 45, 160, 115, 70, 25 };

        // Três arcos de 315 graus e a coluna. 90 - ângulo da referência: lá 0 aponta para +z e gira para +x.
        void BindTurningAura()
        {
            anchorNow = anchorBirth = new Vector3(3f, 2f, 5f);
            var arcs = new RisingBandPass[3];
            for (int k = 0; k < 3; k++)
                arcs[k] = new RisingBandPass
                {
                    Radius = 4.5f + 0.5f * k, Height = 25f - 3f * k, LeanDegrees = new[] { 70f, 57f, 45f }[k],
                    StartDegrees = 90f - 90f * k, TurnPerTick = -(3f + k), Alpha = 180,
                };
            var column = new RisingBandPass { Radius = 4f, Height = 250f, LeanDegrees = 89f, StartDegrees = 90f, Alpha = 60 };
            RisingBand Band(float step, RisingBandPass[] passes) => new RisingBand
            {
                Texture = 0, Color = Color.white, Segments = 21, SegmentStepDegrees = step,
                Passes = passes, Motion = RisingBandMotion.Turning,
            };
            Bind(new RisingBandsProcedure(), "rising_bands", new RisingBandsParams
            {
                LengthTicks = AuraLength,
                Bands = new[] { Band(-15.75f, arcs), Band(-18f, new[] { column }) },
            }, 2, 1, 1);
        }

        void BindBloomAura()
        {
            anchorNow = anchorBirth = new Vector3(3f, 2f, 5f);
            var cones = new RisingBandPass[8];
            for (int i = 0; i < cones.Length; i++)
            {
                int k = i % 4;
                cones[i] = new RisingBandPass
                {
                    Height = 20f - k, StartDegrees = 90f - (180f + 90f * k), Alpha = BloomFirstAlphas[i],
                    WaveSpeed = k < 2 ? 1 : 2, WavePhaseDegrees = 90f * k,
                };
            }
            Bind(new RisingBandsProcedure(), "rising_bands", new RisingBandsParams
            {
                LengthTicks = AuraLength,
                Bands = new[]
                {
                    new RisingBand
                    {
                        Texture = 0, Color = Color.white, Segments = 21, SegmentStepDegrees = -18f, Passes = cones,
                        Motion = RisingBandMotion.Blooming,
                    },
                },
            }, 2, 1, 1);
        }

        // O tick `total` de um laço: a volta e o tick dentro dela, como o runtime os dá.
        List<Quad> DrawLooped(int total) => Draw(total % AuraLength, total / AuraLength);

        // Os dois pontos de uma coluna de segmentos (pé e topo), como a `band_points` da referência.
        void AssertSegment(in Quad quad, int s, float arc, float turn, float radius, float lean, Func<int, float> height, string message)
        {
            var corners = Corners(quad);
            for (int end = s; end <= s + 1; end++)
            {
                float angle = (turn + end * arc / 20f) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                float h = height(end), tilt = lean * Mathf.Deg2Rad;
                var foot = anchorNow + way * (radius * Ro);
                var top = anchorNow + (way * (radius + h * Mathf.Cos(tilt)) + Vector3.up * (h * Mathf.Sin(tilt))) * Ro;
                foreach (var expected in new[] { foot, top })
                    Assert.IsTrue(Array.Exists(corners, c => Vector3.Distance(c, expected) < 2e-3f), message + ": " + expected);
            }
        }

        [Test]
        public void RisingBands_TurningAuraMatchesTheReference_FR10()
        {
            BindTurningAura();
            Assert.AreEqual(1, writer.SubMeshCount);
            // 69, 70 e 71 atravessam a primeira volta do laço; 400 está várias voltas adiante
            foreach (int tick in new[] { 0, 1, 45, 69, 70, 71, 90, 120, 400 })
            {
                float grow = Mathf.Sin(Math.Min(tick, 90) * Mathf.Deg2Rad);
                var quads = DrawLooped(tick);
                // no tick 0 a altura é zero: cada quad é um segmento do chão, com área zero mas visível para o filtro
                Assert.AreEqual(80, quads.Count, "quads no tick " + tick);

                int next = 0;
                for (int band = 0; band < 4; band++)
                {
                    int alpha = band == 3 ? 60 : 180;
                    float height = band == 3 ? 250f : 25f - 3f * band;
                    for (int s = 0; s < 20; s++, next++)
                    {
                        Assert.AreEqual(alpha, quads[next].Color.a, 1.01, "alpha no tick " + tick);
                        AssertSegment(quads[next], s, band == 3 ? 360f : 315f, band == 3 ? 0f : 90f * band + (3f + band) * tick,
                            band == 3 ? 4f : 4.5f + 0.5f * band, new[] { 70f, 57f, 45f, 89f }[band],
                            end => height * Mathf.Sin(9f * end * Mathf.Deg2Rad) * grow, "faixa " + band + " no tick " + tick);
                    }
                }
            }
        }

        [Test]
        public void RisingBands_BloomAuraMatchesTheTickSimulation_FR10()
        {
            BindBloomAura();
            // a referência passo a passo (rustnarok `bloom`, enquanto a aura dura), raio em centésimos
            var radius = new int[8];
            var lean = new int[8];
            var alpha = new int[8];
            for (int i = 0; i < 8; i++) (radius[i], lean[i], alpha[i]) = (410, 80, BloomFirstAlphas[i]);

            for (int tick = 0; tick < 200; tick++)
            {
                for (int i = 0; i < 8; i++)
                {
                    alpha[i] = radius[i] < 400 ? alpha[i] + 10 : Math.Max(alpha[i] - 3, 0);
                    radius[i] += 7;
                    lean[i] -= 1;
                    if (lean[i] <= 10) alpha[i] = 0;
                    if (alpha[i] == 0) (radius[i], lean[i]) = (337, 74);
                }

                var quads = DrawLooped(tick);
                int visible = 0;
                foreach (int a in alpha) if (a > 0) visible += 20;
                Assert.AreEqual(visible, quads.Count, "quads no tick " + tick);

                int next = 0;
                for (int i = 0; i < 8; i++)
                {
                    if (alpha[i] <= 0) continue;
                    int k = i % 4, t = tick;
                    float theta = (k < 2 ? t + 90f * k : 2f * (t + 45f * k)) * Mathf.Deg2Rad;
                    for (int s = 0; s < 20; s++, next++)
                    {
                        Assert.AreEqual(Math.Min(alpha[i], 255), quads[next].Color.a, 1.01, "alpha no tick " + tick);
                        AssertSegment(quads[next], s, 360f, 180f + 90f * k, radius[i] / 100f, lean[i],
                            end => (20f - k) * (1f + 0.3f * Mathf.Sin(9f * end * Mathf.Deg2Rad) * Mathf.Sin(theta)),
                            "cone " + i + " no tick " + tick);
                    }
                }
            }
        }

        [Test]
        public void RisingBands_AurasWriteTheSameWithoutAllocating_FR9()
        {
            BindTurningAura();
            AssertSameFrameWritesTheSame(26);
            AssertWriteAllocatesNothing(26);
            BindBloomAura();
            AssertSameFrameWritesTheSame(100);
            AssertWriteAllocatesNothing(100);
        }

        // ---- arc_per_hit (Soul Strike, 15) ----

        const int ArcFirst = 6, ArcEvery = 11, ArcFlight = 40, ArcTrail = 12;
        const float ArcRiseRo = 10f, ArcBackRo = 3.5f, ArcBowRo = -2f;
        const byte ArcAlpha = 254;
        static readonly float[] ArcSteps = { 1f, 180f, 90f, 60f, 45f, 30f, 25f };     // por número de golpes

        static ArcPerHitParams ArcParams(int maxObjects = 7) => new ArcPerHitParams
        {
            SpriteName = "particle1", Action = 0, FirstTick = ArcFirst, EveryTicks = ArcEvery, MaxObjects = maxObjects,
            FlightTicks = ArcFlight, RiseRo = ArcRiseRo, BackRo = ArcBackRo, BowRo = ArcBowRo, Scale = 2.75f,
            Color = new Color32(255, 255, 255, ArcAlpha), TrailCount = ArcTrail,
        };

        void BindArc(int hitCount, float headingDegrees = 37.5f, float drop = 1.5f)
        {
            otherBirth = new Vector3(1f, 2f, 1f);
            float rad = headingDegrees * Mathf.Deg2Rad;               // rumo de bússola: 0 = +z, 90 = +x
            anchorBirth = otherBirth + new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * Distance + Vector3.up * drop;
            anchorNow = anchorBirth + new Vector3(3f, 0f, -2f);       // as pontas de agora não contam
            otherNow = otherBirth + new Vector3(-2f, 0f, 3f);
            Bind(new ArcPerHitProcedure(), "arc_per_hit", ArcParams(), 6, 0, hitCount);
        }

        // A regra da D58 reescrita como simulação por tick: onde está o objeto k (1..golpes) com n ticks de voo.
        Vector3 ArcPlace(int k, int n)
        {
            var across = anchorBirth - otherBirth;
            float drop = across.y;
            across.y = 0f;
            float dist = across.magnitude / Ro;                       // unidades RO
            var heading = dist > 1e-3f ? across.normalized : Vector3.forward;
            var right = new Vector3(heading.z, 0f, -heading.x);
            float along = 0f, away = 0f;
            for (int m = 1; m <= n; m++)
            {
                along += dist / ArcFlight - (ArcBackRo - 2f * ArcBackRo / ArcFlight * m);
                away += ArcBowRo - 2f * ArcBowRo / ArcFlight * (m - 1);
            }
            float angle = (k * ArcSteps[hits - 1] + (hits == 1 ? 0f : -90f)) * Mathf.Deg2Rad;
            float height = (ArcRiseRo - away * Mathf.Cos(angle)) * Ro + (dist > 1e-3f ? drop * along / dist : 0f);
            return otherBirth + heading * (along * Ro) + right * (away * Mathf.Sin(angle) * Ro) + Vector3.up * height;
        }

        static List<Quad> Heads(List<Quad> quads) => quads.FindAll(q => q.Color.a >= ArcAlpha - 1);

        [Test]
        public void ArcPerHit_LaunchesOneObjectPerHit_FR13()
        {
            BindArc(3);
            Assert.IsTrue(procedure.UsesHitsOf(asset));
            Assert.AreEqual((ArcFirst + 2 * ArcEvery + ArcFlight) * settings.ProcedureTickSeconds, lengthSeconds, 1e-4f);
            Assert.IsEmpty(Draw(ArcFirst - 1));
            for (int hit = 0; hit < 3; hit++)
            {
                int born = ArcFirst + ArcEvery * hit;
                Assert.AreEqual(hit, Heads(Draw(born - 1)).Count, "antes do golpe " + hit);
                var heads = Heads(Draw(born));
                Assert.AreEqual(hit + 1, heads.Count, "no golpe " + hit);
                Assert.IsTrue(heads.Exists(q => Vector3.Distance(q.Pivot, ArcPlace(hit + 1, 1)) < 1e-3f), "nasce o golpe " + hit);
            }
        }

        [Test]
        public void ArcPerHit_LeavesOtherBirthAndArrivesAtAnchorBirth_FR13()
        {
            BindArc(1);
            for (int n = 1; n <= ArcFlight; n++)
                AssertNear(ArcPlace(1, n), Heads(Draw(ArcFirst + n - 1))[0].Pivot, 1e-3f, "n " + n);

            var rise = Vector3.up * (ArcRiseRo * Ro);
            var start = Heads(Draw(ArcFirst))[0].Pivot;
            Assert.LessOrEqual(Vector3.Distance(otherBirth + rise, start), 6f * Ro, "sai do conjurador");
            var end = Heads(Draw(ArcFirst + ArcFlight - 1))[0].Pivot;
            Assert.LessOrEqual(Vector3.Distance(anchorBirth + rise, end), 6f * Ro, "chega ao alvo");
            Assert.IsEmpty(Draw(ArcFirst + ArcFlight), "objeto e rastro somem juntos");
        }

        [Test]
        public void ArcPerHit_FansAroundTheLine_FR13()
        {
            for (int count = 1; count <= 7; count++)
            {
                BindArc(count);
                for (int hit = 0; hit < count; hit++)
                {
                    var heads = Heads(Draw(ArcFirst + ArcEvery * hit + 19));
                    var expected = ArcPlace(hit + 1, 20);
                    Assert.AreEqual(1, heads.FindAll(q => Vector3.Distance(q.Pivot, expected) < 1e-3f).Count,
                        count + " golpes, objeto " + hit);
                }
            }

            // Rumo +x: a direita é −z. Com 2 golpes e afastamento negativo, o primeiro abre à esquerda e o segundo à direita.
            BindArc(2, headingDegrees: 90f, drop: 0f);
            Assert.Greater(Heads(Draw(ArcFirst + 19))[0].Pivot.z - otherBirth.z, 0.1f);
            var both = Heads(Draw(ArcFirst + ArcEvery + 19));
            Assert.IsTrue(both.Exists(q => q.Pivot.z - otherBirth.z < -0.1f), "o segundo abre para o outro lado");
        }

        [Test]
        public void ArcPerHit_TrailShowsEarlierPositionsFadingAndShrinking_FR13()
        {
            BindArc(1);
            Assert.AreEqual(5, Draw(ArcFirst + 4).Count, "só posições com n >= 1");

            var quads = Draw(ArcFirst + 19);
            Assert.AreEqual(ArcTrail, quads.Count);
            quads.Sort((a, b) => b.Color.a.CompareTo(a.Color.a));
            float full = Vector3.Distance(quads[0].P0, quads[0].P1);
            for (int i = 0; i < ArcTrail; i++)
            {
                AssertNear(ArcPlace(1, 20 - i), quads[i].Pivot, 1e-3f, "rastro " + i);
                Assert.AreEqual(ArcAlpha * (1f - i / (float)ArcTrail), quads[i].Color.a, 1.01f, "alfa " + i);
                Assert.AreEqual(full * (1f - i / (2f * ArcTrail)), Vector3.Distance(quads[i].P0, quads[i].P1), 1e-3f, "escala " + i);
            }
        }

        [Test]
        public void ArcPerHit_HitTickIsLaunchPlusFlight_FR13()
        {
            BindArc(7);
            for (int hit = 0; hit < 7; hit++)
                Assert.AreEqual(ArcFirst + ArcEvery * hit + ArcFlight, procedure.HitTick(asset, hit, Seed), "golpe " + hit);
            Assert.AreEqual(-1, procedure.HitTick(asset, 7, Seed));
            Assert.AreEqual(-1, procedure.HitTick(asset, -1, Seed));
        }

        [Test]
        public void ArcPerHit_MoreHitsThanMaxObjectsDrawsNothing_FR13()
        {
            BindArc(8);
            Assert.Greater(lengthSeconds, 0f);
            for (int tick = 0; tick < 130; tick++) Assert.IsEmpty(Draw(tick), "tick " + tick);
        }

        [Test]
        public void ArcPerHit_MoreThanSevenMaxObjectsIsALayoutProblem_FR13()
        {
            var broken = Track(ScriptableObject.CreateInstance<EffectAsset>());
            broken.Authored = new AuthoredData { Procedure = "arc_per_hit", Params = ArcParams(8), SrcBlend = 5, DstBlend = 6 };
            broken.Textures = new Texture2D[0];
            writer.BeginLayout();
            var layout = new EffectLayoutBuilder(writer, materials, broken, sprites);
            Assert.IsFalse(new ArcPerHitProcedure().Layout(broken, 1, ref layout, out _, out string problem));
            Assert.IsNotEmpty(problem);
        }

        [Test]
        public void ArcPerHit_SamePointHeadsPlusZWithoutDrop_FR13()
        {
            BindArc(1);
            anchorBirth = otherBirth + Vector3.up * 2f;
            AssertNear(ArcPlace(1, 20), Heads(Draw(ArcFirst + 19))[0].Pivot, 1e-3f, "dist 0");
        }

        [Test]
        public void ArcPerHit_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindArc(7);
            AssertSameFrameWritesTheSame(45);
            AssertWriteAllocatesNothing(45);
        }

        // ---- burst (Bash, 16) ----

        const int BurstLife = 40, BurstDisc = 10, BurstRays = 20;
        const float BurstRise = 40f, BurstRadius = 100f, BurstDrag = 60f;

        static BurstParams BashParams(float radius = BurstRadius) => new BurstParams
        {
            LifeTicks = BurstLife, RisePixels = BurstRise, DiscTexture = 0, DiscRadius = radius,
            DiscAlpha = new BurstAlpha { Step = 170f / 6f, Max = 170f, FadeTick = 30 },
            RayTexture = 1, RayCount = BurstRays, RayLength = 20f, RayLengthRandom = 40, RayGrowth = 20f, RayGrowthRandom = 30,
            RayTurnDrag = BurstDrag, RayAlpha = new BurstAlpha { Step = 20f, Max = 200f, FadeTick = 27 },
        };

        void BindBurst(float radius = BurstRadius)
        {
            anchorNow = new Vector3(1f, 2f, 3f);
            anchorBirth = otherNow = otherBirth = new Vector3(-4f, 0f, 1f);      // só a âncora de agora conta
            yaw = 30f;
            Bind(new BurstProcedure(), "burst", BashParams(radius), 6, 2, 1);
        }

        // Um ponto a graus inteiros do centro (em pixels de tela, no plano da câmera), anti-horário.
        Vector3 BurstPoint(float radius, float degrees)
        {
            var view = Frame(0).View;
            float pixel = EffectUnits.GatCell / settings.PixelsPerCell;
            float rad = (int)degrees * Mathf.Deg2Rad;
            return anchorNow + (view.Right * (radius * Mathf.Cos(rad)) + view.Up * (BurstRise + radius * Mathf.Sin(rad))) * pixel;
        }

        // Os alphas do disco e dos raios em cada tick desenhado, como nos testes da referência (burst.rs, bash_burst).
        static int[] BurstDiscAlphas()
        {
            var values = new List<int> { 28, 56, 85, 113, 141 };
            for (int i = 0; i < 25; i++) values.Add(170);
            values.AddRange(new[] { 153, 136, 119, 102, 85, 68, 51, 34, 17 });
            return values.ToArray();
        }

        static int[] BurstRayAlphas()
        {
            var values = new List<int>();
            for (int step = 1; step <= 10; step++) values.Add(20 * step);
            for (int i = 0; i < 17; i++) values.Add(200);
            values.AddRange(new[] { 184, 169, 153, 138, 123, 107, 92, 76, 61, 46, 30, 15 });
            return values.ToArray();
        }

        [Test]
        public void Burst_DrawsTheDiscAndTwentyRaysWhileTheyLive_FR10()
        {
            BindBurst();
            Assert.IsFalse(procedure.UsesHitsOf(asset));
            Assert.AreEqual(-1, procedure.HitTick(asset, 0, Seed));
            Assert.AreEqual(BurstLife * settings.ProcedureTickSeconds, lengthSeconds, 1e-4f);
            for (int tick = 0; tick < BurstLife - 1; tick++)
            {
                var quads = Draw(tick);
                Assert.AreEqual(BurstDisc, With(quads, asset.Textures[0]).Count, "disco no tick " + tick);
                Assert.AreEqual(BurstRays, With(quads, asset.Textures[1]).Count, "raios no tick " + tick);
            }
            Assert.IsEmpty(Draw(BurstLife - 1), "alpha zero no último tick");
            Assert.IsEmpty(Draw(BurstLife), "depois da vida");

            BindBurst(0f);
            Assert.AreEqual(BurstRays, Draw(5).Count, "sem raio de disco, só os raios");
        }

        [Test]
        public void Burst_MatchesTheReferenceSimulationTickByTick_FR10()
        {
            BindBurst();
            var parameters = (BurstParams)asset.Authored.Params;
            var rays = new BurstProcedure.Ray[BurstRays];
            var angles = new double[BurstRays];
            var turns = new double[BurstRays];
            var lengths = new double[BurstRays];
            for (int i = 0; i < BurstRays; i++)
            {
                rays[i] = BurstProcedure.RayOf(parameters, Seed, i);
                Assert.That(rays[i].Angle, Is.InRange(0f, 359f));
                Assert.That(rays[i].Turn, Is.InRange(1f - 1e-4f, 6.9f + 1e-4f));
                Assert.That(rays[i].Half, Is.InRange(0.5f - 1e-4f, 2.9f + 1e-4f));
                Assert.That(rays[i].Length, Is.InRange(20f, 59f));
                Assert.That(rays[i].Growth, Is.InRange(2f - 1e-4f, 4.9f + 1e-4f));
                angles[i] = rays[i].Angle;
                turns[i] = rays[i].Turn;
                lengths[i] = rays[i].Length;
            }

            int[] discAlphas = BurstDiscAlphas(), rayAlphas = BurstRayAlphas();
            for (int tick = 0; tick < BurstLife - 1; tick++)
            {
                var quads = Draw(tick);
                var disc = With(quads, asset.Textures[0]);
                var drawn = With(quads, asset.Textures[1]);
                for (int i = 0; i < BurstDisc; i++)
                {
                    Assert.AreEqual(discAlphas[tick], disc[i].Color.a, "alpha do disco no tick " + tick);
                    AssertNear(BurstPoint(0f, 0f), disc[i].P0, 1e-4f, "centro do disco");
                    AssertNear(BurstPoint(BurstRadius, 36f * (i + 1)), disc[i].P1, 1e-4f, "borda do disco " + i);
                    AssertNear(BurstPoint(BurstRadius, 36f * i), disc[i].P2, 1e-4f, "borda do disco " + i);
                }
                for (int i = 0; i < BurstRays; i++)
                {
                    turns[i] -= rays[i].Turn / (double)BurstDrag;   // o giro perde antes de cada passo
                    angles[i] += turns[i];
                    lengths[i] += rays[i].Growth;
                    Assert.AreEqual(rayAlphas[tick], drawn[i].Color.a, "alpha do raio no tick " + tick);
                    AssertNear(BurstPoint(0f, 0f), drawn[i].P0, 1e-4f, "centro do raio");
                    string where = "raio " + i + " tick " + tick;
                    AssertRayEnd((float)lengths[i], (float)angles[i] - rays[i].Half, drawn[i].P1, where);
                    AssertRayEnd((float)lengths[i], (float)angles[i] + rays[i].Half, drawn[i].P2, where);
                }
            }
        }

        // O ângulo é truncado ao grau: quando a soma passo a passo cai a menos de 0,01° de um grau inteiro, o arredondamento
        // em float da forma fechada pode ficar de qualquer um dos dois lados.
        void AssertRayEnd(float length, float degrees, Vector3 actual, string message)
        {
            float nearest = Mathf.Round(degrees);
            if (Mathf.Abs(degrees - nearest) >= 1e-2f)
            {
                AssertNear(BurstPoint(length, degrees), actual, 1e-3f, message);
                return;
            }
            float miss = Mathf.Min(Vector3.Distance(BurstPoint(length, nearest), actual),
                Vector3.Distance(BurstPoint(length, nearest - 1f), actual));
            Assert.LessOrEqual(miss, 1e-3f, message);
        }

        [Test]
        public void Burst_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindBurst();
            AssertSameFrameWritesTheSame(20);
            AssertWriteAllocatesNothing(20);
        }

        // ---- performer_cones (músicas e danças, 841 a 845) ----

        const int ConeLife = 119, ConeQuads = 4 * 20;
        const float ConeRadius = 4.3f, ConeHeight = 23f;
        static readonly float[] ConeStarts = { 180f, 270f, 0f, 90f }, ConeLeans = { 75f, 63f, 52f, 40f };
        static readonly Color ConeColor = new Color(0f, 1f, 0f);

        static PerformerConesParams ConeParams() => new PerformerConesParams
        {
            LifeTicks = ConeLife, FadeAge = 74, FirstTexture = 0, TextureCount = 27, Radius = ConeRadius, Height = ConeHeight,
            Color = ConeColor, Strength = 2f,
            Cones = new[]
            {
                new PerformerCone { StartDegrees = 180f, LeanDegrees = 75f, WaveSpeed = 1, WavePhaseDegrees = 0f },
                new PerformerCone { StartDegrees = 270f, LeanDegrees = 63f, WaveSpeed = 1, WavePhaseDegrees = 90f },
                new PerformerCone { StartDegrees = 0f, LeanDegrees = 52f, WaveSpeed = 2, WavePhaseDegrees = 180f },
                new PerformerCone { StartDegrees = 90f, LeanDegrees = 40f, WaveSpeed = 2, WavePhaseDegrees = 270f },
            },
        };

        void BindCones()
        {
            anchorNow = new Vector3(1f, 2f, 3f);
            anchorBirth = otherNow = otherBirth = new Vector3(-4f, 0f, 1f);      // só a âncora de agora conta
            Bind(new PerformerConesProcedure(), "performer_cones", ConeParams(), 6, 27, 1);
        }

        [Test]
        public void PerformerCones_DrawFourConesInTwoLayersWithTheReferenceAlpha_FR10()
        {
            BindCones();
            Assert.IsFalse(procedure.UsesHitsOf(asset));
            Assert.AreEqual(-1, procedure.HitTick(asset, 0, Seed));
            Assert.AreEqual(ConeLife * settings.ProcedureTickSeconds, lengthSeconds, 1e-4f);

            // Alphas da referência (songs.rs): a camada branca e a somada, com o dobro e no máximo 255.
            foreach (var (tick, white, glow) in new[] { (0, 3, 6), (28, 87, 174), (73, 87, 174), (74, 85, 170), (116, 1, 2) })
            {
                var quads = Draw(tick);
                Assert.AreEqual(2 * ConeQuads, quads.Count, "tick " + tick);
                Assert.IsTrue(quads.TrueForAll(q => q.Texture == asset.Textures[(tick + 1) % 27]), "bolha do tick " + tick);
                for (int i = 0; i < ConeQuads; i++)
                {
                    Assert.AreEqual(new Color32(255, 255, 255, (byte)white), quads[i].Color, "branca no tick " + tick);
                    Assert.AreEqual(new Color32(0, 255, 0, (byte)glow), quads[ConeQuads + i].Color, "somada no tick " + tick);
                }
            }
            Assert.IsEmpty(Draw(117), "alpha zero");
            Assert.IsEmpty(Draw(ConeLife), "depois da vida");
        }

        [Test]
        public void PerformerCones_TurnPulseAndWaveAroundAnchorNow_FR10()
        {
            BindCones();
            foreach (int tick in new[] { 0, 33, 90 })
            {
                var quads = Draw(tick);
                int age = tick + 1;
                for (int k = 0; k < 4; k++)
                {
                    float turn = (ConeStarts[k] + 3f * age) % 360f;
                    float radius = ConeRadius + Mathf.Sin(turn * Mathf.Deg2Rad);
                    int rim = k < 2 ? (age + 90 * k) % 360 : 2 * (age + 45 * k) % 360;
                    Func<int, float> height = s => Mathf.Sin(9f * s * Mathf.Deg2Rad) * ConeHeight * 0.3f
                        * Mathf.Sin(rim * Mathf.Deg2Rad) + ConeHeight;
                    // songs.rs mede o ângulo de +x para +z; o AssertSegment, de +z para +x: 90° menos o ângulo.
                    for (int s = 0; s < 20; s++)
                        AssertSegment(quads[k * 20 + s], s, -360f, 90f - turn, radius, ConeLeans[k], height,
                            "cone " + k + " no tick " + tick);
                }
            }
        }

        [Test]
        public void PerformerCones_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindCones();
            AssertSameFrameWritesTheSame(40);
            AssertWriteAllocatesNothing(40);
        }

        // ---- spike_line (Frost Diver: a linha 27 e os espinhos no alvo 28) ----

        static SpikeLineParams LineParams() => new SpikeLineParams
        {
            Texture = 0, LengthTicks = 150, FirstRo = 5f, StepRo = 2f, ReachRo = 2.5f, LifeTicks = 40, FadeTicks = 10,
            Alpha = 254, DepthRo = 30f, SpeedRo = 3f, SpeedChangeRo = -0.15f, StopAge = 20,
            AroundRo = Fixed(0.5f), HalfRo = Fixed(0.6f), HeightRo = Fixed(15f), PitchDegrees = Fixed(90f),
        };

        static EffectRange Fixed(float value) => new EffectRange { Min = value, Max = value };

        // A âncora (alvo) a 45 unidades RO da outra ponta (conjurador), no eixo +z.
        void BindLine(float distanceRo = 45f)
        {
            otherBirth = new Vector3(1f, 2f, 3f);
            anchorBirth = otherBirth + new Vector3(0f, 0f, distanceRo * Ro);
            anchorNow = otherNow = new Vector3(-9f, 0f, -9f);      // só as pontas ao nascer contam
            Bind(new SpikeLineProcedure(), "spike_line", LineParams(), 6, 1, 1);
        }

        // As quatro faces de um espinho dividem o ápice (P0 = P1); a base é o centro dos cantos.
        static Vector3 SpikeBase(List<Quad> quads, int spike)
        {
            var sum = Vector3.zero;
            for (int f = 0; f < 4; f++) sum += quads[spike * 4 + f].P2 + quads[spike * 4 + f].P3;
            return sum / 8f;
        }

        [Test]
        public void SpikeLine_LaysOneSpikeATickFromTheOtherEndToTheAnchor_FR10()
        {
            BindLine();
            Assert.IsFalse(procedure.UsesHitsOf(asset));
            Assert.AreEqual(-1, procedure.HitTick(asset, 0, Seed));
            Assert.AreEqual(150 * settings.ProcedureTickSeconds, lengthSeconds, 1e-4f);

            for (int tick = 0; tick < 20; tick++) Assert.AreEqual(4 * (tick + 1), Draw(tick).Count, "tick " + tick);
            var quads = Draw(25);
            Assert.AreEqual(4 * 20, quads.Count, "a linha acaba no espinho 43 unidades adiante");

            // O rumo é o grau inteiro anterior (179° para +z); cada base fica 0,5 unidade fora do ponto, 30 abaixo e já subida.
            var way = new Vector3(Mathf.Sin(179f * Mathf.Deg2Rad), 0f, -Mathf.Cos(179f * Mathf.Deg2Rad));
            for (int i = 0; i < 20; i++)
            {
                var foot = SpikeBase(quads, i);
                var point = otherBirth + way * ((5f + 2f * i) * Ro);
                Assert.AreEqual(0.5f * Ro, new Vector2(foot.x - point.x, foot.z - point.z).magnitude, 1e-4f, "espinho " + i);
                int moved = Mathf.Min(25 - i + 1, 21);
                float rise = 3f * moved - 0.15f * moved * (moved + 1) * 0.5f;
                Assert.AreEqual(otherBirth.y + (rise - 30f) * Ro, foot.y, 1e-4f, "altura do espinho " + i);
                Assert.AreEqual(15f * Ro, quads[i * 4].P0.y - foot.y, 1e-4f, "em pé com inclinação 90");
                Assert.AreEqual(quads[i * 4].P0, quads[i * 4].P1);
            }
        }

        [Test]
        public void SpikeLine_EachSpikeRisesThenFadesOverItsLastTicks_FR10()
        {
            BindLine();
            float ground = otherBirth.y - 30f * Ro;
            foreach (var (tick, rise, alpha) in new[] { (0, 2.85f, 254), (20, 28.35f, 254), (29, 28.35f, 254), (35, 28.35f, 101) })
            {
                var quads = Draw(tick);
                Assert.AreEqual(ground + rise * Ro, SpikeBase(quads, 0).y, 1e-4f, "tick " + tick);
                Assert.AreEqual(alpha, quads[0].Color.a, 1.0, "tick " + tick);
            }
            Assert.AreEqual(4 * 19, Draw(39).Count, "o primeiro espinho acabou");
            Assert.IsEmpty(Draw(58), "o último acabou");
            Assert.IsEmpty(Draw(150), "depois da duração");
        }

        [Test]
        public void SpikeLine_NeverRunsPastTheAnchor_FR10()
        {
            BindLine(0f);
            Assert.AreEqual(4, Draw(20).Count, "conjurador sobre o alvo: um espinho");

            // Rumo de 180,99° a 80 unidades: o desvio de quase 2° passa a mais de 2,5 da âncora, e a linha para na altura dela,
            // com 39 espinhos (o último, 81 unidades adiante).
            BindLine();
            float bearing = 180.99f * Mathf.Deg2Rad;
            anchorBirth = otherBirth + new Vector3(Mathf.Sin(bearing), 0f, -Mathf.Cos(bearing)) * (80f * Ro);
            Assert.AreEqual(4 * 39, Draw(38).Count);
            Assert.AreEqual(4 * 32, Draw(45).Count, "nenhum espinho novo depois do 39º");
        }

        [Test]
        public void SpikeLine_ClusterRaisesAllItsSpikesAtOnceOnTheAnchor_FR10()
        {
            var p = LineParams();
            p.LengthTicks = 40;
            p.ClusterCount = 8;
            p.Alpha = 200;
            p.AroundRo = new EffectRange { Min = 0.1f, Max = 0.4f };
            anchorBirth = new Vector3(2f, 1f, -3f);
            anchorNow = otherNow = otherBirth = new Vector3(-9f, 0f, -9f);
            Bind(new SpikeLineProcedure(), "spike_line", p, 6, 1, 1);

            var quads = Draw(0);
            Assert.AreEqual(4 * 8, quads.Count);
            for (int i = 0; i < 8; i++)
            {
                var foot = SpikeBase(quads, i);
                float away = new Vector2(foot.x - anchorBirth.x, foot.z - anchorBirth.z).magnitude;
                Assert.That(away, Is.InRange(0.1f * Ro - 1e-4f, 0.4f * Ro + 1e-4f), "espinho " + i);
            }
            Assert.AreEqual(200, quads[0].Color.a, 1.0);
            Assert.IsEmpty(Draw(40), "depois da vida");
        }

        [Test]
        public void SpikeLine_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindLine();
            AssertSameFrameWritesTheSame(15);
            AssertWriteAllocatesNothing(15);
        }

        // ---- layered_parts (SPEC-0014 FR-10, D33: 11, 17, 18, 21, 38 e 309; valores e números dos testes de first.rs) ----

        static LayeredAlpha Envelope(float step, float max, int riseTicks, int fallFrom, float fallStep)
            => new LayeredAlpha { Step = step, Max = max, RiseTicks = riseTicks, FallFrom = fallFrom, FallStep = fallStep };

        static LayeredPart Part(LayeredPartKind kind, int texture, int life, LayeredAlpha alpha) => new LayeredPart
        {
            Kind = kind, Texture = texture, Count = 1, LifeTicks = life, Alpha = alpha, Color = Color.white,
        };

        void BindLayered(int length, bool follows, int textures, params LayeredPart[] parts)
        {
            anchorNow = new Vector3(1f, 2f, 3f);
            anchorBirth = new Vector3(-4f, 0.5f, 1f);
            otherNow = otherBirth = new Vector3(9f, 0f, 9f);
            Bind(new LayeredPartsProcedure(), "layered_parts",
                new LayeredPartsParams { LengthTicks = length, FollowsAnchor = follows, Parts = parts }, 6, textures, 1);
        }

        float Pixel => EffectUnits.GatCell / settings.PixelsPerCell;

        // Um ponto em pixels de tela a partir da âncora, com y para cima.
        Vector2 OnScreen(Vector3 point, Vector3 anchor)
        {
            var view = Frame(0).View;
            var d = point - anchor;
            return new Vector2(Vector3.Dot(d, view.Right), Vector3.Dot(d, view.Up)) / Pixel;
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // Endure (11): a crista e os riscos chapados na tela, seguindo a âncora.
        static LayeredPart[] EndureParts()
        {
            var crest = Part(LayeredPartKind.Billboard, 0, 80, Envelope(12.7f, 254f, 20, 53, 254f / 26f));
            crest.Overlay = crest.Screen = true;
            crest.Lift = 20f;
            crest.Half = new Vector2(150f, 150f);
            crest.HalfSpeed = -5f;
            crest.HalfCurve = 1f / 18f;
            crest.HalfTicks = 45;
            var streaks = Part(LayeredPartKind.Streaks, 1, 40, Envelope(12.7f, 254f, 20, 26, 19.54f));
            streaks.EveryTicks = 1;
            streaks.LastTick = 40;
            streaks.Overlay = streaks.Screen = true;
            streaks.Lift = 20f;
            streaks.Width = Fixed(1f);
            streaks.Length = Fixed(40f);
            streaks.Distance = Fixed(100f);
            streaks.DistanceSpeed = -4f;
            streaks.DistanceCurve = 0.05f;
            return new[] { crest, streaks };
        }

        [Test]
        public void LayeredParts_ScreenCrestShrinksAndFadesAsTheReference_FR10()
        {
            BindLayered(80, true, 2, EndureParts());
            Assert.IsFalse(procedure.UsesHitsOf(asset));
            Assert.AreEqual(-1, procedure.HitTick(asset, 0, Seed));
            Assert.AreEqual(80 * settings.ProcedureTickSeconds, lengthSeconds, 1e-4f);

            // Meia largura 145,11, 140,33 e 40 a partir de a = 44; alpha 12, 254 de 19 a 53, 244 em 54, 9 em 78; 79 desenhos.
            foreach (var (tick, half, alpha) in new[] { (0, 145.11f, 12), (1, 140.33f, 25), (19, 73.33f, 254), (44, 40f, 254),
                         (45, 40f, 254), (53, 40f, 254), (54, 40f, 244), (78, 40f, 9) })
            {
                var crest = With(Draw(tick), asset.Textures[0]);
                Assert.AreEqual(1, crest.Count, "tick " + tick);
                var q = crest[0];
                Assert.AreEqual(half, OnScreen(q.P1, q.P0).x / 2f, 0.01f, "meia largura no tick " + tick);
                Assert.AreEqual(half, OnScreen(q.P0, q.P3).y / 2f, 0.01f, "meia altura no tick " + tick);
                Assert.AreEqual(alpha, q.Color.a, "alpha no tick " + tick);
                var center = OnScreen(q.Center, anchorNow);
                Assert.AreEqual(0f, center.x, 1e-3f);
                Assert.AreEqual(20f, center.y, 1e-3f, "20 pixels acima dos pés de agora");
            }
            Assert.IsEmpty(With(Draw(79), asset.Textures[0]), "o fim do efeito corta a vida");
        }

        [Test]
        public void LayeredParts_ScreenStreaksCloseInRadiallyAsTheReference_FR10()
        {
            BindLayered(80, true, 2, EndureParts());
            foreach (int tick in new[] { 0, 10, 20 })
                Assert.AreEqual(tick + 1, With(Draw(tick), asset.Textures[1]).Count, "um risco por tick, tick " + tick);

            // O risco nascido em 0: raio d − 4n + 0,05 n(n + 1) com d = 100; alpha 254 em 19 e 26, 234 em 27.
            foreach (var (tick, radius, alpha) in new[] { (0, 96.1f, 12), (19, 41f, 254), (26, 29.8f, 254), (27, 28.6f, 234) })
            {
                var q = With(Draw(tick), asset.Textures[1])[0];
                var center = OnScreen(q.Center, anchorNow) - new Vector2(0f, 20f);
                Assert.AreEqual(radius, center.magnitude, 0.01f, "raio no tick " + tick);
                Assert.AreEqual(alpha, q.Color.a, "alpha no tick " + tick);
                // o comprimento é radial, com o topo (v 1) para fora
                var along = OnScreen((q.P0 + q.P1) * 0.5f, anchorNow) - OnScreen((q.P2 + q.P3) * 0.5f, anchorNow);
                Assert.AreEqual(80f, along.magnitude, 0.01f, "comprimento no tick " + tick);
                Assert.AreEqual(1f, Vector2.Dot(along.normalized, center.normalized), 1e-3f, "radial no tick " + tick);
            }
        }

        // Magnum Break (17): dois anéis por cima da cena e a cúpula que gira, onde a âncora nasceu.
        static LayeredPart[] MagnumParts()
        {
            var alpha = Envelope(16.93f, 254f, 15, 14, 16.93f);
            var ring = Part(LayeredPartKind.GroundRing, 0, 30, alpha);
            ring.Overlay = true;
            ring.RadiusSpeed = 1.75f;
            ring.RadiusCurve = -0.0145833f;
            ring.MaxWidth = 12f;
            ring.Segments = 10;
            var dome = Part(LayeredPartKind.Dome, 1, 30, alpha);
            dome.RadiusSpeed = 1.15f;
            dome.RadiusCurve = -0.0095833f;
            dome.Rows = 5;
            dome.Segments = 10;
            dome.TurnPerTick = 3f;
            return new[] { ring, ring, dome };
        }

        [Test]
        public void LayeredParts_GroundRingsGrowAsTheReference_FR10()
        {
            BindLayered(30, false, 2, MagnumParts());
            foreach (var (tick, alpha) in new[] { (0, 16), (14, 253), (15, 237), (28, 16) })
            {
                var quads = Draw(tick);
                Assert.AreEqual(20, With(quads, asset.Textures[0]).Count, "dois anéis de 10 setores no tick " + tick);
                Assert.AreEqual(50, With(quads, asset.Textures[1]).Count, "5 × 10 células no tick " + tick);
                Assert.IsTrue(quads.TrueForAll(q => q.Color.a == alpha), "alpha no tick " + tick);
            }
            Assert.IsEmpty(Draw(29), "29 desenhos");

            // R 1,721 em a = 0, 11,433 em 6, 25,29 em 16, 38,06 em 28; disco até 6, 12 de largura a partir de 7.
            foreach (var (tick, outer) in new[] { (0, 1.721f), (6, 11.433f), (16, 25.29f), (28, 38.06f) })
            {
                var ring = With(Draw(tick), asset.Textures[0]);
                Assert.AreEqual(outer, Flat(ring[0].P2, anchorBirth) / Ro, 0.01f, "raio de fora no tick " + tick);
                Assert.AreEqual(anchorBirth.y, ring[0].P2.y, 1e-5f, "deitado nos pés de quando nasceu");
            }
            Assert.Less(Flat(With(Draw(6), asset.Textures[0])[0].P0, anchorBirth), 1e-3f);
            var seven = With(Draw(7), asset.Textures[0])[0];
            Assert.AreEqual(Flat(seven.P3, anchorBirth) / Ro - 12f, Flat(seven.P0, anchorBirth) / Ro, 0.01f);
        }

        [Test]
        public void LayeredParts_DomeGrowsAndTurnsAsTheReference_FR10()
        {
            BindLayered(30, false, 2, MagnumParts());
            // Raio 1,131 em a = 0 e 25,01 em 28; o polo de baixo é um furo de 1°.
            foreach (var (tick, radius) in new[] { (0, 1.131f), (28, 25.01f) })
            {
                var dome = With(Draw(tick), asset.Textures[1]);
                float widest = 0f, lowest = float.MaxValue;
                foreach (var q in dome)
                    foreach (var p in Corners(q))
                    {
                        widest = Mathf.Max(widest, Vector3.Distance(p, anchorBirth) / Ro);
                        lowest = Mathf.Min(lowest, (p.y - anchorBirth.y) / Ro);
                    }
                Assert.AreEqual(radius, widest, 0.01f, "raio no tick " + tick);
                Assert.AreEqual(-radius * Mathf.Sin(89f * Mathf.Deg2Rad), lowest, 0.01f, "polo no tick " + tick);
            }
            // Gira 3(a + 1)°: o primeiro ponto da segunda linha a 3° em a = 0 e 30° em 9 (rumo da referência: +x de −z).
            foreach (var (tick, yaw) in new[] { (0, 3f), (9, 30f) })
            {
                var p = With(Draw(tick), asset.Textures[1])[10].P0 - anchorBirth;
                Assert.AreEqual(yaw, Mathf.Atan2(p.x, -p.z) * Mathf.Rad2Deg, 0.01f, "giro no tick " + tick);
            }
        }

        // Steal (18): fagulhas que correm, sobem, caem e quicam; os valores fixos são os de rand = 0 da referência, sem a
        // inclinação (o raio no chão fica d + corrida, seja qual for o rumo sorteado).
        static LayeredPart Sparks()
        {
            var sparks = Part(LayeredPartKind.Particles, 0, 50, Envelope(0f, 254f, 0, 33, 15.875f));
            sparks.SpriteName = "particle1";
            sparks.Count = 10;
            sparks.Lift = 10f;
            sparks.Around = Fixed(4f);
            sparks.Tilt = Fixed(0f);
            sparks.Run = Fixed(0.5f);
            sparks.Rise = Fixed(0.6f);
            sparks.Scale = Fixed(1f);
            sparks.RunDragTicks = 100f;
            sparks.RiseDragTicks = 25f;
            sparks.Bounce = 1.5f;
            sparks.ShrinkTicks = 50f;
            return sparks;
        }

        [Test]
        public void LayeredParts_ParticlesRunRiseAndFadeAsTheReference_FR10()
        {
            BindLayered(50, false, 0, Sparks());
            Assert.AreEqual(10, Draw(0).Count);
            // n = 25: subida 0,6 n (1 − (n + 1)/50) = 7,2 sobre a altura 10; corrida 0,5 (n − n(n + 1)/200) = 10,875 além de 4.
            foreach (var q in Draw(24))
            {
                Assert.AreEqual(17.2f, (q.Pivot.y - anchorBirth.y) / Ro, 1e-3f, "altura");
                Assert.AreEqual(14.875f, Flat(q.Pivot, anchorBirth) / Ro, 1e-3f, "corrida");
            }
            foreach (var (tick, alpha) in new[] { (33, 254), (34, 238), (48, 15) })
                Assert.IsTrue(Draw(tick).TrueForAll(q => q.Color.a == alpha), "alpha no tick " + tick);
            Assert.IsEmpty(Draw(49), "vida cortada pelo fim do efeito");
        }

        [Test]
        public void LayeredParts_ParticlesBounceOffTheFeetAndRiseByTheirDrag_FR10()
        {
            var bounce = Sparks();
            bounce.Lift = 0.5f;
            bounce.Rise = Fixed(-1f);
            bounce.RiseDragTicks = 0f;
            BindLayered(50, false, 0, bounce);
            Assert.AreEqual(-0.5f, (Draw(0)[0].Pivot.y - anchorBirth.y) / Ro, 1e-4f, "desce abaixo dos pés");
            Assert.AreEqual(-0.5f + 1f / 1.5f, (Draw(1)[0].Pivot.y - anchorBirth.y) / Ro, 1e-4f, "quica com 1/1,5 da velocidade");

            // Detoxify (21): subida v0 (n − n(n + 1)/160) com v0 0,3: 8,775 em n = 39; a cada 5 ticks.
            var rise = Part(LayeredPartKind.Particles, 0, 40, Envelope(25.4f, 254f, 10, 31, 31.75f));
            rise.SpriteName = "particle1";
            rise.EveryTicks = 5;
            rise.LastTick = 60;
            rise.Around = Fixed(2f);
            rise.Rise = Fixed(0.3f);
            rise.RiseDragTicks = 80f;
            rise.Scale = Fixed(0.4f);
            BindLayered(100, false, 0, rise);
            var drawn = Draw(38);
            Assert.AreEqual(8, drawn.Count, "nascidos em 0, 5 … 35");
            Assert.AreEqual(8.775f, (drawn[0].Pivot.y - anchorBirth.y) / Ro, 1e-3f);
            Assert.AreEqual(2f, Flat(drawn[0].Pivot, anchorBirth) / Ro, 1e-3f, "não corre");
        }

        // Chutar Areia (310; first.rs SPRINKLE_SAND): partículas sem sprite, quadrados de textura voltados à câmera que nascem
        // em 10 ticks, sobem, derivam e giram; alpha +15 por tick até 135 e −3 por tick depois (sparkle_alpha).
        static LayeredPart Sand()
        {
            var sand = Part(LayeredPartKind.Particles, 0, 53, Envelope(15f, 135f, 9, 8, 3f));
            sand.FirstTick = 2;
            sand.EveryTicks = 1;
            sand.LastTick = 11;
            sand.Count = 8;
            sand.Color = new Color32(0xFA, 0xFA, 0x96, 0xFF);
            sand.Additive = true;
            sand.Around = Fixed(0f);
            sand.Tilt = Fixed(0f);
            sand.Run = Fixed(0.05f);
            sand.Rise = Fixed(0.3f);
            sand.Scale = Fixed(0.25f);
            sand.SpinPerTick = -5f;
            return sand;
        }

        [Test]
        public void LayeredParts_TextureParticlesRiseDriftAndFadeLikeTheSand_FR10()
        {
            BindLayered(300, false, 1, Sand());
            Assert.IsEmpty(Draw(1), "nada antes do tick 2");
            var first = Draw(2);
            Assert.AreEqual(8, first.Count, "oito nascem no tick 2");
            Assert.IsTrue(first.TrueForAll(q => q.Texture == asset.Textures[0]), "a textura da parte, sem sprite");
            Assert.AreEqual(new Color32(0xFA, 0xFA, 0x96, 15), first[0].Color);
            Assert.AreEqual(2f * 0.25f * Ro, Vector3.Distance(first[0].P0, first[0].P1), 1e-4f, "lado = 2 × Scale em unidades RO");

            // Os nascidos no tick 2, no tick 20: idade 18, 19 passos; alpha 135 − 3 × 10; altura 0,3 × 19; deriva 0,05 × 19.
            var drawn = Draw(20);
            Assert.AreEqual(80, drawn.Count, "todos nascidos");
            var oldest = drawn.FindAll(q => q.Color.a == 105);
            Assert.AreEqual(8, oldest.Count);
            foreach (var q in oldest)
            {
                Assert.AreEqual(5.7f, (q.Pivot.y - anchorBirth.y) / Ro, 1e-3f, "altura");
                Assert.AreEqual(0.95f, Flat(q.Pivot, anchorBirth) / Ro, 1e-3f, "deriva");
            }
            Assert.AreEqual(3, Draw(54).Find(q => Mathf.Abs((q.Pivot.y - anchorBirth.y) / Ro - 15.9f) < 1e-3f).Color.a, "idade 52: alpha 3");
            Assert.AreEqual(72, Draw(55).Count, "os do tick 2 já se foram");
            Assert.IsEmpty(Draw(64));
        }

        [Test]
        public void LayeredParts_TextureParticlesSameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindLayered(300, false, 1, Sand());
            AssertSameFrameWritesTheSame(20);
            AssertWriteAllocatesNothing(20);
        }

        // First Aid (309): um brilho voltado à câmera, 12 acima, que oscila de tamanho.
        [Test]
        public void LayeredParts_WorldBillboardGlowsAsTheReference_FR10()
        {
            var glow = Part(LayeredPartKind.Billboard, 0, 299, Envelope(4f, 80f, 20, 99, 1f));
            glow.Color = new Color32(0x96, 0x96, 0xFA, 0xFF);
            glow.Additive = true;
            glow.Lift = 12f;
            glow.Half = new Vector2(10f, 10f) / Mathf.Sqrt(2f);
            glow.RandomSpin = true;
            glow.Wobble = 0.05f;
            glow.WobbleSpeed = 3f;
            BindLayered(299, false, 1, glow);

            var q = Draw(0)[0];
            AssertNear(anchorBirth + Vector3.up * (12f * Ro), q.Pivot, 1e-4f, "12 acima dos pés de quando nasceu");
            Assert.That(Vector3.Distance(q.P0, q.P2) * 0.5f / Ro, Is.InRange(9.5f - 1e-3f, 10.5f + 1e-3f), "meia diagonal 10 ± 0,5");
            Assert.AreEqual(new Color32(0x96, 0x96, 0xFA, 4), q.Color);
            // alpha 4 por tick até 80 em n = 20, 80 até 100, 79 em 101, 1 em 179, 0 em 180: 179 desenhos visíveis
            foreach (var (n, alpha) in new[] { (20, 80), (100, 80), (101, 79), (179, 1) })
                Assert.AreEqual(alpha, Draw(n - 1)[0].Color.a, "n = " + n);
            int visible = 0;
            for (int tick = 0; tick < 299; tick++) visible += Draw(tick).Count;
            Assert.AreEqual(179, visible);
        }

        // Decrease AGI (38): a placa que desce na tela e as faixas cruzadas que caem.
        static LayeredPart[] DecreaseAgiParts()
        {
            var sign = Part(LayeredPartKind.Billboard, 0, 100, Envelope(13.33f, 200f, 14, 84, 13.33f));
            sign.Overlay = sign.Screen = true;
            sign.Lift = 80f;
            sign.LiftSpeed = -1f;
            sign.LiftCurve = 0.005f;
            sign.Half = new Vector2(40f, 10f);
            var blades = Part(LayeredPartKind.Streaks, 1, 50, Envelope(10f, 200f, 20, 29, 10f));
            blades.Crossed = true;
            blades.EveryTicks = 2;
            blades.LastTick = 50;
            blades.Lift = 20f;
            blades.LiftCurve = -0.0075f;
            blades.Width = Fixed(0.18f);
            blades.Length = Fixed(3f);
            blades.Distance = Fixed(2f);
            return new[] { sign, blades };
        }

        [Test]
        public void LayeredParts_SinkingSignAndFallingCrossedBlades_FR10()
        {
            BindLayered(100, true, 2, DecreaseAgiParts());
            // A placa: 79,01 acima em a = 0, 30,5 em 98; 80 × 20 pixels; alpha 13, 200, 200, 13.
            foreach (var (tick, alpha) in new[] { (0, 13), (14, 200), (84, 200), (98, 13) })
            {
                var q = With(Draw(tick), asset.Textures[0])[0];
                float expected = 80f - (tick + 1) + 0.005f * (tick + 1) * (tick + 2);
                Assert.AreEqual(expected, OnScreen(q.Center, anchorNow).y, 0.01f, "altura no tick " + tick);
                if (tick == 0) Assert.AreEqual(79.01f, expected, 1e-3f);
                if (tick == 98) Assert.AreEqual(30.5f, expected, 1e-3f);
                Assert.AreEqual(80f, OnScreen(q.P1, q.P0).x, 0.01f);
                Assert.AreEqual(20f, OnScreen(q.P0, q.P3).y, 0.01f);
                Assert.AreEqual(alpha, q.Color.a, "alpha no tick " + tick);
            }
            Assert.IsEmpty(With(Draw(99), asset.Textures[0]));

            Assert.AreEqual(2, With(Draw(0), asset.Textures[1]).Count, "duas faixas por risco");
            Assert.AreEqual(4, With(Draw(2), asset.Textures[1]).Count);
            // O risco nascido em 0 cai 0,0075 n(n + 1): topo 20 + 3 − 19,125 em n = 50; a 2 do centro; alpha 10 em 48.
            var blade = With(Draw(48), asset.Textures[1]);
            float top = Mathf.Max(blade[0].P0.y, blade[0].P1.y) - anchorNow.y;
            Assert.AreEqual(20f + 3f - 0.0075f * 49f * 50f, top / Ro, 1e-3f);
            Assert.AreEqual(2f, Flat(blade[0].Center, anchorNow) / Ro, 1e-3f);
            Assert.AreEqual(10, blade[0].Color.a);
            Assert.AreEqual(0.36f, Vector3.Distance(blade[0].P0, blade[0].P1) / Ro, 1e-4f, "largura 2 × 0,18");
            AssertNear(blade[0].Center, blade[1].Center, 1e-5f, "as duas faixas se cruzam");
        }

        // Lock-on (60) e marcador de célula (513): um quadrado deitado nos pés, que gira e muda de cor com a idade.
        static LayeredPart Decal(Color from, Color to, float colorTicks)
        {
            var decal = Part(LayeredPartKind.GroundDecal, 0, 600, Envelope(255f, 255f, 1, 600, 0f));
            decal.Half = new Vector2(7.5f, 7.5f);
            decal.Lift = 0.2f;
            decal.TurnPerTick = 9.6f;
            decal.Color = from;
            decal.ColorB = to;
            decal.ColorTicks = colorTicks;
            return decal;
        }

        [Test]
        public void LayeredParts_GroundDecalLiesOnTheFeetAndTurnsPerTick_FR10()
        {
            BindLayered(600, false, 1, Decal(Color.white, Color.white, 0f));
            foreach (int tick in new[] { 0, 4, 300, 598 })
            {
                var drawn = Draw(tick);
                Assert.AreEqual(1, drawn.Count, "um quadrado no tick " + tick);
                var q = drawn[0];
                Assert.AreEqual(asset.Textures[0], q.Texture);
                AssertNear(anchorBirth + Vector3.up * (0.2f * Ro), q.Center, 1e-4f, "0,2 acima dos pés de quando nasceu, tick " + tick);
                foreach (var p in Corners(q))
                {
                    Assert.AreEqual(anchorBirth.y + 0.2f * Ro, p.y, 1e-5f, "deitado no tick " + tick);
                    Assert.AreEqual(7.5f * Mathf.Sqrt(2f), Flat(p, anchorBirth) / Ro, 1e-3f, "meia diagonal no tick " + tick);
                }
                Assert.AreEqual(15f, Vector3.Distance(q.P0, q.P1) / Ro, 1e-3f, "lado de 15 no tick " + tick);
            }
            // O canto P1 (−h, h) da referência gira 9,6(a + 1)°: rumo −45° + 9,6° em a = 0 e −45° + 48° em 4 (+x de −z).
            foreach (var (tick, bearing) in new[] { (0, -45f + 9.6f), (4, -45f + 48f) })
            {
                var d = Draw(tick)[0].P1 - anchorBirth;
                Assert.AreEqual(bearing, Mathf.Atan2(d.x, -d.z) * Mathf.Rad2Deg, 0.01f, "giro no tick " + tick);
            }
            Assert.IsEmpty(Draw(599), "o fim do efeito corta a vida");
        }

        [Test]
        public void LayeredParts_GroundDecalDrawsBeforeTheUnits_D64()
        {
            // O lock-on e o marcador de célula ficam no chão: as unidades em cima deles os cobrem.
            BindLayered(600, false, 1, Decal(Color.white, Color.white, 0f));
            Draw(0);
            var shared = go.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.AreEqual(settings.BeforeEntitiesQueue, shared[0].renderQueue);
        }

        [Test]
        public void LayeredParts_GroundDecalFollowsTheAnchorWhenAsked_FR10()
        {
            BindLayered(600, true, 1, Decal(Color.white, Color.white, 0f));
            AssertNear(anchorNow + Vector3.up * (0.2f * Ro), Draw(10)[0].Center, 1e-4f, "segue a âncora de agora");
        }

        [Test]
        public void LayeredParts_GroundDecalChangesColourWithAge_FR10()
        {
            // Período de 40 ticks: n = 10 é o pico (ColorB), n = 30 e n = 40 ficam em Color; o alpha da cor multiplica a envoltória.
            BindLayered(600, false, 1, Decal(new Color32(255, 255, 255, 128), new Color32(255, 255, 255, 168), 40f));
            foreach (var (n, alpha) in new[] { (10, 168), (20, 128), (30, 128), (40, 128) })
                Assert.AreEqual(alpha, Draw(n - 1)[0].Color.a, "alpha em n = " + n);

            BindLayered(600, false, 1, Decal(new Color(0f, 1f, 1f), new Color(1f, 0f, 0f), 40f));
            Assert.AreEqual(new Color32(255, 0, 0, 255), Draw(9)[0].Color, "vermelho no pico");
            Assert.AreEqual(new Color32(0, 255, 255, 255), Draw(29)[0].Color, "ciano na meia onda de baixo");
            var mid = Draw(4)[0].Color;                       // n = 5: sen 45°
            Assert.AreEqual(0.7071f * 255f, mid.r, 1f);
            Assert.AreEqual(0.2929f * 255f, mid.g, 1f);
        }

        [Test]
        public void LayeredParts_GroundDecalWithoutSizeIsALayoutProblem_FR10()
        {
            var flat = Decal(Color.white, Color.white, 0f);
            flat.Half = new Vector2(7.5f, 0f);
            asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Kind = EffectKind.Procedural;
            asset.Authored = new AuthoredData
            {
                Procedure = "layered_parts", SrcBlend = 5, DstBlend = 6,
                Params = new LayeredPartsParams { LengthTicks = 600, Parts = new[] { flat } },
            };
            asset.Textures = new[] { Track(new Texture2D(2, 2)) };
            writer.BeginLayout();
            var layout = new EffectLayoutBuilder(writer, materials, asset, sprites);
            Assert.IsFalse(new LayeredPartsProcedure().Layout(asset, 1, ref layout, out _, out string problem));
            StringAssert.Contains("invalid part 0", problem);
        }

        [Test]
        public void LayeredParts_GroundDecalSameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindLayered(600, true, 1, Decal(new Color(0f, 1f, 1f), new Color(1f, 0f, 0f), 37.5f));
            AssertSameFrameWritesTheSame(20);
            AssertWriteAllocatesNothing(20);
        }

        [Test]
        public void LayeredParts_MoreThanOneParticlePartIsALayoutProblem_FR10()
        {
            asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Kind = EffectKind.Procedural;
            asset.Authored = new AuthoredData
            {
                Procedure = "layered_parts", SrcBlend = 5, DstBlend = 6,
                Params = new LayeredPartsParams { LengthTicks = 50, Parts = new[] { Sparks(), Sparks() } },
            };
            asset.Textures = new Texture2D[0];
            writer.BeginLayout();
            var layout = new EffectLayoutBuilder(writer, materials, asset, sprites);
            Assert.IsFalse(new LayeredPartsProcedure().Layout(asset, 1, ref layout, out _, out string problem));
            StringAssert.Contains("particle", problem);
        }

        // Blessing (42; effects.rs BLESSING_*): anjos que são quadros de sprite animados a partir do nascimento, faíscas que
        // pulsam e se afastam subindo, e o brilho deitado nos pés.
        static LayeredPart Angel(int born, float alpha)
        {
            var angel = Part(LayeredPartKind.Billboard, 0, 150, Envelope(alpha, alpha, 1, 130 - born, alpha / 20f));
            angel.SpriteName = "angel";
            angel.FrameMs = 30f;
            angel.FirstTick = born;
            angel.Lift = 25f;
            angel.Scale = Fixed(1f);
            return angel;
        }

        static LayeredPart BlessingSparkles()
        {
            var sparkles = Part(LayeredPartKind.Particles, 0, 80, Envelope(255f, 255f, 1, 80, 0f));
            sparkles.SpriteName = "particle1";
            sparkles.EveryTicks = 4;
            sparkles.LastTick = 148;
            sparkles.Lift = 4.9f;
            sparkles.Around = Fixed(-0.2f);
            sparkles.Tilt = Fixed(0f);
            sparkles.Run = Fixed(0.2f);
            sparkles.Rise = Fixed(0.1f);
            sparkles.Scale = Fixed(1f);
            sparkles.PulseTicks = 20f;
            return sparkles;
        }

        [Test]
        public void LayeredParts_SpriteBillboardAnimatesFromItsBirth_FR10()
        {
            BindLayered(150, true, 0, Angel(3, 200f));
            Assert.IsEmpty(Draw(2), "ainda não nasceu");
            // Quadro ⌊idade × 16 / 30⌋ módulo 3: 0 na idade 0, 1 na idade 2 (32 ms), 2 na idade 4 (64 ms), 0 na idade 6 (96 ms).
            foreach (var (tick, width) in new[] { (3, 1), (5, 2), (7, 3), (9, 1) })
            {
                var drawn = Draw(tick);
                Assert.AreEqual(1, drawn.Count, "um anjo no tick " + tick);
                var q = drawn[0];
                Assert.AreEqual(angelPage, q.Texture);
                AssertNear(anchorNow + Vector3.up * (25f * Ro), q.Pivot, 1e-4f, "25 acima dos pés de agora, tick " + tick);
                Assert.AreEqual(width / 4f, Vector3.Distance(q.P0, q.P1), 1e-4f, "quadro no tick " + tick);
            }
            // Alpha 200 até o tick 130, depois some nos últimos 20 ticks do efeito: 190 em 131, 20 em 148; 149 já não desenha.
            foreach (var (tick, alpha) in new[] { (3, 200), (130, 200), (131, 190), (148, 20) })
                Assert.AreEqual(alpha, Draw(tick)[0].Color.a, "alpha no tick " + tick);
            Assert.IsEmpty(Draw(149));
        }

        [Test]
        public void LayeredParts_PulseScalesTheAlphaAndSparklesDriftOutAndUp_FR10()
        {
            BindLayered(150, true, 0, BlessingSparkles());
            // |sen(180° × a / 20)|: 0 na idade 0 (não desenha), 255 em 10, 180 em 5; deriva 0,2 a e altura 5 + 0,1 a.
            Assert.IsEmpty(Draw(0));
            var first = Draw(10);
            Assert.AreEqual(3, first.Count, "nascidas em 0, 4 e 8");
            var oldest = first.Find(q => Mathf.Abs(Flat(q.Pivot, anchorNow) / Ro - 2f) < 1e-3f);
            Assert.AreEqual(255, oldest.Color.a, "pico do pulso na idade 10");
            Assert.AreEqual(6f, (oldest.Pivot.y - anchorNow.y) / Ro, 1e-3f, "altura 5 + 0,1 × 10");
            var five = Draw(5).Find(q => Mathf.Abs(Flat(q.Pivot, anchorNow) / Ro - 1f) < 1e-3f);
            Assert.AreEqual(180, five.Color.a, 1, "sen 45° na idade 5");
            var thirty = Draw(30).Find(q => Mathf.Abs(Flat(q.Pivot, anchorNow) / Ro - 6f) < 1e-3f);
            Assert.AreEqual(8f, (thirty.Pivot.y - anchorNow.y) / Ro, 1e-3f, "altura na idade 30");
            Assert.IsFalse(Draw(20).Exists(q => Mathf.Abs(Flat(q.Pivot, anchorNow) / Ro - 4f) < 1e-3f), "pulso zero na idade 20");
        }

        [Test]
        public void LayeredParts_SpritePartsDrawEachInItsOwnBatches_FR10()
        {
            var glow = Part(LayeredPartKind.GroundDecal, 0, 150, Envelope(3.3f, 100f, 31, 120, 10f / 3f));
            glow.Half = new Vector2(10f, 10f);
            glow.Lift = 0.2f;
            glow.Overlay = true;
            glow.Color = new Color32(0x20, 0xB0, 0xE8, 0xFF);
            BindLayered(150, true, 1, glow, Angel(0, 200f), Angel(3, 182f), Angel(6, 164f), Angel(9, 146f), BlessingSparkles());

            var drawn = Draw(12);
            Assert.AreEqual(1, With(drawn, asset.Textures[0]).Count, "o brilho");
            Assert.AreEqual(new Color32(0x20, 0xB0, 0xE8, 42), With(drawn, asset.Textures[0])[0].Color, "sobe 3,3 por tick: 42 na idade 12");
            var angels = With(drawn, angelPage);
            Assert.AreEqual(4, angels.Count, "quatro anjos");
            CollectionAssert.AreEquivalent(new byte[] { 200, 182, 164, 146 }, angels.ConvertAll(q => q.Color.a));
            Assert.AreEqual(3, With(drawn, spritePage).Count, "faíscas de idade 12, 8 e 4 (a de idade 0 tem pulso zero)");
        }

        [Test]
        public void LayeredParts_SpriteBillboardOnTheScreenOrWithAnUnknownSpriteIsALayoutProblem_FR10()
        {
            foreach (var (name, screen) in new[] { ("angel", true), ("nothing", false) })
            {
                var angel = Angel(0, 200f);
                angel.SpriteName = name;
                angel.Screen = screen;
                asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
                asset.Kind = EffectKind.Procedural;
                asset.Authored = new AuthoredData
                {
                    Procedure = "layered_parts", SrcBlend = 5, DstBlend = 6,
                    Params = new LayeredPartsParams { LengthTicks = 150, Parts = new[] { angel } },
                };
                asset.Textures = new Texture2D[0];
                writer.BeginLayout();
                var layout = new EffectLayoutBuilder(writer, materials, asset, sprites);
                Assert.IsFalse(new LayeredPartsProcedure().Layout(asset, 1, ref layout, out _, out string problem), name);
                Assert.IsNotNull(problem, name);
            }
        }

        [Test]
        public void LayeredParts_BlessingSameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindLayered(150, true, 0, Angel(0, 200f), Angel(3, 182f), BlessingSparkles());
            AssertSameFrameWritesTheSame(20);
            AssertWriteAllocatesNothing(20);
        }

        [Test]
        public void LayeredParts_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            var parts = new List<LayeredPart>(EndureParts());
            foreach (var part in MagnumParts())
            {
                var moved = part;
                moved.Texture += 2;
                parts.Add(moved);
            }
            parts.Add(Sparks());
            BindLayered(80, true, 4, parts.ToArray());
            AssertSameFrameWritesTheSame(20);
            AssertWriteAllocatesNothing(20);
        }

        // ---- hit_spark (golpe padrão, 0, e escuro, 180; rustnarok effects.rs HitSpark; PLAN-0012 §4.14, D62, D63) ----

        const int HitTicks = 50, HitRingTicks = 10;
        const float HitHeightRo = 10f, HitInnerRo = 5f, HitOuterRo = 10f, HitFunnelRo = 3.5f;

        HitSparkParams HitParams(Color sparkColor) => new HitSparkParams
        {
            LengthTicks = HitTicks, RingTexture = 0, RingTicks = HitRingTicks, RingHeightRo = HitHeightRo,
            RingInnerRo = HitInnerRo, RingOuterRo = HitOuterRo, RingFunnelRo = HitFunnelRo, RingSides = 10,
            SparkSprite = "particle1", SparkColor = sparkColor, SparkScale = new EffectRange { Min = 0.6f, Max = 1.6f },
        };

        // O alvo (âncora) virado para `headingDegrees` ao nascer (D63) e quem golpeia (outra ponta) 90° ao lado, para provar que
        // a outra ponta não conta; as pontas de agora também não (o golpe fica onde nasceu).
        void BindHit(float headingDegrees, bool withFacing = true, Color? sparkColor = null)
        {
            anchorBirth = new Vector3(1f, 2f, 1f);
            float rad = headingDegrees * Mathf.Deg2Rad;               // rumo de bússola: 0 = +z, 90 = +x
            anchorFacing = withFacing ? new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) : Vector2.zero;
            float side = rad + 0.5f * Mathf.PI;
            otherBirth = anchorBirth + new Vector3(Mathf.Sin(side), 0.7f, Mathf.Cos(side)) * Distance;
            anchorNow = anchorBirth + new Vector3(3f, 0f, -2f);
            otherNow = otherBirth + new Vector3(-2f, 0f, 3f);
            Bind(new HitSparkProcedure(), "hit_spark", HitParams(sparkColor ?? Color.white), 6, 1, 1);
        }

        Vector3 HitWay() => anchorFacing.sqrMagnitude > 1e-8f ? new Vector3(anchorFacing.x, 0f, anchorFacing.y) : Vector3.back;

        // A referência: o anel anda 0,7 − 0,035 k no passo k, com um passo dado antes de ser desenhado (ring_travel).
        static float HitRingTravel(int tick)
        {
            float sum = 0f;
            for (int k = 1; k <= Mathf.Min(tick, HitRingTicks - 1) + 1; k++) sum += 0.7f - 0.035f * k;
            return sum;
        }

        // A referência reescrita como simulação por tick (Spark::path): a posição, em RO a partir dos pés, no tick desenhado.
        static Vector3 HitSparkPlace(in HitSparkProcedure.Spark s, int tick)
        {
            var heading = new Vector3(Mathf.Sin(s.Yaw), Mathf.Cos(s.Yaw) * Mathf.Sin(s.Pitch), Mathf.Cos(s.Yaw) * Mathf.Cos(s.Pitch));
            var place = heading * s.Out + Vector3.up * s.Height;
            if (!s.Back)
            {
                float n = tick + 1;
                return place + heading * (s.Speed * (n - n * (n + 1f) / (4f * s.Life)));
            }
            float up = s.Rise;
            for (int step = 1; step <= tick + 1; step++)
            {
                float speed = s.Speed * (1f - 0.5f * step / s.Life);
                up -= 2f * s.Rise / s.Life;
                place += new Vector3(Mathf.Sin(s.Yaw) * speed, up, Mathf.Cos(s.Yaw) * speed);
                if (up < 0f && place.y < 0f) up /= -1.5f;
            }
            return place;
        }

        List<Quad> HitRing(int tick) => With(Draw(tick), asset.Textures[0]);

        [Test]
        public void HitSpark_LastsFiftyTicksWithoutHits_FR13()
        {
            BindHit(30f);
            Assert.AreEqual(HitTicks * settings.ProcedureTickSeconds, lengthSeconds, 1e-5f);
            Assert.IsFalse(procedure.UsesHitsOf(asset));
            Assert.AreEqual(-1, procedure.HitTick(asset, 0, Seed));
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(225f)]
        public void HitSpark_RingStandsAcrossTheWayAndFliesFromTheTargetTheWayItFaces_FR13(float heading)
        {
            BindHit(heading);
            var way = HitWay();
            foreach (int tick in new[] { 0, 3, 8 })              // no tick 9 o alpha já é 0
            {
                var ring = HitRing(tick);
                Assert.AreEqual(10, ring.Count, "dez lados no tick " + tick);
                var middle = anchorBirth + way * (HitRingTravel(tick) * Ro) + Vector3.up * (HitHeightRo * Ro);
                foreach (var q in ring)
                {
                    foreach (var (inner, outer) in new[] { (q.P0, q.P1), (q.P3, q.P2) })
                    {
                        Assert.AreEqual(0f, Vector3.Dot(inner - middle, way), 1e-4f, "o de dentro no plano em pé, no tick " + tick);
                        Assert.AreEqual(HitInnerRo * Ro, Vector3.Distance(inner, middle), 1e-4f, "raio de dentro");
                        Assert.AreEqual(HitFunnelRo * Ro, Vector3.Dot(outer - middle, way), 1e-4f, "a borda de fora adiante no rumo");
                        Assert.AreEqual(HitOuterRo * Ro, Vector3.Distance(outer - way * (HitFunnelRo * Ro), middle), 1e-4f, "raio de fora");
                    }
                }
            }
        }

        [Test]
        public void HitSpark_TheDenseSideOfTheTextureIsTheInnerEdge_FR13()
        {
            // ring_blue.tga é cheio embaixo; no Unity v = 0 é a base da imagem (a referência conta v do topo).
            BindHit(0f);
            foreach (var q in HitRing(0))
            {
                Assert.AreEqual(0f, q.Uv0.y, 1e-4f, "dentro");
                Assert.AreEqual(1f, q.Uv1.y, 1e-4f, "fora");
            }
        }

        [Test]
        public void HitSpark_WithoutAFacingTheRingFliesSouth_FR13()
        {
            BindHit(0f, withFacing: false);                  // quem golpeia fica a leste: não conta
            var ring = HitRing(5);
            var middle = Vector3.zero;
            foreach (var q in ring) middle += q.P0;
            middle /= ring.Count;
            AssertNear(anchorBirth + Vector3.back * (HitRingTravel(5) * Ro) + Vector3.up * (HitHeightRo * Ro), middle, 1e-4f, "para o sul");
        }

        [Test]
        public void HitSpark_RingHoldsItsAlphaThenFadesAndIsGoneOnTickTen_FR13()
        {
            BindHit(45f);
            foreach (var (tick, alpha) in new[] { (0, 254), (4, 254), (5, 203), (6, 152), (7, 101), (8, 50) })
                Assert.IsTrue(HitRing(tick).TrueForAll(q => q.Color.a == alpha && q.Color.r == 255), "alpha no tick " + tick);
            Assert.IsEmpty(HitRing(9), "alpha 0 no tick 9");
            Assert.IsEmpty(HitRing(10));
        }

        [Test]
        public void HitSpark_SparksAreDrawnInTheReferenceRanges_FR13()
        {
            var p = HitParams(Color.white);
            var way = new Vector2(0.6f, -0.8f);
            float toward = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            for (uint seed = 1; seed <= 200; seed++)
            {
                for (int i = 0; i < 4; i++)
                {
                    var s = HitSparkProcedure.SparkOf(p, seed, i, way);
                    bool back = i >= 2;
                    Assert.AreEqual(back, s.Back);
                    float off = Mathf.DeltaAngle(toward, s.Yaw * Mathf.Rad2Deg);
                    if (back) Assert.IsTrue(Mathf.Abs(off) >= 140f - 1e-3f, "atrás: 140° a 220° do rumo, " + off);
                    else Assert.IsTrue(Mathf.Abs(off) <= 40f + 1e-3f, "à frente: até 40° do rumo, " + off);
                    Assert.That(s.Pitch * Mathf.Rad2Deg, Is.InRange(-50f, 50f));
                    Assert.That(s.Out, Is.InRange(4f, 7f));
                    Assert.That(s.Speed, Is.InRange(0.6f, 1.5f));
                    Assert.That(s.Life, Is.InRange(6, 30));
                    Assert.That(s.Scale, Is.InRange(0.6f, 1.6f));
                    Assert.AreEqual(HitHeightRo, s.Height, "sai da altura do anel");
                    if (back) Assert.That(s.Rise, Is.InRange(0.3f, 1.2f));
                    else Assert.AreEqual(0f, s.Rise);
                }
            }
        }

        [Test]
        public void HitSpark_FrontSparksFlyAndBackSparksHopAndBounceAsTheReference_FR13()
        {
            var front = new HitSparkProcedure.Spark { Yaw = 0.4f, Pitch = -0.6f, Out = 5f, Speed = 1.2f, Life = 20, Scale = 1f, Height = HitHeightRo };
            var back = new HitSparkProcedure.Spark
            {
                Yaw = 3.3f, Pitch = 0.87f, Out = 7f, Speed = 1f, Life = 10, Rise = 1.2f, Scale = 1f, Back = true, Height = HitHeightRo,
            };
            bool bounced = false;
            for (int tick = 0; tick < 20; tick++)          // além da vida (10), para cair abaixo do chão (sai a 4,7 RO)
            {
                if (tick < 20) AssertNear(HitSparkPlace(front, tick), HitSparkProcedure.PlaceOf(front, tick), 1e-4f, "frente, tick " + tick);
                var at = HitSparkProcedure.PlaceOf(back, tick);
                AssertNear(HitSparkPlace(back, tick), at, 1e-4f, "atrás, tick " + tick);
                if (tick > 0 && at.y < 0f && HitSparkProcedure.PlaceOf(back, tick + 1).y > at.y) bounced = true;
            }
            Assert.IsTrue(bounced, "a faísca de trás quica no chão dos pés");
        }

        [Test]
        public void HitSpark_EachSparkHasATrailOfThreeFainterSmallerCopies_FR13()
        {
            BindHit(120f);
            var way = HitWay();
            var flat = new Vector2(way.x, way.z);
            const int tick = 4;
            var drawn = With(Draw(tick), spritePage);
            int alive = 0;
            for (int i = 0; i < 4; i++)
            {
                var s = HitSparkProcedure.SparkOf((HitSparkParams)asset.Authored.Params, Seed, i, flat);
                if (tick >= s.Life) continue;
                alive++;
                float alpha = 254f * (1f - (tick + 1f) / s.Life);
                float headWidth = -1f;
                for (int copy = 0; copy < 3; copy++)
                {
                    var pivot = anchorBirth + HitSparkPlace(s, tick - copy) * Ro;
                    int at = drawn.FindIndex(q => Vector3.Distance(q.Pivot, pivot) < 1e-3f);
                    Assert.GreaterOrEqual(at, 0, "faísca " + i + ", cópia " + copy);
                    var q = drawn[at];
                    Assert.AreEqual(alpha * (3 - copy) / 3f, q.Color.a, 1f, "alpha da cópia " + copy);
                    float width = Vector3.Distance(q.P0, q.P1);
                    if (copy == 0) headWidth = width;
                    else Assert.AreEqual((6 - copy) / 6f, width / headWidth, 1e-3f, "escala da cópia " + copy);
                }
            }
            Assert.AreEqual(alive * 3, drawn.Count, "três cópias por faísca viva");
        }

        [Test]
        public void HitSpark_CopiesBeforeTheFirstTickAreAtTheFeetAndSparksEndWithTheirLife_FR13()
        {
            BindHit(200f);
            var sprites0 = With(Draw(0), spritePage);
            Assert.AreEqual(12, sprites0.Count, "quatro faíscas e duas cópias de cada nos pés");
            Assert.AreEqual(8, sprites0.FindAll(q => Vector3.Distance(q.Pivot, anchorBirth) < 1e-4f).Count);
            Assert.IsEmpty(With(Draw(30), spritePage), "nenhuma faísca vive 30 ticks");
        }

        [Test]
        public void HitSpark_SparksTakeTheEntryColour_FR13()
        {
            BindHit(10f, sparkColor: new Color32(20, 20, 20, 255));
            var sparks = With(Draw(2), spritePage);
            Assert.IsNotEmpty(sparks);
            Assert.IsTrue(sparks.TrueForAll(q => q.Color.r == 20 && q.Color.g == 20 && q.Color.b == 20), "quase pretas (EF_HITDARK)");
            Assert.IsTrue(HitRing(2).TrueForAll(q => q.Color.r == 255), "o anel não muda");
        }

        [Test]
        public void HitSpark_SameFrameWritesTheSameWithoutAllocating_FR9()
        {
            BindHit(75f);
            AssertSameFrameWritesTheSame(5);
            AssertWriteAllocatesNothing(5);
        }
    }
}
