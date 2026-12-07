using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Effects;
using UnityEngine;

namespace Uninarok.RoImport.Tests.Effects
{
    /// <summary>
    /// SPEC-0012 FR-12, FR-10 (PLAN-0012 4.13): o parser das linhas <c>part</c>, <c>ring</c>, <c>spr</c> e <c>func quake</c>.
    /// Todas as linhas são sintéticas; a única leitura de arquivo é a do effect-parameters.md, como texto.
    /// </summary>
    public class RoEffectRowParserTests
    {
        const float Tolerance = 1e-4f;
        const string SpriteFolder = "data/sprite/이팩트/";

        // ----- auxiliares -----

        static string Part(string parameters) => "part\t901\t2D\t" + parameters;
        static string Ring(string parameters) => "ring\t902\t" + parameters;
        static string Spr(string parameters) => "spr\t903\tsynthetic\t0\t" + parameters;

        static RoEffectRow Row(string line, int lineNumber = 1)
        {
            Assert.That(RoEffectRowParser.TryParseLine(line, lineNumber, out var row, out var error), Is.True, error);
            Assert.That(error, Is.Null.Or.Empty);
            return row;
        }

        static EffectRowData Data(string line) => RoEffectRowParser.ToData(Row(line), new List<string>(), new List<string>());

        static void Range(EffectRange actual, float min, float max, string what)
        {
            Assert.That(actual.Min, Is.EqualTo(min).Within(Tolerance), what + ".Min");
            Assert.That(actual.Max, Is.EqualTo(max).Within(Tolerance), what + ".Max");
        }

        static void Fixed(EffectRange actual, float value, string what) => Range(actual, value, value, what);

        static void Near(float actual, float expected, string what)
            => Assert.That(actual, Is.EqualTo(expected).Within(Tolerance), what);

        static string[] Names(RoEffectRow row) => row.Parameters.Select(p => p.Key + "=" + p.Value).ToArray();

        // ----- linhas -----

        [Test]
        public void PartLine_IsRead()
        {
            var row = Row("part\t901\t3D\tduration=250;posz=2", 42);
            Assert.That(row.Kind, Is.EqualTo(RoEffectRowKind.Part));
            Assert.That(row.EffectId, Is.EqualTo(901));
            Assert.That(row.Space, Is.EqualTo("3D"));
            Assert.That(row.Line, Is.EqualTo(42));
            Assert.That(Names(row), Is.EqualTo(new[] { "duration=250", "posz=2" }));

            var data = RoEffectRowParser.ToData(row, new List<string>(), new List<string>());
            Assert.That(data.Space, Is.EqualTo(EffectRowSpace.ThreeD));
            Assert.That(data.SourceLine, Is.EqualTo(42));
            Assert.That(data.Parameters, Is.EqualTo(new[] { "duration=250", "posz=2" }));
            Assert.That(data.Unhandled, Is.Empty);
            Assert.That(Data("part\t901\t2D\tposz=1").Space, Is.EqualTo(EffectRowSpace.TwoD));
        }

        [Test]
        public void RingLine_IsRead()
        {
            var row = Row("ring\t902\ttextureName=synthetic;height=3", 7);
            Assert.That(row.Kind, Is.EqualTo(RoEffectRowKind.Ring));
            Assert.That(row.EffectId, Is.EqualTo(902));
            Assert.That(row.Line, Is.EqualTo(7));
            Assert.That(Names(row), Is.EqualTo(new[] { "textureName=synthetic", "height=3" }));
        }

        [Test]
        public void SprLine_IsRead()
        {
            var row = Row("spr\t903\tsynthetic\t1\tscale=2;frame=1");
            Assert.That(row.Kind, Is.EqualTo(RoEffectRowKind.Spr));
            Assert.That(row.EffectId, Is.EqualTo(903));
            Assert.That(row.Sprite, Is.EqualTo("synthetic"));
            Assert.That(row.Follows, Is.True);
            Assert.That(Names(row), Is.EqualTo(new[] { "scale=2", "frame=1" }));

            var data = RoEffectRowParser.ToData(row, new List<string>(), new List<string>());
            Assert.That(data.SpriteName, Is.EqualTo("synthetic"));
            Assert.That(data.Follows, Is.True);
            Assert.That(data.AttachedEntity, Is.True);
        }

