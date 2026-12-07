using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Uninarok.Effects;
using UnityEngine;

namespace Uninarok.RoImport.Core.Effects
{
    /// <summary>
    /// SPEC-0012 FR-12 (PLAN-0012 4.13): converte as linhas de partes do <c>effects.txt</c> em dados. Referência normativa
    /// dos parâmetros e das regras de combinação: docs/specs/0012-effects/effect-parameters.md.
    /// </summary>
    public static class RoEffectRowParser
    {
        const string TextureRoot = "texture/";
        const string SpriteFolder = "sprite/이팩트/";
        const float HeadRisePixels = 100f;

        static readonly string[] Known =
        {
            // Âncora, entidades e trajeto
            "attachedEntity", "toSrc", "fromSrc", "rotateToTarget", "arc", "retreat", "soulStrikePattern", "drainPattern",
            "zOffsetStart", "zOffset",
            // Cópias e tempo
            "duplicate", "timeBetweenDupli", "duration", "durationRand", "delayStart", "delay", "delayLate", "delayOffset",
            "repeat", "repeatDelay",
            // Posição
            "posx", "posy", "posz", "posxStart", "posyStart", "poszStart", "posyEnd", "poszEnd", "posxRand", "posyRand",
            "poszRand", "posxStartRand", "posyStartRand", "poszStartRand", "posxEndRand", "posyEndRand", "poszEndRand",
            "posxStartRandMiddle", "posyStartRandMiddle", "poszStartRandMiddle", "poszEndRandMiddle", "posySmooth",
            "poszSmooth", "posZ",
            // Tamanho
            "size", "sizeStart", "sizeEnd", "sizeX", "sizeY", "sizeStartX", "sizeStartY", "sizeEndX", "sizeEndY",
            "sizeRand", "sizeRandY", "sizeRandYMiddle", "sizeRandStartX", "sizeRandStartY", "sizeRandEndY", "sizeDelta",
            "sizeSmooth",
            // Rotação
            "angle", "angleRand", "rotate", "toAngle", "angleX", "angleY", "rotateWithCamera", "rotatePosX", "rotatePosY",
            "nbOfRotation", "rotateLate", "rotateLateDelta", "rotationClockwise",
            // Cor, transparência e ordem
            "red", "green", "blue", "alphaMax", "alphaMaxDelta", "alpha", "fadeIn", "fadeOut", "fade", "sparkling",
            "sparkNumber", "sparkNumberRand", "blendMode", "overlay", "onTop", "zIndex", "renderBeforeEntities",
            "shadowTexture",
            // Textura e sprite
            "file", "fileList", "frameDelay", "spriteName", "absoluteSpriteName", "playSprite", "circlePattern",
            "circleInnerSize", "circleOuterSizeRand",
            // Cilindro
            "textureName", "topSize", "bottomSize", "height", "animation", "totalCircleSides", "circleSides",
            "repeatTextureX",
            // Só spr
            "frame", "sideAction", "firstFrame", "delayFrame", "frameTicks", "frameTicksRan", "drawn", "stopAtEnd", "hold",
            "restart", "scale", "yOffset", "head",
            // Som
            "wav",
        };

        /// <summary>Os nomes do effect-parameters.md.</summary>
        public static IReadOnlyList<string> KnownParameters => Known;

