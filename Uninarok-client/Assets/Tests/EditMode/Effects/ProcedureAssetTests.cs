using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Uninarok.Effects.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Uninarok.Effects.Tests
{
    /// <summary>
    /// As entradas procedurais autoradas (SPEC-0012 FR-13, FR-10; plano 4.14): registro no índice, parâmetros da
    /// família, texturas convertidas, linhas <c>Doubtful</c> e o desenho de cada asset real, com os sprites de efeito do
    /// projeto (<c>sprite/이팩트</c>) resolvidos como na janela de preview.
    /// </summary>
    [Category("NeedsData")]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // tabelas imutáveis do teste: nada a limpar
    public class ProcedureAssetTests
    {
        const string Root = "Assets/Data/Effects/Authored/";
        const string TextureOutRoot = "Assets/Art/Imported/effect/";
        const string SettingsPath = "Assets/Settings/Effects/EffectSettings.asset";
        const string Source = "source rustnarok";
        const uint Seed = 1234u;

        const string FireBall = "texture/effect/_authored/fire_ball/fire_ball.proc";
        const string FireBolt = "texture/effect/_authored/fire_bolt/fire_bolt.proc";
        const string ColdBolt = "texture/effect/_authored/fall_per_hit/26.proc";
        const string Heal312 = "texture/effect/_authored/heal/heal_312.proc";
        const string Heal320 = "texture/effect/_authored/heal/heal_320.proc";
        const string Heal253 = "texture/effect/_authored/rising_bands/253.proc";
        const string Heal313 = "texture/effect/_authored/rising_bands/313.proc";
        const string Heal325 = "texture/effect/_authored/rising_bands/325.proc";
        const string Heal1143 = "texture/effect/_authored/rising_bands/1143.proc";
        const string Heal1144 = "texture/effect/_authored/rising_bands/1144.proc";
        const string SoulStrike = "texture/effect/_authored/soul_strike/soul_strike.proc";
        const string Burst16 = "texture/effect/_authored/burst/16.proc";
        const string Stone308 = "texture/effect/_authored/projectile/308.proc";
        const string SafetyWall315 = "texture/effect/_authored/rising_bands/315.proc";
        // As flechas da Chuva de Flechas (SPEC-0014 D40, D41; rustnarok arrows.rs): 100001 na célula, 100002 no alvo.
        const string ArrowsCell = "texture/effect/_authored/projectile/100001.proc";
        const string ArrowsTarget = "texture/effect/_authored/projectile/100002.proc";
        const string ArrowSprite = "skel_archer_arrow";
        // As quatro lanças da Lança Bumerangue (SPEC-0014 D46; rustnarok prims/balls.rs spear_boomerang).
        const string Spear80 = "texture/effect/_authored/projectile/80.proc";
        // O golpe padrão (0) e o escuro (180) (SPEC-0014 D43; PLAN-0012 D61, D62; rustnarok effects.rs HitSpark).
        const string Hit0 = "texture/effect/_authored/hit_spark/0.proc";
        const string Hit180 = "texture/effect/_authored/hit_spark/180.proc";
        const string HitGold = "texture/effect/_authored/hit_spark/100003.proc";   // anel dourado (SPEC-0014 D51)
        const string Auras = "texture/effect/_authored/rising_bands/";

        // As auras de cast (SPEC-0014 FR-10): id, textura, volta em ticks, movimento e DstBlend (2 soma, 6 mistura).
        static readonly (int Id, string Texture, int Length, RisingBandMotion Motion, int Dst)[] AuraEntries =
        {
            (12, "ring_yellow", 56, RisingBandMotion.Blooming, 2),
            (54, "ring_blue", 70, RisingBandMotion.Turning, 6),
            (55, "ring_yellow", 70, RisingBandMotion.Turning, 2),
            (56, "magic_green", 70, RisingBandMotion.Turning, 6),
            (57, "ring_yellow", 70, RisingBandMotion.Turning, 6),
            (58, "ring_white", 56, RisingBandMotion.Blooming, 2),
            (59, "magic_violet", 70, RisingBandMotion.Turning, 6),
            (441, "ring_blue", 56, RisingBandMotion.Blooming, 2),
        };

        static string AuraKey(int id) => Auras + id + ".proc";

        // Os cones de quem toca ou dança (SPEC-0014 FR-10): id e cor da camada somada.
        static readonly (int Id, Color Color)[] ConeEntries =
        {
            (841, new Color(0f, 1f, 0f)),
            (842, new Color(1f, 1f, 0f)),
            (843, new Color(1f, 1f, 1f)),
            (844, new Color(1f, 0f, 1f)),
            (845, new Color(0f, 1f, 1f)),
        };

        static string ConeKey(int id) => "texture/effect/_authored/performer_cones/" + id + ".proc";

        // Os espinhos do Frost Diver (SPEC-0014 FR-10): a linha (27) e os do alvo (28).
        const string SpikeLine27 = "texture/effect/_authored/spike_line/27.proc";
        const string SpikeLine28 = "texture/effect/_authored/spike_line/28.proc";

        // Os efeitos de partes elementares de first.rs (SPEC-0014 FR-10, D33): id e partes, na ordem dos lotes.
        static readonly (int Id, LayeredPartKind[] Kinds)[] LayeredEntries =
        {
            (11, new[] { LayeredPartKind.Billboard, LayeredPartKind.Streaks }),
            (17, new[] { LayeredPartKind.GroundRing, LayeredPartKind.GroundRing, LayeredPartKind.Dome }),
            (18, new[] { LayeredPartKind.Particles }),
            (21, new[] { LayeredPartKind.Particles }),
            (38, new[] { LayeredPartKind.Billboard, LayeredPartKind.Streaks }),
            (309, new[] { LayeredPartKind.Billboard }),
            (60, new[] { LayeredPartKind.GroundDecal, LayeredPartKind.GroundDecal }),
            (513, new[] { LayeredPartKind.GroundDecal }),
            (42, new[]
            {
                LayeredPartKind.GroundDecal, LayeredPartKind.Billboard, LayeredPartKind.Billboard, LayeredPartKind.Billboard,
                LayeredPartKind.Billboard, LayeredPartKind.Particles,
            }),
            (39, new[] { LayeredPartKind.Billboard }),
            (170, new[] { LayeredPartKind.GroundRing, LayeredPartKind.Dome }),
            (310, new[] { LayeredPartKind.Particles }),
        };

        static string LayeredKey(int id) => "texture/effect/_authored/layered_parts/" + id + ".proc";

        static readonly (string Key, string Procedure, Type Params)[] Entries =
        {
            (FireBall, "projectile", typeof(ProjectileParams)),
            (FireBolt, "fall_per_hit", typeof(FallPerHitParams)),
            (ColdBolt, "fall_per_hit", typeof(FallPerHitParams)),
            (Heal312, "rising_bands", typeof(RisingBandsParams)),
            (Heal320, "rising_bands", typeof(RisingBandsParams)),
            (Heal253, "rising_bands", typeof(RisingBandsParams)),
            (Heal313, "rising_bands", typeof(RisingBandsParams)),
            (Heal325, "rising_bands", typeof(RisingBandsParams)),
            (Heal1143, "rising_bands", typeof(RisingBandsParams)),
            (Heal1144, "rising_bands", typeof(RisingBandsParams)),
            (SoulStrike, "arc_per_hit", typeof(ArcPerHitParams)),
            (Burst16, "burst", typeof(BurstParams)),
            (Auras + "12.proc", "rising_bands", typeof(RisingBandsParams)),
            (Auras + "54.proc", "rising_bands", typeof(RisingBandsParams)),
            (Auras + "55.proc", "rising_bands", typeof(RisingBandsParams)),
            (Auras + "56.proc", "rising_bands", typeof(RisingBandsParams)),
            (Auras + "57.proc", "rising_bands", typeof(RisingBandsParams)),
            (Auras + "58.proc", "rising_bands", typeof(RisingBandsParams)),
            (Auras + "59.proc", "rising_bands", typeof(RisingBandsParams)),
            (Auras + "441.proc", "rising_bands", typeof(RisingBandsParams)),
            (ConeKey(841), "performer_cones", typeof(PerformerConesParams)),
            (ConeKey(842), "performer_cones", typeof(PerformerConesParams)),
            (ConeKey(843), "performer_cones", typeof(PerformerConesParams)),
            (ConeKey(844), "performer_cones", typeof(PerformerConesParams)),
            (ConeKey(845), "performer_cones", typeof(PerformerConesParams)),
            (SpikeLine27, "spike_line", typeof(SpikeLineParams)),
            (SpikeLine28, "spike_line", typeof(SpikeLineParams)),
            (LayeredKey(11), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(17), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(18), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(21), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(38), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(309), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(60), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(513), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(42), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(39), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(170), "layered_parts", typeof(LayeredPartsParams)),
            (LayeredKey(310), "layered_parts", typeof(LayeredPartsParams)),
            (Stone308, "projectile", typeof(ProjectileParams)),
            (SafetyWall315, "rising_bands", typeof(RisingBandsParams)),
            (ArrowsCell, "projectile", typeof(ProjectileParams)),
            (ArrowsTarget, "projectile", typeof(ProjectileParams)),
            (Spear80, "projectile", typeof(ProjectileParams)),
            (Hit0, "hit_spark", typeof(HitSparkParams)),
            (Hit180, "hit_spark", typeof(HitSparkParams)),
            (HitGold, "hit_spark", typeof(HitSparkParams)),
        };

        static EffectAsset Load(string key)
        {
            var a = AssetDatabase.LoadAssetAtPath<EffectAsset>(Root + key + ".asset");
            Assert.IsNotNull(a, "authored asset missing for key " + key);
            return a;
        }

        static EffectCatalogIndex Index()
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            Assert.IsNotNull(index, EffectCatalog.IndexKey);
            return index;
        }

        // ---- registro, parâmetros e texturas ----

        [Test]
        public void Entries_AreRegisteredInTheIndex_AndTheirProcedureExists_FR13()
        {
            var index = Index();
            foreach (var e in Entries)
            {
                var a = Load(e.Key);
                Assert.AreEqual(e.Key, a.Path);
                Assert.AreEqual(EffectKind.Procedural, a.Kind, e.Key);
                Assert.AreEqual(e.Procedure, a.Authored.Procedure, e.Key);
                Assert.IsTrue(EffectProcedures.TryGet(a.Authored.Procedure, out _), e.Key + ": família não registrada");
                int i = Array.IndexOf(index.Keys, e.Key);
                Assert.GreaterOrEqual(i, 0, "o índice não lista " + e.Key);
                Assert.AreEqual(AssetDatabase.AssetPathToGUID(Root + e.Key + ".asset"), index.Assets[i].Guid, e.Key);
            }
        }

        [Test]
        public void Entries_HaveTheParamsOfTheirFamily_FR13()
        {
            foreach (var e in Entries)
                Assert.IsInstanceOf(e.Params, Load(e.Key).Authored.Params, e.Key);
        }

        [Test]
        public void NamedTextures_ArePresentAndConverted_FR13()
        {
            var arrows = Enumerable.Range(1, 6).Select(i => "texture/effect/불화살" + i + ".tga");
            AssertTextures(FireBall);
            AssertTextures(SoulStrike);
            AssertTextures(Burst16, "texture/effect/alpha_down.tga", "texture/effect/alpha_center.tga");
            AssertTextures(FireBolt, arrows.Append("texture/effect/ring_yellow.tga").ToArray());
            AssertTextures(ColdBolt, "texture/effect/icearrow.tga", "texture/effect/ring_blue.tga");
            AssertTextures(Heal312, "texture/effect/alpha_down.tga", "texture/effect/pok1.tga");
            AssertTextures(Heal320, "texture/effect/alpha_down.tga", "texture/effect/pok1.tga", "texture/effect/pok3.tga");
            AssertTextures(Heal253, "texture/effect/ring_blue.tga");
            AssertTextures(Heal313, "texture/effect/ring_white.tga", "texture/effect/pok1.tga", "texture/effect/pok3.tga");
            AssertTextures(Heal325, "texture/effect/ring_white.tga", "texture/effect/alpha_down.tga", "texture/effect/pok1.tga",
                "texture/effect/pok3.tga");
            foreach (var key in new[] { Heal1143, Heal1144 })
                AssertTextures(key, "texture/effect/alpha_down.tga", "texture/effect/pok1.tga", "texture/effect/pok3.tga");
            AssertTextures(LayeredKey(11), "texture/effect/endure.tga", "texture/effect/alpha_down.tga");
            AssertTextures(LayeredKey(17), "texture/effect/ring_yellow.tga", "texture/effect/대폭발.tga");
            AssertTextures(LayeredKey(18));
            AssertTextures(LayeredKey(21));
            AssertTextures(LayeredKey(38), "texture/effect/slow.bmp", "texture/effect/ac_center2.tga");
            AssertTextures(LayeredKey(309), "texture/effect/pikapika2.bmp");
            AssertTextures(LayeredKey(60), "texture/effect/lockon128.tga");
            AssertTextures(LayeredKey(513), "texture/effect/magic_target.tga");
            AssertTextures(LayeredKey(42), "texture/effect/alpha_down.tga");
            AssertTextures(LayeredKey(39));
            AssertTextures(LayeredKey(170), "texture/effect/ring_yellow.tga", "texture/effect/대폭발.tga");
            AssertTextures(LayeredKey(310), "texture/effect/thunder_center.bmp");
            AssertTextures(Stone308, "texture/유저인터페이스/item/돌.bmp");
            AssertTextures(SafetyWall315, "texture/effect/alpha_down.tga");
            AssertTextures(ArrowsCell);
            AssertTextures(ArrowsTarget);
            AssertTextures(Spear80);
            AssertTextures(Hit0, "texture/effect/ring_blue.tga");
            AssertTextures(Hit180, "texture/effect/ring_blue.tga");
            AssertTextures(HitGold, "texture/effect/ring_yellow.tga");
        }

        static void AssertTextures(string key, params string[] names)
        {
            var a = Load(key);
            CollectionAssert.AreEqual(names, a.TextureNames, key);
            Assert.AreEqual(names.Length, a.Textures.Length, key + " parallel arrays");
            for (int i = 0; i < names.Length; i++)
            {
                Assert.IsNotNull(a.Textures[i], key + " slot " + i);
                Assert.AreEqual(TextureOutRoot + names[i] + ".png", AssetDatabase.GetAssetPath(a.Textures[i]), key);
            }
        }

        // ---- Doubtful: cada valor de referência que o asset usa tem sua linha, com a fonte ----

        [Test]
        public void Doubtful_EveryLineNamesItsSource_FR13()
        {
            foreach (var e in Entries)
            {
                var a = Load(e.Key);
                Assert.IsNotEmpty(a.Doubtful, e.Key);
                foreach (var line in a.Doubtful) StringAssert.Contains(Source, line, e.Key);
                AssertLine(a, "SrcBlend/DstBlend", a.Authored.SrcBlend + " / " + a.Authored.DstBlend);
            }
        }

        [Test]
        public void Doubtful_FireBallListsItsReferenceValues_FR13()
        {
            var a = Load(FireBall);
            var p = (ProjectileParams)a.Authored.Params;
            AssertLine(a, "SpriteName", p.SpriteName);
            AssertLine(a, "Action", Text(p.Action));
            AssertLine(a, "LaunchTicks", string.Join(", ", p.LaunchTicks));
            AssertLine(a, "FlightTicks", Text(p.FlightTicks));
            AssertLine(a, "RiseCells", Text(p.RiseCells));
            AssertLine(a, "Scale", Text(p.Scale));
            for (int i = 0; i < p.Looks.Length; i++)
            {
                Color32 c = p.Looks[i];
                AssertLine(a, "Looks[" + i + "]", "(" + c.r + ", " + c.g + ", " + c.b + ") alpha " + c.a);
            }
            AssertLine(a, "NearCells", Text(p.NearCells));
            AssertLine(a, "TurnToBearing", Text(p.TurnToBearing));
            AssertLine(a, "HitOnArrival", Text(p.HitOnArrival));
        }

        // A pedra do Arremessar Pedra (308; prims/throw.rs STONE_FLING): sem sprite, o ícone 돌.bmp voando da outra ponta à
        // âncora, num arco, girando; a pedra e três cópias mais fracas à frente dela (SPEC-0014 FR-10, PLAN-0014 4.9 "Ladrão").
        [Test]
        public void Doubtful_StoneListsItsReferenceValues_FR10()
        {
            var a = Load(Stone308);
            var p = (ProjectileParams)a.Authored.Params;
            Assert.IsEmpty(p.SpriteName, "textura, sem sprite");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, p.LaunchTicks, "as cópias um passo à frente uma da outra");
            CollectionAssert.AreEqual(new byte[] { 55, 80, 105, 255 }, p.Looks.Select(c => ((Color32)c).a).ToArray(), "alphas da throw.rs");
            Assert.AreEqual((9, 1.6f, 0.75f, 2f, 45f), (p.FlightTicks, p.RiseCells, p.Scale, p.HopCells, p.SpinPerTick));
            Assert.AreEqual((0f, false), (p.NearCells, p.TurnToBearing));
            AssertLine(a, "Texture", Text(p.Texture));
            AssertLine(a, "LaunchTicks", string.Join(", ", p.LaunchTicks));
            AssertLine(a, "FlightTicks", Text(p.FlightTicks));
            AssertLine(a, "RiseCells", Text(p.RiseCells));
            AssertLine(a, "Scale", Text(p.Scale));
            for (int i = 0; i < p.Looks.Length; i++)
            {
                Color32 c = p.Looks[i];
                AssertLine(a, "Looks[" + i + "]", "(" + c.r + ", " + c.g + ", " + c.b + ") alpha " + c.a);
            }
            AssertLine(a, "HopCells", Text(p.HopCells));
            AssertLine(a, "SpinPerTick", Text(p.SpinPerTick));
        }

        // As flechas da Chuva de Flechas (SPEC-0014 D40, D41; rustnarok arrows.rs e game.rs arrow_shower): o sprite da flecha
        // com uma ação por direção, todas saem juntas depois de 432 ms (27 ticks), voam reto em 8 passos de 24 ms (12 ticks),
        // de 10 RO acima dos pés do arqueiro a 20 RO acima de cada ponto: as oito células em volta (100001, a célula) e, antes
        // delas, o alvo (100002). O golpe não espera as flechas (o Hit da skill é o do pacote).
        [TestCase(ArrowsCell, false)]
        [TestCase(ArrowsTarget, true)]
        public void Arrows_HaveTheReferenceValues_FR10(string key, bool aimAnchor)
        {
            var a = Load(key);
            var p = (ProjectileParams)a.Authored.Params;
            Assert.AreEqual(ArrowSprite, p.SpriteName);
            CollectionAssert.AreEqual(new[] { 0 }, p.LaunchTicks);
            Assert.AreEqual((27, 12, 2f, 4f), (p.WaitTicks, p.FlightTicks, p.RiseCells, p.PointRiseCells));
            CollectionAssert.AreEqual(new[]
            {
                new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 0),
                new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
            }, p.AroundCells, "a ordem de game.rs arrow_shower");
            Assert.AreEqual(aimAnchor, p.AimAnchor);
            Assert.IsTrue(p.ActionByDirection, "uma ação por direção do voo");
            Assert.IsFalse(p.TurnToBearing, "a ação já aponta o voo");
            Assert.IsFalse(p.HitOnArrival);
            Assert.AreEqual((0f, 0f, 0f), (p.NearCells, p.HopCells, p.SpinPerTick));
            AssertLine(a, "SpriteName", p.SpriteName);
            AssertLine(a, "LaunchTicks", string.Join(", ", p.LaunchTicks));
            AssertLine(a, "WaitTicks", Text(p.WaitTicks));
            AssertLine(a, "FlightTicks", Text(p.FlightTicks));
            AssertLine(a, "RiseCells", Text(p.RiseCells));
            AssertLine(a, "PointRiseCells", Text(p.PointRiseCells));
            AssertLine(a, "AroundCells", string.Join(" ", p.AroundCells.Select(c => "(" + c.x + ", " + c.y + ")")));
            AssertLine(a, "AimAnchor", Text(p.AimAnchor));
            AssertLine(a, "ActionByDirection", Text(p.ActionByDirection));
            AssertLine(a, "Scale", Text(p.Scale));
            Color32 look = p.Looks[0];
            AssertLine(a, "Looks[0]", "(" + look.r + ", " + look.g + ", " + look.b + ") alpha " + look.a);
        }

        [Test]
        public void Doubtful_FireBoltListsItsReferenceValues_FR13()
        {
            var a = Load(FireBolt);
            var p = (FallPerHitParams)a.Authored.Params;
            var values = new (string, object)[]
            {
                ("FirstTexture", p.FirstTexture), ("TextureCount", p.TextureCount), ("FirstTick", p.FirstTick),
                ("EveryTicks", p.EveryTicks), ("MaxObjects", p.MaxObjects), ("SpeedRo", p.SpeedRo), ("LifeTicks", p.LifeTicks),
                ("LandedAge", p.LandedAge), ("FadeFrom", p.FadeFrom), ("HalfLength", p.HalfLength), ("HalfWidth", p.HalfWidth),
                ("StartBoxMin", p.StartBoxMin), ("StartBoxMax", p.StartBoxMax), ("AimSpread", p.AimSpread),
                ("LengthTicks", p.LengthTicks), ("RingTexture", p.RingTexture), ("RingLife", p.RingLife), ("RingStep", p.RingStep),
                ("RingWidth", p.RingWidth), ("RingSides", p.RingSides), ("RingLift", p.RingLift), ("SparkSprite", p.SparkSprite),
                ("SparkEvery", p.SparkEvery), ("SparkLife", p.SparkLife), ("SparkSpeed", p.SparkSpeed), ("SparkScale", p.SparkScale),
            };
            foreach (var (field, value) in values) AssertLine(a, field, Text(value));
        }

        [Test]
        public void Doubtful_ColdBoltListsItsReferenceValues_FR10()
        {
            var a = Load(ColdBolt);
            var p = (FallPerHitParams)a.Authored.Params;
            Assert.IsEmpty(p.SparkSprite, "Cold Bolt não tem faíscas");
            var values = new (string, object)[]
            {
                ("FirstTexture", p.FirstTexture), ("TextureCount", p.TextureCount), ("FirstTick", p.FirstTick),
                ("EveryTicks", p.EveryTicks), ("MaxObjects", p.MaxObjects), ("SpeedRo", p.SpeedRo), ("LifeTicks", p.LifeTicks),
                ("LandedAge", p.LandedAge), ("FadeFrom", p.FadeFrom), ("HalfLength", p.HalfLength), ("HalfWidth", p.HalfWidth),
                ("StartBoxMin", p.StartBoxMin), ("StartBoxMax", p.StartBoxMax), ("AimSpread", p.AimSpread),
                ("LengthTicks", p.LengthTicks), ("RingTexture", p.RingTexture), ("RingLife", p.RingLife), ("RingStep", p.RingStep),
                ("RingWidth", p.RingWidth), ("RingSides", p.RingSides), ("RingLift", p.RingLift),
            };
            foreach (var (field, value) in values) AssertLine(a, field, Text(value));
        }

        [Test]
        public void Doubtful_HealsListTheirReferenceValues_FR13()
        {
            foreach (var key in new[] { Heal312, Heal320, Heal253, Heal313, Heal325, Heal1143, Heal1144, SafetyWall315 })
            {
                var a = Load(key);
                var p = (RisingBandsParams)a.Authored.Params;
                AssertLine(a, "LengthTicks", Text(p.LengthTicks));
                for (int i = 0; i < p.Bands.Length; i++)
                {
                    var band = p.Bands[i];
                    string name = "Bands[" + i + "].";
                    AssertLine(a, name + "Texture", Text(band.Texture));
                    Assert.IsTrue(a.Doubtful.Any(l => l.StartsWith(name + "Color:") && l.Contains(Hex(band.Color))), key + " Color");
                    AssertLine(a, name + "FadeAge", Text(band.FadeAge));
                    AssertLine(a, name + "Segments", Text(band.Segments));
                    AssertLine(a, name + "SegmentStepDegrees", Text(band.SegmentStepDegrees));
                    AssertLine(a, name + "SharedHeightDraw", Text(band.SharedHeightDraw));
                    for (int j = 0; j < band.Passes.Length; j++)
                    {
                        var pass = band.Passes[j];
                        AssertLine(a, name + "Passes[" + j + "]",
                            "Radius " + Text(pass.Radius) + ", RadiusRandom " + Text(pass.RadiusRandom) + ", Height " + Text(pass.Height)
                            + ", HeightRandom " + Text(pass.HeightRandom) + ", HeightPerSegment " + Text(pass.HeightPerSegment)
                            + ", WaveSpeed " + Text(pass.WaveSpeed));
                        // inclinação e início são comuns às passadas: uma linha só
                        string common = name + "Passes lean " + Text(pass.LeanDegrees) + " degrees, random start " + Text(pass.RandomStart);
                        Assert.IsTrue(a.Doubtful.Any(l => l.StartsWith(common)), key + " lacks: " + common);
                    }
                }

                AssertSparkleLines(a, "Sparkles.", p.Sparkles);
                AssertSparkleLines(a, "SecondSparkles.", p.SecondSparkles);
            }
        }

        static void AssertSparkleLines(EffectAsset a, string name, in RisingSparkles s)
        {
            if (s.Count == 0) return;
            if (s.FirstTick != 0) AssertLine(a, name + "FirstTick", Text(s.FirstTick));
            AssertLine(a, name + "EveryTicks", Text(s.EveryTicks));
            AssertLine(a, name + "LastTick", Text(s.LastTick));
            AssertLine(a, name + "Count", Text(s.Count));
            AssertLine(a, name + "Texture", Text(s.Texture));
            AssertLine(a, name + "FlashTexture", Text(s.FlashTexture));
            AssertLine(a, name + "Color", "(" + Hex(s.Color) + ")");
            AssertLine(a, name + "Spread", Text(s.Spread));
            AssertLine(a, name + "Size", Text(s.Size) + ", SizeRandom " + Text(s.SizeRandom));
            AssertLine(a, name + "Rise", Text(s.Rise) + ", RiseRandom " + Text(s.RiseRandom));
        }

        // Revisão 2026-12-10 (D59): a Fire Ball dá o golpe na chegada; a pedra do 308 não muda.
        [Test]
        public void FireBall_UsesHitsInTheIndex_AndTheStoneDoesNot_FR13()
        {
            Assert.IsTrue(((ProjectileParams)Load(FireBall).Authored.Params).HitOnArrival);
            Assert.IsFalse(((ProjectileParams)Load(Stone308).Authored.Params).HitOnArrival);
            var index = Index();
            Assert.IsTrue(index.UsesHits[Array.IndexOf(index.Keys, FireBall)]);
            Assert.IsFalse(index.UsesHits[Array.IndexOf(index.Keys, Stone308)]);
        }

        // Lança Bumerangue (80; SPEC-0014 D46, PLAN-0012 D59): quatro lanças do sprite 창 nos ticks 0, 4, 8 e 12, cada uma voando
        // 15 ticks, alpha 254, 180, 130 e 80, virada para o voo, sumindo a 3 unidades da mira. Revisão D53: 1,4 célula do chão
        // (meio do pilar no GIF, não os 15 RO do rustnarok) e sem HitOnArrival (o número sai com o uso no GIF).
        [Test]
        public void Spear80_HasTheReferenceValues_AndUsesHits_FR10()
        {
            var a = Load(Spear80);
            var p = (ProjectileParams)a.Authored.Params;
            Assert.AreEqual("\ucc3d", p.SpriteName);
            Assert.AreEqual(0, p.Action);
            CollectionAssert.AreEqual(new[] { 0, 4, 8, 12 }, p.LaunchTicks);
            Assert.AreEqual(15, p.FlightTicks);
            Assert.AreEqual(1.4f, p.RiseCells, 1e-5f, "meio do pilar no GIF (D53)");
            CollectionAssert.AreEqual(new byte[] { 254, 180, 130, 80 }, p.Looks.Select(c => ((Color32)c).a).ToArray());
            Assert.IsTrue(p.Looks.All(c => ((Color32)c).r == 255 && ((Color32)c).g == 255 && ((Color32)c).b == 255), "brancas");
            Assert.AreEqual(0.6f, p.NearCells, 1e-5f, "3 unidades");
            Assert.IsTrue(p.TurnToBearing);
            Assert.IsFalse(p.HitOnArrival, "D53: o número não espera as lanças");
            Assert.AreEqual((0, 0f, 0f, 0), (p.WaitTicks, p.HopCells, p.SpinPerTick, p.AroundCells?.Length ?? 0));
            Assert.IsFalse(p.ActionByDirection);
            AssertLine(a, "SpriteName", p.SpriteName);
            AssertLine(a, "LaunchTicks", string.Join(", ", p.LaunchTicks));
            AssertLine(a, "FlightTicks", Text(p.FlightTicks));
            AssertLine(a, "RiseCells", Text(p.RiseCells));
            AssertLine(a, "Scale", Text(p.Scale));
            for (int i = 0; i < p.Looks.Length; i++)
            {
                Color32 c = p.Looks[i];
                AssertLine(a, "Looks[" + i + "]", "(" + c.r + ", " + c.g + ", " + c.b + ") alpha " + c.a);
            }
            AssertLine(a, "NearCells", Text(p.NearCells));
            AssertLine(a, "HitOnArrival", Text(p.HitOnArrival));

            var index = Index();
            Assert.IsFalse(index.UsesHits[Array.IndexOf(index.Keys, Spear80)], "o golpe não espera as lanças (D53)");
        }

        [Test]
        public void Spear80_DrawsFourSpearsOfItsRealSprite_FR10()
        {
            Bind(Spear80, 1);
            var p = (ProjectileParams)asset.Authored.Params;
            var pages = SpritePages(p.SpriteName);
            var drawn = Draw(13);
            Assert.AreEqual(4, drawn.Count, "as quatro lanças no ar no tick 13");
            Assert.IsTrue(drawn.All(pages.Contains), "só páginas do sprite");
            Assert.IsEmpty(Draw(p.LaunchTicks.Max() + p.FlightTicks + 1), "depois da chegada da última");
        }

        [Test]
        public void SoulStrike_UsesHitsInTheIndex_FR13()
        {
            var index = Index();
            Assert.IsTrue(index.UsesHits[Array.IndexOf(index.Keys, SoulStrike)]);
        }

        [Test]
        public void Doubtful_SoulStrikeListsItsReferenceValues_FR13()
        {
            var a = Load(SoulStrike);
            var p = (ArcPerHitParams)a.Authored.Params;
            var values = new (string, object)[]
            {
                ("SpriteName", p.SpriteName), ("Action", p.Action), ("FirstTick", p.FirstTick), ("EveryTicks", p.EveryTicks),
                ("MaxObjects", p.MaxObjects), ("FlightTicks", p.FlightTicks), ("RiseRo", p.RiseRo), ("BackRo", p.BackRo),
                ("BowRo", p.BowRo), ("Scale", p.Scale), ("TrailCount", p.TrailCount),
            };
            foreach (var (field, value) in values) AssertLine(a, field, Text(value));
            Color32 c = p.Color;
            AssertLine(a, "Color", "(" + c.r + ", " + c.g + ", " + c.b + ") alpha " + c.a);
        }

        [Test]
        public void Doubtful_BurstListsItsReferenceValues_FR10()
        {
            var a = Load(Burst16);
            var p = (BurstParams)a.Authored.Params;
            var values = new (string, object)[]
            {
                ("LifeTicks", p.LifeTicks), ("RisePixels", p.RisePixels), ("DiscTexture", p.DiscTexture),
                ("DiscRadius", p.DiscRadius), ("RayTexture", p.RayTexture), ("RayCount", p.RayCount),
                ("RayLength", p.RayLength), ("RayLengthRandom", p.RayLengthRandom), ("RayGrowth", p.RayGrowth),
                ("RayGrowthRandom", p.RayGrowthRandom), ("RayTurnDrag", p.RayTurnDrag),
            };
            foreach (var (field, value) in values) AssertLine(a, field, Text(value));
            AssertLine(a, "DiscAlpha", "max " + Text(p.DiscAlpha.Max) + ", fade " + Text(p.DiscAlpha.FadeTick));
            AssertLine(a, "RayAlpha", "max " + Text(p.RayAlpha.Max) + ", fade " + Text(p.RayAlpha.FadeTick));
        }

        [Test]
        public void Auras_HaveTheirLookAndTextures_FR10()
        {
            foreach (var aura in AuraEntries)
            {
                string key = AuraKey(aura.Id);
                var a = Load(key);
                var p = (RisingBandsParams)a.Authored.Params;
                AssertTextures(key, "texture/effect/" + aura.Texture + ".tga");
                Assert.AreEqual(aura.Length, p.LengthTicks, key);
                Assert.AreEqual(aura.Dst, a.Authored.DstBlend, key);
                Assert.IsTrue(p.Bands.All(b => b.Motion == aura.Motion), key + " movimento");
            }
        }

        [Test]
        public void Doubtful_AurasListTheirReferenceValues_FR10()
        {
            foreach (var aura in AuraEntries)
            {
                var a = Load(AuraKey(aura.Id));
                var p = (RisingBandsParams)a.Authored.Params;
                AssertLine(a, "LengthTicks", Text(p.LengthTicks));
                for (int i = 0; i < p.Bands.Length; i++)
                {
                    var band = p.Bands[i];
                    string name = "Bands[" + i + "].";
                    AssertLine(a, name + "Motion", band.Motion.ToString());
                    AssertLine(a, name + "Color", "(" + Hex(band.Color) + ")");
                    AssertLine(a, name + "Segments", Text(band.Segments));
                    AssertLine(a, name + "SegmentStepDegrees", Text(band.SegmentStepDegrees));
                    for (int j = 0; j < band.Passes.Length; j++)
                    {
                        var pass = band.Passes[j];
                        AssertLine(a, name + "Passes[" + j + "]", band.Motion == RisingBandMotion.Blooming
                            ? "Height " + Text(pass.Height) + ", StartDegrees " + Text(pass.StartDegrees) + ", Alpha " + Text(pass.Alpha)
                              + ", WaveSpeed " + Text(pass.WaveSpeed) + ", WavePhaseDegrees " + Text(pass.WavePhaseDegrees)
                            : "Radius " + Text(pass.Radius) + ", Height " + Text(pass.Height) + ", LeanDegrees " + Text(pass.LeanDegrees)
                              + ", StartDegrees " + Text(pass.StartDegrees) + ", TurnPerTick " + Text(pass.TurnPerTick)
                              + ", Alpha " + Text(pass.Alpha));
                    }
                }
            }
        }

        [Test]
        public void PerformerCones_HaveTheirColorAndTextures_FR10()
        {
            var bubbles = Enumerable.Range(1, 27).Select(i => "texture/effect/w_bubble" + i.ToString("00") + ".tga").ToArray();
            foreach (var cone in ConeEntries)
            {
                string key = ConeKey(cone.Id);
                var a = Load(key);
                var p = (PerformerConesParams)a.Authored.Params;
                AssertTextures(key, bubbles);
                Assert.AreEqual(cone.Color, p.Color, key);
                Assert.AreEqual(2f, p.Strength, key);
                Assert.AreEqual(6, a.Authored.DstBlend, key + " a camada branca mistura");
            }
        }

        [Test]
        public void Doubtful_PerformerConesListTheirReferenceValues_FR10()
        {
            foreach (var cone in ConeEntries)
            {
                var a = Load(ConeKey(cone.Id));
                var p = (PerformerConesParams)a.Authored.Params;
                var values = new (string, object)[]
                {
                    ("LifeTicks", p.LifeTicks), ("FadeAge", p.FadeAge), ("FirstTexture", p.FirstTexture),
                    ("TextureCount", p.TextureCount), ("Radius", p.Radius), ("Height", p.Height), ("Strength", p.Strength),
                };
                foreach (var (field, value) in values) AssertLine(a, field, Text(value));
                AssertLine(a, "Color", "(" + Hex(p.Color) + ")");
                for (int i = 0; i < p.Cones.Length; i++)
                {
                    var c = p.Cones[i];
                    AssertLine(a, "Cones[" + i + "]", "StartDegrees " + Text(c.StartDegrees) + ", LeanDegrees " + Text(c.LeanDegrees)
                        + ", WaveSpeed " + Text(c.WaveSpeed) + ", WavePhaseDegrees " + Text(c.WavePhaseDegrees));
                }
            }
        }

        [TestCase(SpikeLine27)]
        [TestCase(SpikeLine28)]
        public void Doubtful_SpikeLinesListTheirReferenceValues_FR10(string key)
        {
            var a = Load(key);
            AssertTextures(key, "texture/effect/ice.tga");
            Assert.AreEqual(6, a.Authored.DstBlend, key + " os espinhos misturam");
            var p = (SpikeLineParams)a.Authored.Params;
            var values = new (string, object)[]
            {
                ("LengthTicks", p.LengthTicks), ("ClusterCount", p.ClusterCount), ("LifeTicks", p.LifeTicks),
                ("FadeTicks", p.FadeTicks), ("Alpha", p.Alpha), ("DepthRo", p.DepthRo), ("SpeedRo", p.SpeedRo),
                ("SpeedChangeRo", p.SpeedChangeRo), ("StopAge", p.StopAge), ("AroundRo", p.AroundRo), ("HalfRo", p.HalfRo),
                ("HeightRo", p.HeightRo), ("PitchDegrees", p.PitchDegrees),
            };
            foreach (var (field, value) in values) AssertLine(a, field, Text(value));
            if (p.ClusterCount > 0) return;
            AssertLine(a, "FirstRo", Text(p.FirstRo));
            AssertLine(a, "StepRo", Text(p.StepRo));
            AssertLine(a, "ReachRo", Text(p.ReachRo));
        }

        [Test]
        public void Doubtful_LayeredPartsListTheirReferenceValues_FR10()
        {
            foreach (var entry in LayeredEntries)
            {
                var a = Load(LayeredKey(entry.Id));
                var p = (LayeredPartsParams)a.Authored.Params;
                CollectionAssert.AreEqual(entry.Kinds, p.Parts.Select(part => part.Kind).ToArray(), entry.Id + " partes");
                AssertLine(a, "LengthTicks", Text(p.LengthTicks));
                AssertLine(a, "FollowsAnchor", Text(p.FollowsAnchor));
                for (int i = 0; i < p.Parts.Length; i++)
                {
                    var part = p.Parts[i];
                    string name = "Parts[" + i + "].";
                    AssertLine(a, name + "Kind", part.Kind.ToString());
                    AssertLine(a, name + "LifeTicks", Text(part.LifeTicks));
                    AssertLine(a, name + "Births", "first " + Text(part.FirstTick) + ", every " + Text(part.EveryTicks) + ", last "
                        + Text(part.LastTick) + ", count " + Text(part.Count));
                    var e = part.Alpha;
                    AssertLine(a, name + "Alpha", "step " + Text(e.Step) + ", max " + Text(e.Max) + ", rise " + Text(e.RiseTicks)
                        + ", fall from " + Text(e.FallFrom) + ", fall step " + Text(e.FallStep));
                    if (!string.IsNullOrEmpty(part.SpriteName))
                        AssertLine(a, name + "SpriteName", part.SpriteName);
                    else if (part.Kind == LayeredPartKind.Particles)
                        AssertLine(a, name + "Texture", Text(part.Texture));   // partículas de textura (a areia, 310)
                    if (part.FrameMs > 0f) AssertLine(a, name + "FrameMs", Text(part.FrameMs));
                    if (part.PulseTicks > 0f) AssertLine(a, name + "PulseTicks", Text(part.PulseTicks));
                    if (part.Kind == LayeredPartKind.GroundDecal)
                    {
                        AssertLine(a, name + "Decal", "half " + Text(part.Half.x) + " x " + Text(part.Half.y) + ", lift "
                            + Text(part.Lift) + ", turn " + Text(part.TurnPerTick));
                        AssertLine(a, name + "Colors", HexA(part.Color) + " to " + HexA(part.ColorB) + " every "
                            + Text(part.ColorTicks) + " ticks, additive " + Text(part.Additive));
                    }
                }
            }
        }

        static string HexA(Color32 c) => "#" + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2") + c.a.ToString("X2");

        static string Text(object value)
        {
            switch (value)
            {
                case bool b: return b ? "true" : "false";
                case Vector3 v: return "(" + Text(v.x) + ", " + Text(v.y) + ", " + Text(v.z) + ")";
                case EffectRange r: return Text(r.Min) + " to " + Text(r.Max);
                default: return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }

        static string Hex(Color32 c) => "0x" + c.r.ToString("X2") + ", 0x" + c.g.ToString("X2") + ", 0x" + c.b.ToString("X2");

        // a linha é "Campo: valor", e o valor não continua em outro dígito (2 não casa com 25 nem com 2.5)
        static void AssertLine(EffectAsset a, string field, string value)
        {
            string start = field + ": " + value;
            bool found = a.Doubtful.Any(l => l.StartsWith(start, StringComparison.Ordinal) && l.Length > start.Length
                && !char.IsDigit(l[start.Length]) && l[start.Length] != '.');
            Assert.IsTrue(found, a.Path + " Doubtful lacks: " + start);
        }

        // ---- desenho dos assets reais ----

        EffectPreviewStage stage;
        GameObject go;
        EffectMeshWriter writer;
        EffectSettings settings;
        EffectMaterials materials;
        EffectAsset asset;
        IEffectProcedure procedure;
        int hits;
        float lengthSeconds;

        [TearDown]
        public void TearDown()
        {
            writer?.Dispose();
            materials?.Dispose();
            stage?.Dispose();
            if (go != null) Object.DestroyImmediate(go);
            writer = null;
            materials = null;
            stage = null;
        }

        static readonly Vector3 AnchorPoint = new Vector3(3f, 0f, 5f), OtherPoint = new Vector3(-3f, 0f, 1f);

        /// <summary>Faz o <c>Layout</c> do asset real; os sprites vêm do catálogo importado, pelo resolver do preview.</summary>
        void Bind(string key, int hitCount)
        {
            asset = Load(key);
            hits = hitCount;
            Assert.IsTrue(EffectProcedures.TryGet(asset.Authored.Procedure, out procedure), key);

            stage = new EffectPreviewStage(EffectCatalog.Create(Index(), new AssetDatabaseEffectSource()));
            go = new GameObject("ProcedureAssetTests") { hideFlags = HideFlags.HideAndDontSave };
            writer = new EffectMeshWriter(go.AddComponent<MeshFilter>(), go.AddComponent<MeshRenderer>());
            settings = AssetDatabase.LoadAssetAtPath<EffectSettings>(SettingsPath);
            materials = new EffectMaterials(settings);

            writer.BeginLayout();
            var layout = new EffectLayoutBuilder(writer, materials, asset, stage.Runtime.SpriteAnimations);
            Assert.IsTrue(procedure.Layout(asset, hitCount, ref layout, out lengthSeconds, out string problem), key + " " + problem);
            Assert.IsFalse(layout.UnknownBlend, key + " blend");
            Assert.IsTrue(writer.EndLayout(new Bounds(Vector3.zero, Vector3.one)), key);
            Assert.Greater(lengthSeconds, 0f, key);
        }

        /// <summary>Escreve o tick e devolve a textura de cada quad visível (os ocultos têm área zero).</summary>
        List<Texture> Draw(int tick)
        {
            var rotation = Quaternion.Euler(45f, 0f, 0f);
            var view = new EffectView
            {
                Right = rotation * Vector3.right, Up = rotation * Vector3.up, Forward = rotation * Vector3.forward,
            };
            var frame = new EffectProcedureFrame(asset, asset.Authored.Params, (tick + 0.5f) * settings.ProcedureTickSeconds,
                lengthSeconds, 0, hits, tick, Seed, AnchorPoint, AnchorPoint, OtherPoint, OtherPoint, false, false, view, settings);
            var draw = new EffectDrawSpan(writer, Matrix4x4.identity);
            procedure.Write(frame, ref draw);
            draw.End();
            writer.Upload();

            var result = new List<Texture>();
            var shared = go.GetComponent<MeshRenderer>().sharedMaterials;
            var vertices = writer.Vertices;
            for (int s = 0; s < writer.SubMeshCount; s++)
            {
                var sub = writer.Mesh.GetSubMesh(s);
                var texture = shared[s].GetTexture("_BaseMap");
                for (int v = sub.firstVertex; v < sub.firstVertex + sub.vertexCount; v += 4)
                {
                    Vector3 p0 = vertices[v].Position;
                    if (vertices[v].Color.a == 0
                        || (p0 == vertices[v + 1].Position && p0 == vertices[v + 2].Position && p0 == vertices[v + 3].Position))
                        continue;
                    result.Add(texture);
                }
            }
            return result;
        }

        /// <summary>
        /// As páginas do sprite de efeito real. Uma animação importada vem de <c>sprite/이팩트</c> (ou da pasta de um sprite extra, PLAN-0008 D25, em <paramref name="folder"/>); um sprite parado (D54) é uma
        /// animação em memória, e a folha importada (guardada por hash, sem a pasta de origem) leva o nome do sprite.
        /// </summary>
        Texture[] SpritePages(string name, string folder = "/이팩트/")
        {
            var sprites = stage.Runtime.SpriteAnimations;
            Assert.IsTrue(sprites.TryGet(name, out var animation, out string problem), problem);
            string path = AssetDatabase.GetAssetPath(animation);
            if (path.Length > 0)
                StringAssert.Contains(folder, path, name);
            else
                StringAssert.Contains("/" + name + "_", AssetDatabase.GetAssetPath(animation.Sprites[0]), name);
            return sprites.QuadsOf(animation).Pages.Cast<Texture>().ToArray();
        }

        [Test]
        public void FireBall_DrawsItsRealSprite_FR13()
        {
            Bind(FireBall, 1);
            var p = (ProjectileParams)asset.Authored.Params;
            var pages = SpritePages(p.SpriteName);
            foreach (int launch in p.LaunchTicks)
                foreach (int tick in new[] { launch, launch + p.FlightTicks / 2 })
                {
                    var drawn = Draw(tick);
                    Assert.IsNotEmpty(drawn, "tick " + tick);
                    Assert.IsTrue(drawn.All(pages.Contains), "só páginas do sprite no tick " + tick);
                }
        }

        [Test]
        public void FireBolt_DrawsArrowsRingAndRealSparkSprite_FR13()
        {
            Bind(FireBolt, 5);
            var p = (FallPerHitParams)asset.Authored.Params;
            var sparkPages = SpritePages(p.SparkSprite);
            var arrows = asset.Textures.Skip(p.FirstTexture).Take(p.TextureCount).Cast<Texture>().ToArray();

            Assert.IsTrue(Draw(p.FirstTick).Any(arrows.Contains), "flecha no primeiro tick");
            int land = procedure.HitTick(asset, 0, Seed);
            Assert.Greater(land, p.FirstTick);
            Assert.IsTrue(Draw(land + 1).Contains(asset.Textures[p.RingTexture]), "anel depois do pouso");
            // o quadro do sprite varia com o tick: basta aparecer em alguns nascimentos
            Assert.IsTrue(Enumerable.Range(1, 8).Any(k => Draw(k * p.SparkEvery).Any(sparkPages.Contains)), "faíscas");
        }

        [Test]
        public void ColdBolt_DrawsItsArrowThenItsRing_FR10()
        {
            Bind(ColdBolt, 5);
            var p = (FallPerHitParams)asset.Authored.Params;
            Texture arrow = asset.Textures[p.FirstTexture], ring = asset.Textures[p.RingTexture];

            var first = Draw(p.FirstTick);
            Assert.AreEqual(2, first.Count(t => t == arrow), "duas faixas cruzadas");
            Assert.AreEqual(2, first.Count, "só a flecha no primeiro tick");
            var landed = Draw(procedure.HitTick(asset, 0, Seed) + 1);
            Assert.IsTrue(landed.Contains(ring), "anel depois do pouso");
            Assert.IsTrue(landed.All(t => t == arrow || t == ring), "sem faíscas");
        }

        [Test]
        public void SoulStrike_DrawsItsRealSpriteForEveryHit_FR13()
        {
            Bind(SoulStrike, 5);
            var p = (ArcPerHitParams)asset.Authored.Params;
            var pages = SpritePages(p.SpriteName);
            for (int hit = 0; hit < 5; hit++)
            {
                var drawn = Draw(procedure.HitTick(asset, hit, Seed) - p.FlightTicks / 2);
                Assert.IsNotEmpty(drawn, "golpe " + hit);
                Assert.IsTrue(drawn.All(pages.Contains), "só páginas do sprite no golpe " + hit);
            }
        }

        [Test]
        public void Burst_DrawsItsDiscAndRays_FR10()
        {
            Bind(Burst16, 1);
            var p = (BurstParams)asset.Authored.Params;
            foreach (int tick in new[] { 0, 20, 38 })
            {
                var drawn = Draw(tick);
                Assert.AreEqual(10, drawn.Count(t => t == asset.Textures[p.DiscTexture]), "disco no tick " + tick);
                Assert.AreEqual(p.RayCount, drawn.Count(t => t == asset.Textures[p.RayTexture]), "raios no tick " + tick);
            }
        }

        [Test]
        public void Auras_DrawTheirBandsThroughTheLoop_FR10()
        {
            foreach (var aura in AuraEntries)
            {
                TearDown();
                Bind(AuraKey(aura.Id), 1);
                foreach (int tick in new[] { 5, 30, aura.Length - 1 })
                {
                    var drawn = Draw(tick);
                    Assert.IsNotEmpty(drawn, aura.Id + " no tick " + tick);
                    Assert.IsTrue(drawn.All(t => t == asset.Textures[0]), aura.Id + " textura no tick " + tick);
                }
            }
        }

        [Test]
        public void PerformerCones_DrawBothLayersWithTheBubbleOfTheTick_FR10()
        {
            foreach (var cone in ConeEntries)
            {
                TearDown();
                Bind(ConeKey(cone.Id), 1);
                var p = (PerformerConesParams)asset.Authored.Params;
                foreach (int tick in new[] { 0, 26, 40, 116 })
                {
                    var drawn = Draw(tick);
                    Assert.AreEqual(2 * p.Cones.Length * 20, drawn.Count, cone.Id + " no tick " + tick);
                    var picture = asset.Textures[(tick + 1) % p.TextureCount];
                    Assert.IsTrue(drawn.All(t => t == picture), cone.Id + " textura no tick " + tick);
                }
            }
        }

        [Test]
        public void SpikeLines_DrawTheLineAndTheCluster_FR10()
        {
            Bind(SpikeLine27, 1);
            Assert.AreEqual(4, Draw(0).Count, "um espinho no primeiro tick");
            Assert.Greater(Draw(20).Count, 4, "a linha cresce");

            TearDown();
            Bind(SpikeLine28, 1);
            var drawn = Draw(0);
            Assert.AreEqual(4 * 8, drawn.Count, "oito espinhos de uma vez");
            Assert.IsTrue(drawn.All(t => t == asset.Textures[0]));
        }

        [Test]
        public void LayeredParts_DrawEveryPartWithItsTextureOrRealSprite_FR10()
        {
            foreach (var entry in LayeredEntries)
            {
                TearDown();
                Bind(LayeredKey(entry.Id), 1);
                var p = (LayeredPartsParams)asset.Authored.Params;
                // No tick 5, ou no primeiro nascimento quando nada nasce antes dele (o Cavalo-de-Pau, 170, começa no tick 7).
                int tick = Math.Max(5, p.Parts.Min(part => part.FirstTick));
                var drawn = Draw(tick);
                Assert.IsNotEmpty(drawn, entry.Id + " no tick " + tick);
                var own = new List<Texture>();                        // o que as partes podem desenhar
                foreach (var part in p.Parts)
                {
                    // Partes de sprite: as partículas e o billboard com SpriteName (os anjos da Bênção, 42); partículas sem
                    // SpriteName são de textura (a areia, 310).
                    if (!string.IsNullOrEmpty(part.SpriteName))
                    {
                        var pages = SpritePages(part.SpriteName);
                        Assert.IsTrue(drawn.Any(pages.Contains), entry.Id + " parte de sprite " + part.SpriteName);
                        own.AddRange(pages);
                    }
                    else
                    {
                        Assert.IsTrue(drawn.Contains(asset.Textures[part.Texture]), entry.Id + " parte " + part.Kind);
                        own.Add(asset.Textures[part.Texture]);
                    }
                }
                Assert.IsTrue(drawn.All(own.Contains), entry.Id + " só texturas e páginas das partes");
                Assert.IsEmpty(Draw(p.LengthTicks), entry.Id + " depois da duração");
            }
        }

        // Bênção (42): a escala vem do GIF do browiki, medida em proporção ao personagem (decisão do owner, 2026-12-09):
        // anjos à altura da cabeça, brilho de duas células de lado, faíscas bem menores que um anjo; os ritmos são os do
        // rustnarok.
        [Test]
        public void LayeredParts_BlessingScaleFollowsTheGif_FR10()
        {
            var p = (LayeredPartsParams)Load(LayeredKey(42)).Authored.Params;
            Assert.AreEqual(new Vector2(5f, 5f), p.Parts[0].Half, "meia largura do brilho");
            for (int i = 1; i <= 4; i++) Assert.AreEqual(20f, p.Parts[i].Lift, "altura do anjo " + i);
            Assert.AreEqual(0.45f, p.Parts[5].Scale.Min, 1e-5f, "escala das faíscas");
            Assert.AreEqual(0.45f, p.Parts[5].Scale.Max, 1e-5f, "escala das faíscas");
            Assert.AreEqual(150, p.LengthTicks, "ritmo do rustnarok");
        }

        // Chutar Areia (310; first.rs SPRINKLE_SAND): 80 grãos de thunder_center.bmp em tom de areia, somados, que nascem nos
        // ticks 2 a 11, sobem e derivam por 53 ticks onde o alvo estava, num efeito de 300 ticks. Tamanho e espalhamento
        // conferidos no GIF do browiki em proporção ao personagem: os do rustnarok (meia diagonal 0,1 a 0,55 vira meia largura).
        [Test]
        public void LayeredParts_SprinkleSandSpecksAsTheReference_FR10()
        {
            var p = (LayeredPartsParams)Load(LayeredKey(310)).Authored.Params;
            Assert.AreEqual(300, p.LengthTicks);
            Assert.IsFalse(p.FollowsAnchor, "fica onde nasceu");
            var sand = p.Parts[0];
            Assert.IsEmpty(sand.SpriteName, "partículas de textura");
            Assert.AreEqual((2, 1, 11, 8, 53), (sand.FirstTick, sand.EveryTicks, sand.LastTick, sand.Count, sand.LifeTicks), "nascimentos e vida");
            Assert.AreEqual((15f, 135f, 9, 8, 3f), (sand.Alpha.Step, sand.Alpha.Max, sand.Alpha.RiseTicks, sand.Alpha.FallFrom, sand.Alpha.FallStep), "sparkle_alpha");
            Assert.AreEqual(new Color32(0xFA, 0xFA, 0x96, 0xFF), (Color32)sand.Color);
            Assert.IsTrue(sand.Additive);
            Assert.AreEqual((0f, 4f), (sand.Around.Min, sand.Around.Max), "até 4 dos pés");
            Assert.AreEqual((0f, 0.09f), (sand.Run.Min, sand.Run.Max), "deriva por tick");
            Assert.AreEqual((0.2f, 0.59f), (sand.Rise.Min, sand.Rise.Max), "subida por tick");
            Assert.AreEqual(0.1f / Mathf.Sqrt(2f), sand.Scale.Min, 1e-5f, "meia largura");
            Assert.AreEqual(0.55f / Mathf.Sqrt(2f), sand.Scale.Max, 1e-5f, "meia largura");
            Assert.AreEqual(-5f, sand.SpinPerTick);
        }

        // As flechas desenham o sprite real do catálogo de efeitos (PLAN-0008 D25: skel_archer_arrow, o asset de sprite/npc):
        // nada na espera, todas no mesmo tick depois dela, nada depois da chegada.
        [TestCase(ArrowsCell, 8)]
        [TestCase(ArrowsTarget, 9)]
        public void Arrows_DrawTheArrowSpriteAfterTheWait_FR10(string key, int arrows)
        {
            Bind(key, 1);
            var p = (ProjectileParams)asset.Authored.Params;
            var pages = SpritePages(p.SpriteName, "/npc/");
            Assert.IsEmpty(Draw(p.WaitTicks - 1), "espera");
            foreach (int tick in new[] { p.WaitTicks, p.WaitTicks + p.FlightTicks / 2, p.WaitTicks + p.FlightTicks })
            {
                var drawn = Draw(tick);
                Assert.AreEqual(arrows, drawn.Count, "flechas no tick " + tick);
                Assert.IsTrue(drawn.All(pages.Contains), "só páginas da flecha no tick " + tick);
            }
            Assert.IsEmpty(Draw(p.WaitTicks + p.FlightTicks + 1), "depois da chegada");
        }

        // O golpe padrão (effects.rs HitSpark): 50 ticks, anel de 10 lados de ring_blue a 10 RO, raios 5 e 10, funil 3,5, por
        // 10 ticks; quatro faíscas de particle1, brancas no 0 e #141414 no 180 (EF_HITDARK). A escala das faíscas é a da referência.
        [TestCase(Hit0, 255)]
        [TestCase(Hit180, 20)]
        [TestCase(HitGold, 255)]
        public void Hits_HaveTheReferenceValues_FR10(string key, int grey)
        {
            var a = Load(key);
            var p = (HitSparkParams)a.Authored.Params;
            Assert.AreEqual((50, 0, 10, 10), (p.LengthTicks, p.RingTexture, p.RingTicks, p.RingSides));
            Assert.AreEqual((10f, 5f, 10f, 3.5f), (p.RingHeightRo, p.RingInnerRo, p.RingOuterRo, p.RingFunnelRo));
            Assert.AreEqual("particle1", p.SparkSprite);
            Color32 colour = p.SparkColor;
            Assert.AreEqual((grey, grey, grey), ((int)colour.r, (int)colour.g, (int)colour.b));
            Assert.AreEqual((0.6f, 1.6f), (p.SparkScale.Min, p.SparkScale.Max));
            Assert.AreEqual((5, 6), ((int)a.Authored.SrcBlend, (int)a.Authored.DstBlend), "misturado, não somado (effects.rs: additive false)");
            AssertLine(a, "LengthTicks", Text(p.LengthTicks));
            AssertLine(a, "RingTicks", Text(p.RingTicks));
            AssertLine(a, "RingHeightRo", Text(p.RingHeightRo));
            AssertLine(a, "RingInnerRo", Text(p.RingInnerRo));
            AssertLine(a, "RingOuterRo", Text(p.RingOuterRo));
            AssertLine(a, "RingFunnelRo", Text(p.RingFunnelRo));
            AssertLine(a, "RingSides", Text(p.RingSides));
            AssertLine(a, "SparkSprite", p.SparkSprite);
            AssertLine(a, "SparkColor", "(" + colour.r + ", " + colour.g + ", " + colour.b + ")");
            AssertLine(a, "SparkScale", Text(p.SparkScale));
        }

        [TestCase(Hit0)]
        [TestCase(Hit180)]
        [TestCase(HitGold)]
        public void Hits_DrawTheRingAndTheSparkSprite_FR10(string key)
        {
            Bind(key, 1);
            var ring = asset.Textures[0];
            var pages = SpritePages("particle1");
            var first = Draw(0);
            Assert.AreEqual(10, first.Count(t => t == ring), "dez lados do anel");
            Assert.IsTrue(first.Any(pages.Contains), "as faíscas");
            Assert.IsTrue(first.All(t => t == ring || pages.Contains(t)), "só o anel e as faíscas");
            Assert.IsFalse(Draw(10).Contains(ring), "o anel some no tick 10");
            Assert.IsEmpty(Draw(30), "nenhuma faísca vive 30 ticks");
        }

        [Test]
        public void Stone_DrawsItsTextureAlongTheFlight_FR10()
        {
            Bind(Stone308, 1);
            var p = (ProjectileParams)asset.Authored.Params;
            foreach (int tick in new[] { 0, 3, p.FlightTicks / 2, p.FlightTicks })
            {
                var drawn = Draw(tick);
                Assert.IsNotEmpty(drawn, "tick " + tick);
                Assert.IsTrue(drawn.All(t => t == asset.Textures[p.Texture]), "só a pedra no tick " + tick);
            }
            Assert.AreEqual(4, Draw(3).Count, "a pedra e as três cópias");
            Assert.IsEmpty(Draw(p.LaunchTicks.Max() + p.FlightTicks + 1), "depois da chegada da última");
        }

        // Aqua Benedicta (39; first.rs HOLY_WATER): a garrafa, um sprite de 42 quadros acima dos pés, um quadro a cada dois
        // ticks, até a idade 82 de um efeito de 100 ticks; altura pelo GIF (decisão do owner, 2026-12-09).
        [Test]
        public void LayeredParts_HolyWaterBottleIsOneAnimatedSprite_FR10()
        {
            var p = (LayeredPartsParams)Load(LayeredKey(39)).Authored.Params;
            Assert.AreEqual(100, p.LengthTicks);
            Assert.IsTrue(p.FollowsAnchor, "segue a unidade");
            var bottle = p.Parts[0];
            Assert.AreEqual("성수뜨기", bottle.SpriteName);
            Assert.AreEqual(82, bottle.LifeTicks);
            Assert.AreEqual(32f, bottle.FrameMs, 1e-5f, "dois ticks de 16 ms por quadro");
            Assert.AreEqual(20f, bottle.Lift, "altura pelo GIF");
            Assert.AreEqual(1f, bottle.Scale.Min, 1e-5f, "tamanho natural");
        }

        // Cavalo-de-Pau (170; first.rs CART_REVOLUTION): um anel amarelo por cima da cena e uma cúpula nos ticks 7 e 20, cada
        // um por 20 ticks, num efeito de 50 ticks que fica onde nasceu; os ritmos são os do rustnarok (plano 4.9).
        [Test]
        public void LayeredParts_CartRevolutionRingAndDomeAtTicks7And20_FR10()
        {
            Bind(LayeredKey(170), 1);
            var p = (LayeredPartsParams)asset.Authored.Params;
            Assert.AreEqual(50, p.LengthTicks);
            Assert.IsFalse(p.FollowsAnchor, "fica onde nasceu");
            foreach (var part in p.Parts)
            {
                Assert.AreEqual((7, 13, 20, 1, 20), (part.FirstTick, part.EveryTicks, part.LastTick, part.Count, part.LifeTicks), part.Kind + " nascimentos");
            }
            var ring = p.Parts[0];
            Assert.IsTrue(ring.Overlay, "o anel sem teste de profundidade (top_meshes)");
            Assert.AreEqual((12f, 60f, 5, 4, 4f), (ring.Alpha.Step, ring.Alpha.Max, ring.Alpha.RiseTicks, ring.Alpha.FallFrom, ring.Alpha.FallStep), "cart_ring_alpha");
            Assert.AreEqual(10, ring.Segments);
            var dome = p.Parts[1];
            Assert.IsFalse(dome.Overlay);
            Assert.AreEqual(240f / 7f, dome.Alpha.Step, 1e-4f, "cart_dome_alpha");
            Assert.AreEqual((171f, 5, 4), (dome.Alpha.Max, dome.Alpha.RiseTicks, dome.Alpha.FallFrom));
            Assert.AreEqual(171f / 15f, dome.Alpha.FallStep, 1e-4f, "cart_dome_alpha: o que falta em 15 ticks");
            Assert.AreEqual((5, 10, 3f), (dome.Rows, dome.Segments, dome.TurnPerTick));
            // Escala pelo GIF do browiki, em proporção à altura do personagem: os raios do rustnarok × 0,9.
            Assert.AreEqual(1.35f * 0.9f, dome.RadiusSpeed, 1e-4f, "cúpula");
            Assert.AreEqual(-0.016875f * 0.9f, dome.RadiusCurve, 1e-6f, "cúpula");
            Assert.AreEqual(1.75f * 0.9f, ring.RadiusSpeed, 1e-4f, "anel");
            Assert.AreEqual(-0.021875f * 0.9f, ring.RadiusCurve, 1e-6f, "anel");
            Assert.AreEqual(5f * 0.9f, ring.MaxWidth, 1e-4f, "anel");

            Assert.IsEmpty(Draw(6), "nada antes do tick 7");
            foreach (int tick in new[] { 7, 26, 27, 38 }) Assert.IsNotEmpty(Draw(tick), "tick " + tick);
            Assert.IsEmpty(Draw(39), "na última idade (19) o alpha das duas partes chega a 0");
            Assert.IsEmpty(Draw(40), "o segundo já acabou");
        }

        // O lock-on (60) segue o alvo em laço; o marcador de célula (513) fica onde nasceu (SPEC-0014 FR-10).
        [TestCase(60, true)]
        [TestCase(513, false)]
        public void LayeredParts_LockOnFollowsAndCellMarkerStays_FR10(int id, bool follows)
        {
            Bind(LayeredKey(id), 1);
            var p = (LayeredPartsParams)asset.Authored.Params;
            Assert.AreEqual(follows, p.FollowsAnchor, id + " segue a âncora");
            foreach (int tick in new[] { 0, p.LengthTicks / 2, p.LengthTicks - 2 })
            {
                var drawn = Draw(tick);
                Assert.AreEqual(p.Parts.Length, drawn.Count, id + " um quadrado por parte no tick " + tick);
                Assert.IsTrue(drawn.All(t => t == asset.Textures[0]), id + " textura no tick " + tick);
            }
            // O laço emenda: no fim da volta o giro e a cor de cada parte estão onde começaram.
            foreach (var decal in p.Parts)
            {
                Assert.AreEqual(0f, Mathf.Repeat(decal.TurnPerTick * p.LengthTicks, 360f), 1e-3f, id + " giro inteiro na volta");
                Assert.AreEqual(0f, Mathf.Repeat(p.LengthTicks, decal.ColorTicks), 1e-3f, id + " cor inteira na volta");
            }
        }

        // Escudo Mágico (315; rustnarok effects.rs, Banded 315): três paredes rosa aninhadas (altura 34, 37, 40 RO; raio 3,6,
        // 3,3, 3,0), alpha_down #FF59B6 somado, de topo ondulante, que ficam até a unidade sair (SPEC-0014 D39, PLAN-0014 4.9).
        [Test]
        public void SafetyWall_ThreePinkWallsThatStay_FR10()
        {
            var a = Load(SafetyWall315);
            var p = (RisingBandsParams)a.Authored.Params;
            Assert.AreEqual(2, a.Authored.DstBlend, "somado");
            Assert.AreEqual(3, p.Bands.Length);
            Assert.AreEqual(0, p.Sparkles.Count, "sem brilhos");
            var heights = new[] { 34f, 37f, 40f };
            var radii = new[] { 3.6f, 3.3f, 3.0f };
            for (int i = 0; i < 3; i++)
            {
                var band = p.Bands[i];
                Assert.AreEqual(RisingBandMotion.Wall, band.Motion);
                Assert.AreEqual((Color32)new Color32(0xFF, 0x59, 0xB6, 0xFF), (Color32)band.Color, "cor " + i);
                Assert.AreEqual(1, band.Passes.Length);
                Assert.AreEqual((heights[i], radii[i], 0f, 90f, 4 - i), (band.Passes[0].Height, band.Passes[0].Radius,
                    band.Passes[0].HeightRandom, band.Passes[0].LeanDegrees, band.Passes[0].WaveSpeed), "parede " + i);
                Assert.Greater(band.FadeAge, 3000, "fica acesa por quase um minuto");
            }
            Assert.Greater(p.LengthTicks, p.Bands[0].FadeAge + 37, "a volta dura até a última parede apagar");

            Bind(SafetyWall315, 1);
            Assert.IsTrue(Draw(3000).Contains(asset.Textures[0]), "as paredes ainda estão de pé no tick 3000");
        }

        [TestCase(Heal312)]
        [TestCase(Heal320)]
        [TestCase(Heal253)]
        [TestCase(Heal313)]
        [TestCase(Heal325)]
        [TestCase(Heal1143)]
        [TestCase(Heal1144)]
        [TestCase(SafetyWall315)]
        public void Heal_DrawsBandsSparklesAndFlash_FR13(string key)
        {
            Bind(key, 1);
            var p = (RisingBandsParams)asset.Authored.Params;
            foreach (int tick in new[] { 5, 20, 40 })
            {
                var drawn = Draw(tick);
                foreach (var band in p.Bands) Assert.IsTrue(drawn.Contains(asset.Textures[band.Texture]), "faixa no tick " + tick);
                if (p.Sparkles.Count > 0)
                    Assert.IsTrue(drawn.Contains(asset.Textures[p.Sparkles.Texture]), "brilhos no tick " + tick);
            }
            if (p.Sparkles.Count > 0 && p.Sparkles.FlashTexture >= 0)
                Assert.IsTrue(Enumerable.Range(0, p.LengthTicks).Any(t => Draw(t).Contains(asset.Textures[p.Sparkles.FlashTexture])),
                    "clarão");
        }
    }
}