        [Test]
        public void SprLine_WithDashHasNoParameters()
        {
            var row = Row(Spr("-"));
            Assert.That(row.Follows, Is.False);
            Assert.That(row.Parameters, Is.Empty);
            Assert.That(RoEffectRowParser.ToData(row, new List<string>(), new List<string>()).Unhandled, Is.Empty);
        }

        [Test]
        public void QuakeLine_IsRead()
        {
            var row = Row("func\t904\tquake\t800\t650", 3);
            Assert.That(row.Kind, Is.EqualTo(RoEffectRowKind.Quake));
            Assert.That(row.EffectId, Is.EqualTo(904));
            Assert.That(row.DelayMs, Is.EqualTo(800));
            Assert.That(row.DurationMs, Is.EqualTo(650));
            Assert.That(row.Line, Is.EqualTo(3));
        }

        [TestCase("# part <effect id> <2D|3D> <name=value;...>")]
        [TestCase("")]
        [TestCase("str\t10\tsynthetic\t-\t0")]
        [TestCase("skill\t1\tbegin\t2")]
        public void OtherLines_AreSkippedWithoutError(string line)
        {
            Assert.That(RoEffectRowParser.TryParseLine(line, 1, out _, out var error), Is.False);
            Assert.That(error, Is.Null.Or.Empty);
        }

        // ----- cada parâmetro no seu campo -----

        sealed class ParameterCase
        {
            public string Name;
            public string Line;
            public Action<EffectRowData, List<string>> Check;
        }

        static IEnumerable<TestCaseData> ParameterSource()
            => BuildParameterCases().Select(c => new TestCaseData(c.Name).SetName("Parameter_LandsInItsField(" + c.Name + ")"));