        /// <summary>
        /// false sem erro: linha de outro tipo (str, skill, ...) ou comentário. <see cref="RoEffectRow.Index"/> depende
        /// das outras linhas e é preenchido por quem lê o arquivo.
        /// </summary>
        public static bool TryParseLine(string line, int lineNumber, out RoEffectRow row, out string error)
        {
            row = null;
            error = null;
            if (string.IsNullOrEmpty(line) || line[0] == '#') return false;

            string[] fields = line.TrimEnd('\r', '\n').Split('\t');
            RoEffectRowKind kind;
            int fieldCount;
            switch (fields[0])
            {
                case "part": kind = RoEffectRowKind.Part; fieldCount = 4; break;
                case "ring": kind = RoEffectRowKind.Ring; fieldCount = 3; break;
                case "spr": kind = RoEffectRowKind.Spr; fieldCount = 5; break;
                case "func" when fields.Length > 2 && fields[2] == "quake": kind = RoEffectRowKind.Quake; fieldCount = 5; break;
                default: return false;
            }

            string failure = $"linha {lineNumber}: {fields[0]}";
            if (fields.Length != fieldCount)
            {
                error = $"{failure} com {fields.Length} colunas, esperadas {fieldCount}";
                return false;
            }
            if (!TryInt(fields[1], out int id))
            {
                error = $"{failure} com id de efeito inválido '{fields[1]}'";
                return false;
            }

            var result = new RoEffectRow
            {
                Kind = kind,
                EffectId = id,
                Line = lineNumber,
                Parameters = Array.Empty<KeyValuePair<string, string>>(),
            };

            switch (kind)
            {
                case RoEffectRowKind.Part:
                    if (fields[2] != "2D" && fields[2] != "3D")
                    {
                        error = $"{failure} com espaço inválido '{fields[2]}'";
                        return false;
                    }
                    result.Space = fields[2];
                    result.Parameters = SplitParameters(fields[3]);
                    break;
                case RoEffectRowKind.Ring:
                    result.Parameters = SplitParameters(fields[2]);
                    break;
                case RoEffectRowKind.Spr:
                    if (fields[3] != "0" && fields[3] != "1")
                    {
                        error = $"{failure} com coluna 'segue' inválida '{fields[3]}'";
                        return false;
                    }
                    result.Sprite = fields[2];
                    result.Follows = fields[3] == "1";
                    result.Parameters = SplitParameters(fields[4]);
                    break;
                default:
                    if (!TryInt(fields[3], out result.DelayMs) || !TryInt(fields[4], out result.DurationMs))
                    {
                        error = $"{failure} quake com atraso ou duração inválidos";
                        return false;
                    }
                    break;
            }

            row = result;
            return true;
        }

        /// <summary>Preenche também <see cref="EffectRowData.Unhandled"/>.</summary>
        public static EffectRowData ToData(RoEffectRow row, List<string> textureSources, List<string> doubtful)
        {
            var reader = new Reader(row.Parameters);
            var data = new EffectRowData
            {
                Space = row.Space == "2D" ? EffectRowSpace.TwoD : EffectRowSpace.ThreeD,
                SourceLine = row.Line,
            };

            ReadTrajectory(reader, data);
            ReadTime(reader, data, row.Kind, doubtful);
            ReadPosition(reader, data);
            ReadSize(reader, data);
            ReadRotation(reader, data, row.Kind);
            ReadColor(reader, data, row.Kind, doubtful);
            ReadTextures(reader, data, textureSources);
            ReadRing(reader, data);
            ReadSprite(reader, data);

            if (row.Kind == RoEffectRowKind.Spr)
            {
                data.IsSpr = true;
                data.SpriteName = row.Sprite;
                data.Follows = row.Follows;
                data.AttachedEntity = row.Follows;
            }

            data.Parameters = row.Parameters.Select(p => p.Key + "=" + p.Value).ToArray();
            data.Unhandled = reader.Unhandled();
            return data;
        }

        /// <summary><c>texture/effect/_imported/&lt;id&gt;/&lt;index&gt;.&lt;part|ring|spr|shake&gt;</c></summary>
        public static string KeyFor(RoEffectRow row)
        {
            string extension = row.Kind switch
            {
                RoEffectRowKind.Part => "part",
                RoEffectRowKind.Ring => "ring",
                RoEffectRowKind.Spr => "spr",
                _ => "shake",
            };
            return string.Format(CultureInfo.InvariantCulture, "texture/effect/_imported/{0}/{1}.{2}",
                row.EffectId, row.Index, extension);
        }

        // ----- grupos da referência -----