        static List<ParameterCase> BuildParameterCases()
        {
            var cases = new List<ParameterCase>();
            void Add(string name, string line, Action<EffectRowData> check)
                => cases.Add(new ParameterCase { Name = name, Line = line, Check = (d, _) => check(d) });
            void AddTexture(string name, string line, params string[] sources)
                => cases.Add(new ParameterCase
                {
                    Name = name,
                    Line = line,
                    Check = (d, textures) =>
                    {
                        Assert.That(textures, Is.EqualTo(sources));
                        Assert.That(d.FirstTexture, Is.EqualTo(0));
                        Assert.That(d.TextureCount, Is.EqualTo(sources.Length));
                    },
                });
            void P(string name, string value, Action<EffectRowData> check) => Add(name, Part(name + "=" + value), check);
            void R(string name, string value, Action<EffectRowData> check) => Add(name, Ring(name + "=" + value), check);
            void S(string name, string value, Action<EffectRowData> check) => Add(name, Spr(name + "=" + value), check);

            // Âncora, entidades e trajeto
            P("attachedEntity", "true", d => Assert.That(d.AttachedEntity, Is.True));
            P("toSrc", "true", d => Assert.That(d.Trajectory, Is.EqualTo(EffectTrajectory.ToSrc)));
            P("fromSrc", "true", d => Assert.That(d.Trajectory, Is.EqualTo(EffectTrajectory.FromSrc)));
            P("rotateToTarget", "true", d => Assert.That(d.RotateToTarget, Is.True));
            P("arc", "4.5", d => Near(d.Arc, 4.5f, "Arc"));
            P("retreat", "3", d => Near(d.Retreat, 3f, "Retreat"));
            P("soulStrikePattern", "true", d => Assert.That(d.SidePattern, Is.EqualTo(EffectSidePattern.SoulStrike)));
            P("drainPattern", "true", d => Assert.That(d.SidePattern, Is.EqualTo(EffectSidePattern.Drain)));
            P("zOffsetStart", "3", d => Near(d.ZOffsetStart, 3f, "ZOffsetStart"));
            P("zOffset", "2", d => Near(d.ZOffset, 2f, "ZOffset"));

            // Cópias e tempo
            P("duplicate", "-1", d => Assert.That(d.Duplicate, Is.EqualTo(-1)));
            P("timeBetweenDupli", "150", d => Near(d.TimeBetweenDupli, 150f, "TimeBetweenDupli"));
            P("duration", "400", d => Fixed(d.Duration, 400f, "Duration"));
            P("durationRand", "200,350", d => Range(d.Duration, 200f, 350f, "Duration"));
            P("delayStart", "120", d => Near(d.DelayStart, 120f, "DelayStart"));
            S("delay", "500", d => Near(d.SprDelay, 500f, "SprDelay"));
            P("delayLate", "250", d => Near(d.DelayLate, 250f, "DelayLate"));
            P("delayOffset", "400", d => Near(d.DelayLate, 400f, "DelayLate"));
            P("repeat", "true", d => Assert.That(d.Repeat, Is.True));
            R("repeatDelay", "-300", d => Near(d.RepeatDelay, -300f, "RepeatDelay"));

            // Posição
            P("posx", "-2", d => { Fixed(d.PosX.Start, -2f, "PosX.Start"); Fixed(d.PosX.End, -2f, "PosX.End"); });
            P("posy", "3", d => { Fixed(d.PosY.Start, 3f, "PosY.Start"); Fixed(d.PosY.End, 3f, "PosY.End"); });
            P("posz", "4", d => { Fixed(d.PosZ.Start, 4f, "PosZ.Start"); Fixed(d.PosZ.End, 4f, "PosZ.End"); });
            P("posxStart", "1.5", d => Fixed(d.PosX.Start, 1.5f, "PosX.Start"));
            P("posyStart", "2.5", d => Fixed(d.PosY.Start, 2.5f, "PosY.Start"));
            P("poszStart", "3.5", d => Fixed(d.PosZ.Start, 3.5f, "PosZ.Start"));
            P("posyEnd", "6", d => Fixed(d.PosY.End, 6f, "PosY.End"));
            P("poszEnd", "7", d => Fixed(d.PosZ.End, 7f, "PosZ.End"));
            P("posxRand", "1.5", d => OneDraw(d.PosX, -1.5f, 1.5f, "PosX"));
            P("posyRand", "1", d => OneDraw(d.PosY, -1f, 1f, "PosY"));
            P("poszRand", "2", d => OneDraw(d.PosZ, -2f, 2f, "PosZ"));
            P("posxStartRand", "3", d => Range(d.PosX.Start, -3f, 3f, "PosX.Start"));
            P("posyStartRand", "4", d => Range(d.PosY.Start, -4f, 4f, "PosY.Start"));
            P("poszStartRand", "5", d => Range(d.PosZ.Start, -5f, 5f, "PosZ.Start"));
            P("posxEndRand", "6", d => Range(d.PosX.End, -6f, 6f, "PosX.End"));
            P("posyEndRand", "7", d => Range(d.PosY.End, -7f, 7f, "PosY.End"));
            P("poszEndRand", "8", d => Range(d.PosZ.End, -8f, 8f, "PosZ.End"));
            Add("posxStartRandMiddle", Part("posxStartRand=1;posxStartRandMiddle=10"), d => Range(d.PosX.Start, 9f, 11f, "PosX.Start"));
            Add("posyStartRandMiddle", Part("posyStartRand=1;posyStartRandMiddle=10"), d => Range(d.PosY.Start, 9f, 11f, "PosY.Start"));
            Add("poszStartRandMiddle", Part("poszStartRand=1;poszStartRandMiddle=10"), d => Range(d.PosZ.Start, 9f, 11f, "PosZ.Start"));
            Add("poszEndRandMiddle", Part("poszEndRand=1;poszEndRandMiddle=6"), d => Range(d.PosZ.End, 5f, 7f, "PosZ.End"));
            P("posySmooth", "true", d => Assert.That(d.PosY.Smooth, Is.True));
            P("poszSmooth", "true", d => Assert.That(d.PosZ.Smooth, Is.True));
            R("posZ", "1.5", d => Near(d.RingOffset.z, 1.5f, "RingOffset.z"));

            // Tamanho
            P("size", "9", d => { Sizes(d.SizeX, 9f, 9f, "SizeX"); Sizes(d.SizeY, 9f, 9f, "SizeY"); });
            P("sizeStart", "220", d => { Fixed(d.SizeX.Start, 220f, "SizeX.Start"); Fixed(d.SizeY.Start, 220f, "SizeY.Start"); });
            P("sizeEnd", "70", d => { Fixed(d.SizeX.End, 70f, "SizeX.End"); Fixed(d.SizeY.End, 70f, "SizeY.End"); });
            P("sizeX", "15", d => { Sizes(d.SizeX, 15f, 15f, "SizeX"); Sizes(d.SizeY, 0f, 0f, "SizeY"); });
            P("sizeY", "45", d => { Sizes(d.SizeX, 0f, 0f, "SizeX"); Sizes(d.SizeY, 45f, 45f, "SizeY"); });
            P("sizeStartX", "10", d => Fixed(d.SizeX.Start, 10f, "SizeX.Start"));
            P("sizeStartY", "11", d => Fixed(d.SizeY.Start, 11f, "SizeY.Start"));
            P("sizeEndX", "12", d => Fixed(d.SizeX.End, 12f, "SizeX.End"));
            P("sizeEndY", "13", d => Fixed(d.SizeY.End, 13f, "SizeY.End"));
            Add("sizeRand", Part("size=50;sizeRand=5"), d => { OneDraw(d.SizeX, 45f, 55f, "SizeX"); OneDraw(d.SizeY, 45f, 55f, "SizeY"); });
            P("sizeRandY", "15", d => OneDraw(d.SizeY, 85f, 115f, "SizeY"));
            Add("sizeRandYMiddle", Part("sizeRandY=15;sizeRandYMiddle=45"), d => OneDraw(d.SizeY, 30f, 60f, "SizeY"));
            P("sizeRandStartX", "25,40", d => Range(d.SizeX.Start, 25f, 40f, "SizeX.Start"));
            P("sizeRandStartY", "10,12", d => Range(d.SizeY.Start, 10f, 12f, "SizeY.Start"));
            P("sizeRandEndY", "250,300", d => Range(d.SizeY.End, 250f, 300f, "SizeY.End"));
            P("sizeDelta", "30", d => Near(d.SizeDelta, 30f, "SizeDelta"));
            P("sizeSmooth", "true", d => { Assert.That(d.SizeX.Smooth, Is.True); Assert.That(d.SizeY.Smooth, Is.True); });

            // Rotação
            P("angle", "180", d => Fixed(d.Angle, 180f, "Angle"));
            P("angleRand", "50,85", d => Range(d.Angle, 50f, 85f, "Angle"));
            P("rotate", "true", d => Assert.That(d.Rotate, Is.True));
            Add("toAngle", Part("rotate=true;toAngle=-360"), d => Near(d.ToAngle, -360f, "ToAngle"));
            R("angleX", "-90", d => Near(d.Tilt.x, -90f, "Tilt.x"));
            R("angleY", "26.5", d => Near(d.Tilt.y, 26.5f, "Tilt.y"));
            P("rotateWithCamera", "true", d => Assert.That(d.RotateWithCamera, Is.True));
            P("rotatePosX", "3", d => Near(d.OrbitRadius.x, 3f, "OrbitRadius.x"));
            P("rotatePosY", "2", d => Near(d.OrbitRadius.y, 2f, "OrbitRadius.y"));
            P("nbOfRotation", "8", d => Near(d.OrbitTurns, 8f, "OrbitTurns"));
            // A unidade guardada da fase não é fixada pelo plano: só se exige que o valor chegue ao campo, proporcional.
            P("rotateLate", "1", d =>
            {
                Assert.That(d.OrbitPhase, Is.Not.EqualTo(0f));
                Near(Data(Part("rotateLate=2")).OrbitPhase, 2f * d.OrbitPhase, "OrbitPhase");
            });
            P("rotateLateDelta", "1", d =>
            {
                Assert.That(d.OrbitPhaseDelta, Is.Not.EqualTo(0f));
                Near(Data(Part("rotateLateDelta=2")).OrbitPhaseDelta, 2f * d.OrbitPhaseDelta, "OrbitPhaseDelta");
            });
            P("rotationClockwise", "true", d => Assert.That(d.OrbitClockwise, Is.True));

            // Cor, transparência e ordem
            P("red", "0.25", d => Near(d.Tint.r, 0.25f, "Tint.r"));
            P("green", "0.5", d => Near(d.Tint.g, 0.5f, "Tint.g"));
            P("blue", "0.75", d => Near(d.Tint.b, 0.75f, "Tint.b"));
            P("alphaMax", "0.8", d => Near(d.AlphaMax, 0.8f, "AlphaMax"));
            P("alphaMaxDelta", "-0.25", d => Near(d.AlphaMaxDelta, -0.25f, "AlphaMaxDelta"));
            S("alpha", "200", d => Near(d.SprAlpha, 200f / 255f, "SprAlpha"));
            P("fadeIn", "true", d => { Assert.That(d.FadeIn, Is.True); Assert.That(d.FadeOut, Is.False); });
            P("fadeOut", "true", d => { Assert.That(d.FadeOut, Is.True); Assert.That(d.FadeIn, Is.False); });
            R("fade", "true", d => { Assert.That(d.FadeIn, Is.True); Assert.That(d.FadeOut, Is.True); });
            P("sparkling", "true", d => Assert.That(d.Sparkling, Is.True));
            P("sparkNumber", "3", d => Fixed(d.SparkNumber, 3f, "SparkNumber"));
            P("sparkNumberRand", "3,6", d => Range(d.SparkNumber, 3f, 6f, "SparkNumber"));
            P("blendMode", "2", d => Assert.That(d.DstBlend, Is.EqualTo(2)));
            P("overlay", "true", d => Assert.That(d.Overlay, Is.True));
            S("onTop", "true", d => Assert.That(d.Overlay, Is.True));
            P("zIndex", "10", d => Assert.That(d.ZIndex, Is.EqualTo(10)));
            P("renderBeforeEntities", "true", d => Assert.That(d.RenderBeforeEntities, Is.True));
            P("shadowTexture", "true", d => Assert.That(d.ShadowTexture, Is.True));

            // Textura e sprite
            AddTexture("file", Part("file=effect/synthetic.tga"), "texture/effect/synthetic.tga");
            AddTexture("fileList", Part("fileList=effect/a.bmp,effect/b.bmp"), "texture/effect/a.bmp", "texture/effect/b.bmp");
            P("frameDelay", "40", d => Near(d.FrameDelay, 40f, "FrameDelay"));
            P("spriteName", "synthetic", d => Assert.That(d.SpriteName, Is.EqualTo("synthetic")));
            P("absoluteSpriteName", SpriteFolder + "synthetic", d => Assert.That(d.SpriteName, Is.EqualTo("synthetic")));
            P("playSprite", "true", d => Assert.That(d.PlaySprite, Is.True));
            P("circlePattern", "true", d => Assert.That(d.CirclePattern, Is.True));
            P("circleInnerSize", "2.2", d => Near(d.CircleInnerSize, 2.2f, "CircleInnerSize"));
            P("circleOuterSizeRand", "5,6", d => Range(d.CircleOuterSize, 5f, 6f, "CircleOuterSize"));

            // Cilindro
            AddTexture("textureName", Ring("textureName=synthetic"), "texture/effect/synthetic.tga");
            R("topSize", "1.65", d => Near(d.TopSize, 1.65f, "TopSize"));
            R("bottomSize", "0.37", d => Near(d.BottomSize, 0.37f, "BottomSize"));
            R("height", "-4", d => Near(d.Height, -4f, "Height"));
            R("animation", "4", d => Assert.That(d.Animation, Is.EqualTo(4)));
            R("totalCircleSides", "8", d => Assert.That(d.TotalSides, Is.EqualTo(8)));
            R("circleSides", "4", d => Assert.That(d.ShownSides, Is.EqualTo(4)));
            R("repeatTextureX", "2", d => Near(d.RepeatTextureX, 2f, "RepeatTextureX"));

            // Só spr
            S("frame", "2", d => Assert.That(d.Action, Is.EqualTo(2)));
            S("sideAction", "4", d => Assert.That(d.SideAction, Is.EqualTo(4)));
            S("firstFrame", "1", d => Assert.That(d.FirstFrame, Is.EqualTo(1)));
            S("delayFrame", "64", d => Near(d.FrameMs, 64f, "FrameMs"));
            S("frameTicks", "3", d => Assert.That(d.FrameTicks, Is.EqualTo(3)));
            S("frameTicksRan", "5", d => Assert.That(d.FrameTicksRand, Is.EqualTo(5)));
            S("drawn", "99", d => Assert.That(d.Drawn, Is.EqualTo(99)));
            S("stopAtEnd", "true", d => Assert.That(d.StopAtEnd, Is.True));
            S("hold", "true", d => Assert.That(d.Hold, Is.True));
            S("restart", "true", d => Assert.That(d.Restart, Is.True));
            S("scale", "1.2", d => Near(d.Scale, 1.2f, "Scale"));
            S("yOffset", "-7", d => Near(d.YOffset, -7f, "YOffset"));
            S("head", "true", d => Assert.That(d.Head, Is.True));

            // Som: preservado em Parameters, não é do player
            P("wav", "effect/synthetic", d => Assert.That(d.Parameters, Is.EqualTo(new[] { "wav=effect/synthetic" })));

            return cases;
        }