        static void ReadTrajectory(Reader reader, EffectRowData data)
        {
            data.AttachedEntity = reader.Flag("attachedEntity");
            data.RotateToTarget = reader.Flag("rotateToTarget");

            bool toSource = reader.Flag("toSrc");
            bool fromSource = reader.Flag("fromSrc");
            data.Trajectory = toSource ? EffectTrajectory.ToSrc : fromSource ? EffectTrajectory.FromSrc : EffectTrajectory.None;

            bool soulStrike = reader.Flag("soulStrikePattern");
            bool drain = reader.Flag("drainPattern");
            data.SidePattern = soulStrike ? EffectSidePattern.SoulStrike : drain ? EffectSidePattern.Drain : EffectSidePattern.None;

            data.Arc = reader.Number("arc") ?? 0f;
            data.Retreat = reader.Number("retreat") ?? 0f;
            data.ZOffsetStart = reader.Number("zOffsetStart") ?? 0f;
            data.ZOffset = reader.Number("zOffset") ?? 0f;
        }

        static void ReadTime(Reader reader, EffectRowData data, RoEffectRowKind kind, List<string> doubtful)
        {
            data.Duplicate = reader.Integer("duplicate") ?? data.Duplicate;
            data.TimeBetweenDupli = reader.Number("timeBetweenDupli") ?? data.TimeBetweenDupli;

            float? duration = reader.Number("duration");
            if (duration.HasValue) data.Duration = Fixed(duration.Value);
            EffectRange? random = reader.Pair("durationRand");
            if (random.HasValue) data.Duration = random.Value;
            data.HasDuration = duration.HasValue || random.HasValue;

            float? delayStart = reader.Number("delayStart");
            float? delay = reader.Number("delay");
            if (kind == RoEffectRowKind.Spr)
            {
                data.SprDelay = Mathf.Max(0f, delay ?? delayStart ?? 0f);
            }
            else
            {
                data.DelayStart = Mathf.Max(0f, delayStart ?? delay ?? 0f);
                if (delay.HasValue && !delayStart.HasValue)
                    doubtful.Add("delay: o rustnarok só o lê em spr; usado como atraso do primeiro início, a verificar");
            }

            float? delayLate = reader.Number("delayLate");
            float? delayOffset = reader.Number("delayOffset");
            data.DelayLate = delayLate ?? delayOffset ?? 0f;

            data.Repeat = reader.Flag("repeat");
            data.RepeatDelay = reader.Number("repeatDelay") ?? 0f;
        }

        static void ReadPosition(Reader reader, EffectRowData data)
        {
            data.PosX = ReadAxis(reader, "posx");
            data.PosY = ReadAxis(reader, "posy");
            data.PosZ = ReadAxis(reader, "posz");
            data.RingOffset = new Vector3(0f, 0f, reader.Number("posZ") ?? 0f);
        }

        // Do mais fraco para o mais forte. Os nomes que a referência não lista não chegam ao leitor.
        static EffectAxis ReadAxis(Reader reader, string name)
        {
            var axis = new EffectAxis
            {
                Start = Fixed(reader.Number(name + "Start") ?? 0f),
                End = Fixed(reader.Number(name + "End") ?? 0f),
                Smooth = reader.Flag(name + "Smooth"),
            };
            if (reader.Number(name) is float both) axis.Start = axis.End = Fixed(both);
            if (reader.Number(name + "Rand") is float spread)
            {
                axis.Start = axis.End = Around(0f, spread);
                axis.OneDraw = true;
            }

            float startMiddle = reader.Number(name + "StartRandMiddle") ?? 0f;
            if (reader.Number(name + "StartRand") is float startSpread)
            {
                axis.Start = Around(startMiddle, startSpread);
                axis.OneDraw = false;
            }

            float endMiddle = reader.Number(name + "EndRandMiddle") ?? 0f;
            if (reader.Number(name + "EndRand") is float endSpread)
            {
                axis.End = Around(endMiddle, endSpread);
                axis.OneDraw = false;
            }
            return axis;
        }