        static void OneDraw(EffectAxis axis, float min, float max, string what)
        {
            Range(axis.Start, min, max, what + ".Start");
            Range(axis.End, min, max, what + ".End");
            Assert.That(axis.OneDraw, Is.True, what + ".OneDraw");
        }

        static void Sizes(EffectAxis axis, float start, float end, string what)
        {
            Fixed(axis.Start, start, what + ".Start");
            Fixed(axis.End, end, what + ".End");
        }

        [TestCaseSource(nameof(ParameterSource))]
        public void Parameter_LandsInItsField(string name)
        {
            var c = BuildParameterCases().Single(x => x.Name == name);
            var textures = new List<string>();
            var data = RoEffectRowParser.ToData(Row(c.Line), textures, new List<string>());

            // shadowTexture é lido, mas ainda não desenhado (exceção do FR-12).
            var unhandled = name == "shadowTexture" ? new[] { "shadowTexture=true" } : Array.Empty<string>();
            Assert.That(data.Unhandled, Is.EqualTo(unhandled));
            c.Check(data, textures);
        }

        // Os dois nomes de atraso aparecem nos dados fora do tipo usual.
        [Test]
        public void DelayInAPart_IsTheStartDelayAndDoubtful()
        {
            var doubtful = new List<string>();
            var data = RoEffectRowParser.ToData(Row(Part("delay=500")), new List<string>(), doubtful);

            Near(data.DelayStart, 500f, "DelayStart");
            Near(data.SprDelay, 0f, "SprDelay");
            Assert.That(doubtful.Count(d => d.Contains("delay")), Is.EqualTo(1));
            Assert.That(data.Unhandled, Is.Empty);
        }

        [Test]
        public void DelayStartInASpr_IsTheSprDelay()
        {
            var data = Data(Spr("delayStart=480"));

            Near(data.SprDelay, 480f, "SprDelay");
            Near(data.DelayStart, 0f, "DelayStart");
            Assert.That(data.Unhandled, Is.Empty);
        }

        [Test]
        public void IsSpr_IsSetOnlyForSprLines_FR12()
        {
            Assert.That(Data(Spr("-")).IsSpr, Is.True);
            Assert.That(Data(Part("spriteName=synthetic")).IsSpr, Is.False);
        }

        // Duração escrita na linha (D51): HasDuration marca que o arquivo a fixou, para quem decide o padrão.
        [Test]
        public void Duration_WithDuration_SetsHasDuration()
        {
            var data = Data(Part("duration=400"));

            Assert.That(data.HasDuration, Is.True);
            Fixed(data.Duration, 400f, "Duration");
        }

        [Test]
        public void Duration_WithDurationRand_SetsHasDuration()
        {
            var data = Data(Part("durationRand=200,350"));

            Assert.That(data.HasDuration, Is.True);
            Range(data.Duration, 200f, 350f, "Duration");
        }

        [Test]
        public void Duration_WithoutAny_LeavesHasDurationFalse()
        {
            var data = Data(Part("posz=2"));

            Assert.That(data.HasDuration, Is.False);
            Fixed(data.Duration, 1000f, "Duration");
        }