        static void ReadSize(Reader reader, EffectRowData data)
        {
            float size = reader.Number("size") ?? 0f;
            float? start = reader.Number("sizeStart");
            float? end = reader.Number("sizeEnd");
            var common = new EffectAxis
            {
                Start = Fixed(start ?? size),
                End = Fixed(end ?? size),
                Smooth = reader.Flag("sizeSmooth"),
            };

            data.SizeX = ReadDimension(reader, common, "X");
            data.SizeY = ReadDimension(reader, common, "Y");
            data.SizeDelta = reader.Number("sizeDelta") ?? 0f;

            if (reader.Number("sizeRand") is float spread)
            {
                data.SizeX.Start = data.SizeX.End = data.SizeY.Start = data.SizeY.End = Around(size, spread);
                data.SizeX.OneDraw = data.SizeY.OneDraw = true;
            }
        }

        static EffectAxis ReadDimension(Reader reader, EffectAxis axis, string letter)
        {
            if (reader.Number("size" + letter) is float both) axis.Start = axis.End = Fixed(both);
            if (reader.Number("sizeStart" + letter) is float start) axis.Start = Fixed(start);
            if (reader.Number("sizeEnd" + letter) is float end) axis.End = Fixed(end);
            if (reader.Pair("sizeRandStart" + letter) is EffectRange startRange) axis.Start = startRange;
            if (reader.Pair("sizeRandEnd" + letter) is EffectRange endRange) axis.End = endRange;

            float middle = reader.Number("sizeRand" + letter + "Middle") ?? 100f;
            if (reader.Number("sizeRand" + letter) is float spread)
            {
                axis.Start = axis.End = Around(middle, spread);
                axis.OneDraw = true;
            }
            return axis;
        }

        static void ReadRotation(Reader reader, EffectRowData data, RoEffectRowKind kind)
        {
            float? angle = reader.Number("angle");
            if (angle.HasValue) data.Angle = Fixed(angle.Value);
            if (reader.Pair("angleRand") is EffectRange random) data.Angle = random;

            bool rotate = reader.Flag("rotate");
            float toAngle = reader.Number("toAngle") ?? 0f;
            if (kind == RoEffectRowKind.Ring)
            {
                data.Spin = rotate;
            }
            else
            {
                data.Rotate = rotate;
                data.ToAngle = rotate ? toAngle : 0f;
            }

            data.Tilt = new Vector3(reader.Number("angleX") ?? 0f, reader.Number("angleY") ?? 0f, 0f);
            data.RotateWithCamera = reader.Flag("rotateWithCamera");
            data.OrbitRadius = new Vector2(reader.Number("rotatePosX") ?? 0f, reader.Number("rotatePosY") ?? 0f);
            data.OrbitTurns = reader.Number("nbOfRotation") ?? data.OrbitTurns;
            // Fase em unidades de 90°, como no arquivo; quem amostra converte.
            data.OrbitPhase = reader.Number("rotateLate") ?? 0f;
            data.OrbitPhaseDelta = reader.Number("rotateLateDelta") ?? 0f;
            data.OrbitClockwise = reader.Flag("rotationClockwise");
        }

        static void ReadColor(Reader reader, EffectRowData data, RoEffectRowKind kind, List<string> doubtful)
        {
            data.Tint = new Color(Channel(reader, "red"), Channel(reader, "green"), Channel(reader, "blue"), 1f);

            float alphaMax = reader.Number("alphaMax") ?? 1f;
            if (kind == RoEffectRowKind.Ring && alphaMax <= 0f) alphaMax = 1f;
            data.AlphaMaxDelta = reader.Number("alphaMaxDelta") ?? 0f;
            // Com delta, a saturação só vale depois da soma da cópia, feita por quem amostra.
            data.AlphaMax = data.AlphaMaxDelta == 0f ? Mathf.Clamp01(alphaMax) : alphaMax;
            if (reader.Number("alpha") is float spriteAlpha) data.SprAlpha = Mathf.Clamp01(spriteAlpha / 255f);

            data.FadeIn = reader.Flag("fadeIn");
            data.FadeOut = reader.Flag("fadeOut");
            if (reader.Flag("fade"))
            {
                data.FadeOut = true;
                if (kind == RoEffectRowKind.Ring) data.FadeIn = true;
                else doubtful.Add("fade: fora de ring vale só fadeOut, como no rustnarok, a verificar");
            }

            data.Sparkling = reader.Flag("sparkling");
            if (reader.Number("sparkNumber") is float sparks) data.SparkNumber = Fixed(sparks);
            if (reader.Pair("sparkNumberRand") is EffectRange sparkRange) data.SparkNumber = sparkRange;

            // Códigos D3D: a origem fica em SrcAlpha (5); só o destino muda.
            switch (reader.Integer("blendMode"))
            {
                case null:
                case 8: data.DstBlend = 6; break;
                case 2: data.DstBlend = 2; break;
                case 1: data.DstBlend = 1; break;
                default: reader.Reject("blendMode"); break;
            }

            bool overlay = reader.Flag("overlay");
            bool onTop = reader.Flag("onTop");
            data.Overlay = overlay || onTop;
            data.ZIndex = reader.Integer("zIndex") ?? 0;
            data.RenderBeforeEntities = reader.Flag("renderBeforeEntities");
            data.ShadowTexture = reader.Flag("shadowTexture");
            // Exceção do FR-12: a sombra ainda não é desenhada, então a linha que a liga a lista como não tratada.
            if (data.ShadowTexture) reader.Reject("shadowTexture");
        }