        [Test]
        public void ParameterCases_CoverEveryKnownParameter()
            => Assert.That(BuildParameterCases().Select(c => c.Name), Is.EquivalentTo(RoEffectRowParser.KnownParameters));

        [Test]
        public void KnownParameters_MatchTheReferenceDocument()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/specs/0012-effects/effect-parameters.md"));
            var documented = new List<string>();
            bool combinationRules = false;
            foreach (string line in File.ReadAllLines(path))
            {
                // A seção de regras de combinação repete nomes e famílias de nomes; a lista são as outras tabelas.
                if (line.StartsWith("## ", StringComparison.Ordinal)) combinationRules = line.Contains("Regras de combinação");
                if (combinationRules || !line.StartsWith("| `", StringComparison.Ordinal)) continue;
                documented.AddRange(Regex.Matches(line.Split('|')[1], "`([^`]+)`").Cast<Match>().Select(m => m.Groups[1].Value));
            }

            Assert.That(documented, Is.Not.Empty);
            Assert.That(RoEffectRowParser.KnownParameters, Is.EquivalentTo(documented));
        }

        // ----- precedência (PLAN-0012 4.13) -----

        // Colunas: parâmetros; início mínimo e máximo; fim mínimo e máximo; um sorteio só. Os mais fortes vêm antes na
        // linha em alguns casos, para a ordem de escrita não decidir.
        [TestCase("posxStart=1;posx=2", 2f, 2f, 2f, 2f, false)]
        [TestCase("posx=2;posxStart=1", 2f, 2f, 2f, 2f, false)]
        [TestCase("posxRand=1;posx=5", -1f, 1f, -1f, 1f, true)]
        [TestCase("posxStartRand=3;posxStartRandMiddle=10;posxRand=1", 7f, 13f, -1f, 1f, false)]
        [TestCase("posxEndRand=2;posx=5", 5f, 5f, -2f, 2f, false)]
        public void PositionPrecedence_PerAxis(string parameters, float startMin, float startMax, float endMin, float endMax, bool oneDraw)
        {
            var axis = Data(Part(parameters)).PosX;
            Range(axis.Start, startMin, startMax, "PosX.Start");
            Range(axis.End, endMin, endMax, "PosX.End");
            Assert.That(axis.OneDraw, Is.EqualTo(oneDraw));
        }

        // Colunas: parâmetros; largura (início mínimo e máximo, fim mínimo e máximo); altura, na mesma ordem.
        [TestCase("sizeStart=10;sizeEnd=20;size=5", 10, 10, 20, 20, 10, 10, 20, 20)]
        [TestCase("sizeX=30;sizeStart=10;sizeEnd=20", 30, 30, 30, 30, 10, 10, 20, 20)]
        [TestCase("sizeStartX=40;sizeX=30;sizeY=35", 40, 40, 30, 30, 35, 35, 35, 35)]
        [TestCase("sizeRandStartY=1,2;sizeStartY=40;sizeEndY=50;size=7", 7, 7, 7, 7, 1, 2, 50, 50)]
        [TestCase("sizeRandY=10;sizeRandStartY=1,2;sizeRandEndY=3,4;size=7", 7, 7, 7, 7, 90, 110, 90, 110)]
        [TestCase("sizeRand=5;sizeRandY=10;size=50", 45, 55, 45, 55, 45, 55, 45, 55)]
        public void SizePrecedence_PerDimension(string parameters, int xStartMin, int xStartMax, int xEndMin, int xEndMax,
            int yStartMin, int yStartMax, int yEndMin, int yEndMax)
        {
            var data = Data(Part(parameters));
            Range(data.SizeX.Start, xStartMin, xStartMax, "SizeX.Start");
            Range(data.SizeX.End, xEndMin, xEndMax, "SizeX.End");
            Range(data.SizeY.Start, yStartMin, yStartMax, "SizeY.Start");
            Range(data.SizeY.End, yEndMin, yEndMax, "SizeY.End");
        }

        [Test]
        public void OtherCombinationRules()
        {
            Range(Data(Part("angleRand=10,20;angle=90")).Angle, 10f, 20f, "Angle");
            Near(Data(Part("toAngle=90")).ToAngle, 0f, "ToAngle sem rotate");
            Near(Data(Part("rotate=false;toAngle=90")).ToAngle, 0f, "ToAngle com rotate=false");

            // alphaMax só é saturado depois de somar o delta da cópia, então o parser não o satura antes.
            Near(Data(Part("alphaMax=12;alphaMaxDelta=-0.25")).AlphaMax, 12f, "AlphaMax");

            var tint = Data(Part("red=0;green=-1;blue=0.5")).Tint;
            Near(tint.r, 1f, "Tint.r");
            Near(tint.g, 1f, "Tint.g");
            Near(tint.b, 0.5f, "Tint.b");

            Assert.That(Data(Part("fromSrc=true;toSrc=true")).Trajectory, Is.EqualTo(EffectTrajectory.ToSrc));

            var ring = Data(Ring("rotate=true"));
            Assert.That(ring.Spin, Is.True, "ring: rotate é o giro vertical");
        }