        static void ReadTextures(Reader reader, EffectRowData data, List<string> textureSources)
        {
            string file = reader.Text("file");
            string list = reader.Text("fileList");
            string ringTexture = reader.Text("textureName");

            data.FirstTexture = textureSources.Count;
            if (ringTexture != null)
                textureSources.Add(TextureRoot + "effect/" + Slashes(ringTexture) + ".tga");
            else if ((list ?? file) is string files)
                textureSources.AddRange(files.Split(',').Select(f => TextureRoot + Slashes(f.Trim())));
            data.TextureCount = textureSources.Count - data.FirstTexture;
            data.FrameDelay = reader.Number("frameDelay") ?? data.FrameDelay;

            data.SpriteName = reader.Text("spriteName");
            if (reader.Text("absoluteSpriteName") is string absolute)
            {
                string path = Slashes(absolute);
                if (path.StartsWith("data/", StringComparison.OrdinalIgnoreCase)) path = path.Substring("data/".Length);
                if (path.StartsWith(SpriteFolder, StringComparison.OrdinalIgnoreCase))
                    data.SpriteName = path.Substring(SpriteFolder.Length);
                else
                    reader.Reject("absoluteSpriteName");
            }
            if (data.TextureCount > 0) data.SpriteName = null;
            data.PlaySprite = reader.Flag("playSprite");

            data.CirclePattern = reader.Flag("circlePattern");
            data.CircleInnerSize = reader.Number("circleInnerSize") ?? 0f;
            if (reader.Pair("circleOuterSizeRand") is EffectRange outer) data.CircleOuterSize = outer;
        }

        static void ReadRing(Reader reader, EffectRowData data)
        {
            data.TopSize = reader.Number("topSize") ?? data.TopSize;
            data.BottomSize = reader.Number("bottomSize") ?? data.BottomSize;
            data.Height = reader.Number("height") ?? data.Height;
            data.Animation = reader.Integer("animation") ?? 0;
            data.TotalSides = reader.Integer("totalCircleSides") ?? data.TotalSides;
            data.ShownSides = Math.Min(reader.Integer("circleSides") ?? data.TotalSides, data.TotalSides);
            data.RepeatTextureX = reader.Number("repeatTextureX") ?? data.RepeatTextureX;
        }

        static void ReadSprite(Reader reader, EffectRowData data)
        {
            data.Action = reader.Integer("frame") ?? 0;
            data.SideAction = reader.Integer("sideAction") ?? data.SideAction;
            data.FirstFrame = reader.Integer("firstFrame") ?? 0;
            data.FrameMs = reader.Number("delayFrame") ?? 0f;
            data.FrameTicks = reader.Integer("frameTicks") ?? 0;
            data.FrameTicksRand = reader.Integer("frameTicksRan") ?? 0;
            data.Drawn = reader.Integer("drawn") ?? 0;
            data.StopAtEnd = reader.Flag("stopAtEnd");
            data.Hold = reader.Flag("hold");
            data.Restart = reader.Flag("restart");
            data.Scale = reader.Number("scale") ?? data.Scale;
            data.Head = reader.Flag("head");
            // Pixels com y para baixo. A subida de head fica toda aqui: o player não a soma de novo.
            data.YOffset = reader.Number("yOffset") ?? (data.Head ? -HeadRisePixels : 0f);
        }

        // ----- auxiliares -----

        static float Channel(Reader reader, string name)
        {
            float value = reader.Number(name) ?? 1f;
            return value > 0f ? value : 1f;
        }

        static EffectRange Fixed(float value) => new EffectRange { Min = value, Max = value };

        static EffectRange Around(float middle, float spread)
            => new EffectRange { Min = middle - Mathf.Abs(spread), Max = middle + Mathf.Abs(spread) };

        static string Slashes(string path) => path.Replace('\\', '/');

        static bool TryInt(string text, out int value)
            => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

        static bool TryFloat(string text, out float value)
            => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
               && !float.IsNaN(value) && !float.IsInfinity(value);

        // "-" é a coluna vazia. Um trecho sem '=' fica com valor vazio, para aparecer como não tratado.
        static IReadOnlyList<KeyValuePair<string, string>> SplitParameters(string text)
        {
            var parameters = new List<KeyValuePair<string, string>>();
            if (text == "-") return parameters;
            foreach (string pair in text.Split(';'))
            {
                if (pair.Length == 0) continue;
                int equals = pair.IndexOf('=');
                parameters.Add(equals < 0
                    ? new KeyValuePair<string, string>(pair, string.Empty)
                    : new KeyValuePair<string, string>(pair.Substring(0, equals), pair.Substring(equals + 1)));
            }
            return parameters;
        }

        /// <summary>Lê os valores por nome e anota o que não pôde ser lido. Nome repetido: vale o último.</summary>
        sealed class Reader
        {
            readonly IReadOnlyList<KeyValuePair<string, string>> _parameters;
            readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.Ordinal);
            readonly HashSet<string> _rejected = new HashSet<string>(StringComparer.Ordinal);

            public Reader(IReadOnlyList<KeyValuePair<string, string>> parameters)
            {
                _parameters = parameters;
                foreach (var parameter in parameters)
                {
                    if (Array.IndexOf(Known, parameter.Key) >= 0) _values[parameter.Key] = parameter.Value;
                    else _rejected.Add(parameter.Key);
                }
            }

            public void Reject(string name) => _rejected.Add(name);

            public string Text(string name)
            {
                if (!_values.TryGetValue(name, out string value)) return null;
                if (value.Length > 0) return value;
                Reject(name);
                return null;
            }

            public bool Flag(string name)
            {
                if (!_values.TryGetValue(name, out string value)) return false;
                if (value != "true" && value != "false") Reject(name);
                return value == "true";
            }

            public float? Number(string name)
            {
                if (!_values.TryGetValue(name, out string value)) return null;
                if (TryFloat(value, out float number)) return number;
                Reject(name);
                return null;
            }

            public int? Integer(string name)
            {
                if (!_values.TryGetValue(name, out string value)) return null;
                if (TryInt(value, out int number)) return number;
                Reject(name);
                return null;
            }

            /// <summary><c>min,max</c>.</summary>
            public EffectRange? Pair(string name)
            {
                if (!_values.TryGetValue(name, out string value)) return null;
                string[] ends = value.Split(',');
                if (ends.Length == 2 && TryFloat(ends[0].Trim(), out float min) && TryFloat(ends[1].Trim(), out float max))
                    return new EffectRange { Min = min, Max = max };
                Reject(name);
                return null;
            }

            /// <summary>"nome=valor" de cada nome recusado, uma vez, na ordem da linha.</summary>
            public string[] Unhandled()
                => _parameters.Where(p => _rejected.Contains(p.Key))
                    .GroupBy(p => p.Key, StringComparer.Ordinal)
                    .Select(g => g.Key + "=" + g.Last().Value)
                    .ToArray();
        }
    }
}