        [Test]
        public void SprHead_RaisesBy100PixelsOnlyWithoutYOffset()
        {
            // Pixels com y para baixo: subir é negativo.
            Near(Data(Spr("head=true")).YOffset, -100f, "YOffset");
            Near(Data(Spr("head=true;yOffset=-7")).YOffset, -7f, "YOffset");
        }

        // ----- mistura, dúvidas e o que não é tratado -----

        [TestCase("blendMode=2", 2)]
        [TestCase("blendMode=1", 1)]
        [TestCase("blendMode=8", 6)]
        [TestCase("zIndex=0", 6)]
        public void BlendMode_BecomesSourceAlphaAndDestination(string parameters, int destination)
        {
            var data = Data(Part(parameters));
            Assert.That(data.SrcBlend, Is.EqualTo(5));
            Assert.That(data.DstBlend, Is.EqualTo(destination));
            Assert.That(data.Unhandled, Is.Empty);
        }

        [Test]
        public void FadeInAPart_IsFadeOutAndDoubtful()
        {
            var doubtful = new List<string>();
            var data = RoEffectRowParser.ToData(Row(Part("fade=true")), new List<string>(), doubtful);

            Assert.That(data.FadeOut, Is.True);
            Assert.That(data.FadeIn, Is.False);
            Assert.That(doubtful.Count(d => d.Contains("fade")), Is.EqualTo(1));
            Assert.That(data.Unhandled, Is.Empty);
        }

        [Test]
        public void Wav_IsKeptAndNotUnhandled()
        {
            var data = Data(Ring("height=2;wav=effect/synthetic"));
            Assert.That(data.Parameters, Is.EqualTo(new[] { "height=2", "wav=effect/synthetic" }));
            Assert.That(data.Unhandled, Is.Empty);
        }

        [Test]
        public void UnknownNameAndUnreadableValue_AreUnhandledOnce()
        {
            var data = Data(Part("notAParameter=1;arc=abc;retreat=2"));

            Assert.That(data.Unhandled, Has.Length.EqualTo(2));
            Assert.That(data.Unhandled.Count(u => u.Contains("notAParameter")), Is.EqualTo(1));
            Assert.That(data.Unhandled.Count(u => u.Contains("arc")), Is.EqualTo(1));
            Near(data.Retreat, 2f, "Retreat");
            Assert.That(data.Parameters, Is.EqualTo(new[] { "notAParameter=1", "arc=abc", "retreat=2" }));
        }

        [Test]
        public void ShadowTexture_IsUnhandledOnlyWhenEnabled_FR12()
        {
            var enabled = Data(Part("shadowTexture=true;size=2"));
            Assert.That(enabled.ShadowTexture, Is.True);
            Assert.That(enabled.Unhandled, Is.EqualTo(new[] { "shadowTexture=true" }));

            var disabled = Data(Part("shadowTexture=false"));
            Assert.That(disabled.ShadowTexture, Is.False);
            Assert.That(disabled.Unhandled, Is.Empty);
        }

        [TestCase("blendMode=3", "blendMode")]
        [TestCase("durationRand=200", "durationRand")]
        [TestCase("attachedEntity=maybe", "attachedEntity")]
        [TestCase("absoluteSpriteName=data/sprite/other/synthetic", "absoluteSpriteName")]
        public void ValueThePlayerDoesNotDraw_IsUnhandled(string parameters, string name)
        {
            var data = Data(Part(parameters));
            Assert.That(data.Unhandled, Has.Length.EqualTo(1));
            Assert.That(data.Unhandled[0], Does.Contain(name));
        }

        // ----- chave -----

        [TestCase(RoEffectRowKind.Part, "part")]
        [TestCase(RoEffectRowKind.Ring, "ring")]
        [TestCase(RoEffectRowKind.Spr, "spr")]
        [TestCase(RoEffectRowKind.Quake, "shake")]
        public void KeyFor_IsTheImportedFolderOfTheId(RoEffectRowKind kind, string extension)
        {
            var row = new RoEffectRow { Kind = kind, EffectId = 905, Index = 2 };
            Assert.That(RoEffectRowParser.KeyFor(row), Is.EqualTo("texture/effect/_imported/905/2." + extension));
        }
    }
}
