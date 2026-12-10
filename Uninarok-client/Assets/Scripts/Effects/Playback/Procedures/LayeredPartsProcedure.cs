using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>layered_parts</c> (SPEC-0014 FR-10, D33; PLAN-0012 4.14): um efeito montado de poucas partes elementares
    /// (quadrado voltado à câmera, riscos, anel no chão, cúpula que gira, partículas de sprite, decalque deitado no chão que
    /// gira e muda de cor: lock-on e marcador de célula, fx/cast_square.rs), cada uma com seus nascimentos,
    /// vida e envoltória de alpha. Comportamento da referência (rustnarok, src/fx/prims/first.rs), puro no tick: o que a
    /// referência acumula passo a passo (a corrida e o quique das partículas) é refeito por um laço limitado à vida da parte.
    /// Os eixos da referência têm z invertido em relação ao Unity (o rumo 0 da referência aponta para −z). Um lote por parte
    /// de textura, na ordem da lista (as <see cref="LayeredPartKind.Particles"/> sem <c>SpriteName</c> entre elas); depois as
    /// partes de sprite (a <see cref="LayeredPartKind.Particles"/>, no máximo uma, e os <see cref="LayeredPartKind.Billboard"/>
    /// com <c>SpriteName</c>: os anjos da Bênção, effects.rs `BLESSING_*`), na ordem da lista, cada uma com suas páginas.
    /// </summary>
    internal sealed class LayeredPartsProcedure : IEffectProcedure
    {
        const int TextureSegments = 4;                    // o anel repete a textura a cada 4 setores
        const byte AdditiveDst = 2;                       // DstBlend One

        // Canais de sorteio: (parte, objeto, parâmetro).
        const int PartChannels = 1 << 14, ChannelsPerObject = 8;
        const int YawChannel = 0, WidthChannel = 1, LengthChannel = 2, DistanceChannel = 3, SpinChannel = 4, PhaseChannel = 5;
        const int AroundChannel = 1, TiltChannel = 2, RunChannel = 3, RiseChannel = 4, ScaleChannel = 5;
        const int SpriteScaleChannel = 6;

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is LayeredPartsParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.LengthTicks < 1 || p.Parts == null || p.Parts.Length == 0) { problem = "has no length or parts"; return false; }

            int particles = -1;
            for (int i = 0; i < p.Parts.Length; i++)
            {
                var part = p.Parts[i];
                if (!IsValid(part)) { problem = "has an invalid part " + i; return false; }
                if (part.Kind == LayeredPartKind.Particles)
                {
                    if (particles >= 0) { problem = "has more than one particle part"; return false; }
                    particles = i;
                }
                if (IsSprite(part)) continue;
                long quads = (long)Objects(part) * QuadsPerObject(part);
                var facing = (part.Kind == LayeredPartKind.Billboard && !part.Screen) || part.Kind == LayeredPartKind.Particles
                    ? EffectFacing.Camera : EffectFacing.Ground;
                if (quads > int.MaxValue
                    // O decalque de chão (lock-on, marcador de célula) fica sob as unidades (PLAN-0012 D64).
                    || layout.Batch(part.Texture, data.SrcBlend, Dst(part, data), facing, (int)quads, part.Overlay, 0,
                                    part.Kind == LayeredPartKind.GroundDecal, false) < 0)
                {
                    problem = "cannot draw part " + i;
                    return false;
                }
            }
            for (int i = 0; i < p.Parts.Length; i++)
            {
                var part = p.Parts[i];
                if (!IsSprite(part)) continue;
                if (string.IsNullOrEmpty(part.SpriteName) || !layout.HasSpriteAction(part.SpriteName, 0)
                    || layout.SpriteBatch(part.SpriteName, data.SrcBlend, Dst(part, data), Objects(part)) < 0)
                {
                    problem = "cannot draw part " + i + " of sprite '" + part.SpriteName + "'";
                    return false;
                }
            }

            lengthSeconds = p.LengthTicks * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is LayeredPartsParams p) || p.Parts == null) return;
            int tick = frame.Tick;
            if (tick < 0 || tick >= p.LengthTicks) return;

            var anchor = p.FollowsAnchor ? frame.AnchorNow : frame.AnchorBirth;
            float ro = EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;
            float pixel = EffectUnits.GatCell / frame.Settings.PixelsPerCell;
            var sp = new Space(anchor, frame.View.Right * pixel, frame.View.Up * pixel, ro);

            float tickMs = frame.Settings.ProcedureTickSeconds * 1000f;
            int spriteBatch = 0;
            for (int i = 0; i < p.Parts.Length; i++)
                if (!IsSprite(p.Parts[i])) spriteBatch++;

            int batch = 0;
            for (int i = 0; i < p.Parts.Length; i++)
            {
                var part = p.Parts[i];
                if (IsSprite(part))
                {
                    WritePart(p, part, spriteBatch, i, tick, tickMs, frame.Seed, sp, ref draw);
                    spriteBatch += draw.SpritePages(spriteBatch);   // as partes de sprite seguem umas às outras, página a página
                    continue;
                }
                WritePart(p, part, batch, i, tick, tickMs, frame.Seed, sp, ref draw);
                batch++;
            }
        }

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHitsOf(EffectAsset asset) => false;

        /// <summary>Alpha (0 a 255, inteiro) da envoltória na idade <paramref name="age"/> (0 no nascimento).</summary>
        internal static int AlphaAt(in LayeredAlpha e, int age)
        {
            float v = age < e.RiseTicks ? Mathf.Min(e.Step * (age + 1), e.Max)
                : age <= e.FallFrom ? e.Max
                : e.Max - e.FallStep * (age - e.FallFrom);
            return (int)Mathf.Clamp(v, 0f, e.Max);
        }

        /// <summary>Quantos objetos a parte faz: nascimentos × <c>Count</c>.</summary>
        internal static int Objects(in LayeredPart part) => Births(part) * part.Count;

        static int Births(in LayeredPart part) => part.EveryTicks > 0 ? (part.LastTick - part.FirstTick) / part.EveryTicks + 1 : 1;

        /// <summary>A parte desenha quadros de sprite: as partículas e o billboard com <c>SpriteName</c> (partículas sem
        /// <c>SpriteName</c> são quadrados de textura, a areia do Chutar Areia, 310).</summary>
        static bool IsSprite(in LayeredPart part)
            => (part.Kind == LayeredPartKind.Particles || part.Kind == LayeredPartKind.Billboard) && !string.IsNullOrEmpty(part.SpriteName);

        /// <summary>Multiplicador de alpha do pulso na idade <paramref name="age"/>: |sen(180° × a / PulseTicks)|, ou 1.</summary>
        internal static float PulseAt(in LayeredPart part, int age)
            => part.PulseTicks > 0f ? Mathf.Abs(Mathf.Sin(Mathf.PI * age / part.PulseTicks)) : 1f;

        /// <summary>O quadro da ação 0 na idade <paramref name="age"/>: troca a cada FrameMs desde o nascimento (o módulo
        /// pelo número de quadros fica com quem escreve).</summary>
        static int FrameAt(in LayeredPart part, int age, float tickMs)
            => part.FrameMs > 0f ? (int)(age * tickMs / part.FrameMs) : 0;

        static bool IsValid(in LayeredPart part)
        {
            if (part.LifeTicks < 1 || part.Count < 1 || part.EveryTicks < 0 || part.FirstTick < 0) return false;
            if (part.FrameMs < 0f || part.PulseTicks < 0f) return false;
            if (part.EveryTicks > 0 && part.LastTick < part.FirstTick) return false;
            switch (part.Kind)
            {
                case LayeredPartKind.Billboard: return !(part.Screen && IsSprite(part));
                case LayeredPartKind.Streaks: return part.Screen || part.Crossed;
                case LayeredPartKind.GroundRing: return part.Segments >= 3;
                case LayeredPartKind.Dome: return part.Segments >= 3 && part.Rows >= 1;
                case LayeredPartKind.Particles: return true;
                case LayeredPartKind.GroundDecal: return part.Half.x > 0f && part.Half.y > 0f && part.ColorTicks >= 0f;
                default: return false;
            }
        }

        static int QuadsPerObject(in LayeredPart part)
        {
            switch (part.Kind)
            {
                case LayeredPartKind.Streaks: return part.Screen ? 1 : 2;
                case LayeredPartKind.GroundRing: return part.Segments;
                case LayeredPartKind.Dome: return part.Rows * part.Segments;
                default: return 1;
            }
        }

        static byte Dst(in LayeredPart part, AuthoredData data) => part.Additive ? AdditiveDst : data.DstBlend;

        static float Curve(float start, float speed, float curve, int n) => start + speed * n + curve * n * (n + 1f);

        /// <summary>A âncora e os eixos de um tick: pixels no plano da câmera e unidades RO no mundo.</summary>
        readonly struct Space
        {
            public readonly Vector3 Anchor, Right, Up;
            public readonly float Ro;

            public Space(in Vector3 anchor, in Vector3 right, in Vector3 up, float ro)
            {
                Anchor = anchor;
                Right = right;
                Up = up;
                Ro = ro;
            }

            /// <summary>Um ponto da referência (x, y para cima, z) em unidades RO, a partir da âncora.</summary>
            public Vector3 World(float x, float y, float z) => Anchor + new Vector3(x, y, -z) * Ro;

            /// <summary>Um ponto de tela em pixels a partir dos pés, com y para baixo como na referência.</summary>
            public Vector3 Screen(float x, float yDown) => Anchor + Right * x - Up * yDown;
        }

        static void WritePart(LayeredPartsParams p, in LayeredPart part, int batch, int index, int tick, float tickMs, uint seed,
            in Space sp, ref EffectDrawSpan draw)
        {
            int births = Births(part);
            for (int b = 0; b < births; b++)
            {
                int born = part.FirstTick + b * part.EveryTicks;
                int age = tick - born;
                if (age < 0) break;
                if (age >= Mathf.Min(part.LifeTicks, p.LengthTicks - born - 1)) continue;
                float alpha = AlphaAt(part.Alpha, age) / 255f * PulseAt(part, age);
                if (alpha <= 0f) continue;
                var color = new Color(part.Color.r, part.Color.g, part.Color.b, alpha);
                int spriteFrame = FrameAt(part, age, tickMs);

                for (int c = 0; c < part.Count; c++)
                {
                    int channel = index * PartChannels + (b * part.Count + c) * ChannelsPerObject;
                    switch (part.Kind)
                    {
                        case LayeredPartKind.Billboard:
                            if (IsSprite(part)) WriteSpriteBillboard(part, batch, channel, age, spriteFrame, seed, color, sp, ref draw);
                            else WriteBillboard(part, batch, channel, age, seed, color, sp, ref draw);
                            break;
                        case LayeredPartKind.Streaks: WriteStreak(part, batch, channel, age, seed, color, sp, ref draw); break;
                        case LayeredPartKind.GroundRing: WriteRing(part, batch, age, color, sp, ref draw); break;
                        case LayeredPartKind.Dome: WriteDome(part, batch, age, color, sp, ref draw); break;
                        case LayeredPartKind.Particles: WriteParticle(part, batch, channel, age, spriteFrame, seed, color, sp, ref draw); break;
                        case LayeredPartKind.GroundDecal: WriteDecal(part, batch, age, alpha, sp, ref draw); break;
                    }
                }
            }
        }

        static float Draw(uint seed, int channel, in EffectRange range) => EffectRandom.Range(seed, channel, range.Min, range.Max);

        static float Turn(uint seed, int channel) => EffectRandom.Range(seed, channel, 0f, 360f);

        // O quadro de sprite no lugar do quadrado (os anjos da Bênção, effects.rs `BLESSING_*`): voltado à câmera, Lift acima
        // dos pés, no tamanho natural vezes Scale.
        static void WriteSpriteBillboard(in LayeredPart part, int batch, int channel, int age, int spriteFrame, uint seed,
            in Color color, in Space sp, ref EffectDrawSpan draw)
        {
            int n = age + 1;
            float spin = part.RandomSpin ? Turn(seed, channel + SpinChannel) : 0f;
            float scale = Draw(seed, channel + SpriteScaleChannel, part.Scale);
            draw.Sprite(batch, 0, spriteFrame, sp.World(0f, Curve(part.Lift, part.LiftSpeed, part.LiftCurve, n), 0f), scale, spin, color);
        }

        // O quadrado: no mundo, um billboard em pé sobre a âncora; na tela, chapado a partir dos pés (first.rs `square`).
        static void WriteBillboard(in LayeredPart part, int batch, int channel, int age, uint seed, in Color color, in Space sp,
            ref EffectDrawSpan draw)
        {
            int n = age + 1;
            int grown = part.HalfTicks > 0 ? Mathf.Min(n, part.HalfTicks) : n;
            float grow = part.HalfSpeed * grown + part.HalfCurve * grown * (grown + 1f);
            var half = part.Half + new Vector2(grow, grow);
            if (part.Wobble != 0f)
            {
                float phase = Mathf.Repeat(Turn(seed, channel + PhaseChannel) + part.WobbleSpeed * n, 360f);
                half *= 1f + part.Wobble * Mathf.Sin(Mathf.Floor(phase) * Mathf.Deg2Rad);
            }
            float spin = part.RandomSpin ? Turn(seed, channel + SpinChannel) : 0f;
            float lift = Curve(part.Lift, part.LiftSpeed, part.LiftCurve, n);

            if (!part.Screen)
            {
                draw.Billboard(batch, sp.World(0f, lift, 0f), half * (2f * sp.Ro), spin, color);
                return;
            }
            float rad = spin * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            // cantos de cima à esquerda, em sentido horário; v do Unity (1 em cima)
            var quad = new EffectWorldQuad
            {
                P0 = ScreenCorner(sp, 0f, -lift, -half.x, -half.y, cos, sin),
                P1 = ScreenCorner(sp, 0f, -lift, half.x, -half.y, cos, sin),
                P2 = ScreenCorner(sp, 0f, -lift, half.x, half.y, cos, sin),
                P3 = ScreenCorner(sp, 0f, -lift, -half.x, half.y, cos, sin),
                Uv0 = new Vector2(0f, 1f), Uv1 = new Vector2(1f, 1f), Uv2 = new Vector2(1f, 0f), Uv3 = new Vector2(0f, 0f),
                Color = color,
            };
            draw.WorldQuad(batch, quad);
        }

        // Um canto de tela: (x, y) local, girado em sentido horário na tela (y para baixo) e somado ao centro.
        static Vector3 ScreenCorner(in Space sp, float cx, float cy, float x, float y, float cos, float sin)
            => sp.Screen(cx + x * cos - y * sin, cy + x * sin + y * cos);

        // Um risco: na tela, um quad fino radial com o topo para fora (first.rs `turned`); no mundo, duas faixas em pé
        // cruzadas (first.rs `blades`), sem a inclinação de 1° da referência.
        static void WriteStreak(in LayeredPart part, int batch, int channel, int age, uint seed, in Color color, in Space sp,
            ref EffectDrawSpan draw)
        {
            int n = age + 1;
            float yaw = Turn(seed, channel + YawChannel);
            float width = Draw(seed, channel + WidthChannel, part.Width);
            float length = Draw(seed, channel + LengthChannel, part.Length);
            float distance = Curve(Draw(seed, channel + DistanceChannel, part.Distance), part.DistanceSpeed, part.DistanceCurve, n);
            float lift = Curve(part.Lift, part.LiftSpeed, part.LiftCurve, n);
            float rad = yaw * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);

            if (part.Screen)
            {
                float cx = distance * sin, cy = -lift - distance * cos;
                var quad = new EffectWorldQuad
                {
                    P0 = ScreenCorner(sp, cx, cy, -width, -length, cos, sin),
                    P1 = ScreenCorner(sp, cx, cy, width, -length, cos, sin),
                    P2 = ScreenCorner(sp, cx, cy, width, length, cos, sin),
                    P3 = ScreenCorner(sp, cx, cy, -width, length, cos, sin),
                    Uv0 = new Vector2(0f, 1f), Uv1 = new Vector2(1f, 1f), Uv2 = new Vector2(1f, 0f), Uv3 = new Vector2(0f, 0f),
                    Color = color,
                };
                draw.WorldQuad(batch, quad);
                return;
            }

            var center = sp.World(distance * sin, lift, distance * cos);
            var top = Vector3.up * (length * sp.Ro);
            WriteBlade(batch, center, new Vector3(width * sp.Ro, 0f, 0f), top, color, ref draw);
            WriteBlade(batch, center, new Vector3(0f, 0f, width * sp.Ro), top, color, ref draw);
        }

        // u ao longo do comprimento (1 em cima), v através.
        static void WriteBlade(int batch, in Vector3 center, in Vector3 across, in Vector3 top, in Color color, ref EffectDrawSpan draw)
        {
            var quad = new EffectWorldQuad
            {
                P0 = center - across + top, P1 = center + across + top, P2 = center + across - top, P3 = center - across - top,
                Uv0 = new Vector2(1f, 0f), Uv1 = new Vector2(1f, 1f), Uv2 = new Vector2(0f, 1f), Uv3 = new Vector2(0f, 0f),
                Color = color,
            };
            draw.WorldQuad(batch, quad);
        }

        // O anel deitado nos pés (first.rs `ring`): raio de fora pela curva, largura até MaxWidth; v 0 por dentro.
        static void WriteRing(in LayeredPart part, int batch, int age, in Color color, in Space sp, ref EffectDrawSpan draw)
        {
            int n = age + 1;
            float outer = part.RadiusSpeed * n + part.RadiusCurve * n * (n + 1f);
            float inner = outer - Mathf.Min(outer, part.MaxWidth);
            float step = 360f / part.Segments;
            for (int s = 0; s < part.Segments; s++)
            {
                float u = (s % TextureSegments) / (float)TextureSegments, next = u + 1f / TextureSegments;
                float a0 = s * step * Mathf.Deg2Rad, a1 = (s + 1) * step * Mathf.Deg2Rad;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0), c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                var quad = new EffectWorldQuad
                {
                    P0 = sp.World(inner * c0, 0f, inner * s0), P1 = sp.World(inner * c1, 0f, inner * s1),
                    P2 = sp.World(outer * c1, 0f, outer * s1), P3 = sp.World(outer * c0, 0f, outer * s0),
                    Uv0 = new Vector2(u, 0f), Uv1 = new Vector2(next, 0f), Uv2 = new Vector2(next, 1f), Uv3 = new Vector2(u, 1f),
                    Color = color,
                };
                draw.WorldQuad(batch, quad);
            }
        }

        // A cúpula (first.rs `dome`): esfera centrada nos pés, Rows linhas de −90° a 90° e Segments colunas, girando
        // TurnPerTick por tick; um ângulo negativo é lido um grau acima (o polo de baixo é um furo de 1°).
        static void WriteDome(in LayeredPart part, int batch, int age, in Color color, in Space sp, ref EffectDrawSpan draw)
        {
            int n = age + 1;
            float radius = part.RadiusSpeed * n + part.RadiusCurve * n * (n + 1f);
            float yaw = part.TurnPerTick * n;
            float rowStep = 180f / part.Rows, columnStep = 360f / part.Segments;
            for (int row = 0; row < part.Rows; row++)
            {
                float phi = -90f + rowStep * row;
                float v = 1f - row / (float)part.Rows, vNext = 1f - (row + 1) / (float)part.Rows;
                for (int column = 0; column < part.Segments; column++)
                {
                    float theta = columnStep * column + yaw;
                    float u = column / (float)part.Segments, uNext = (column + 1) / (float)part.Segments;
                    var quad = new EffectWorldQuad
                    {
                        P0 = DomePoint(sp, radius, theta, phi), P1 = DomePoint(sp, radius, theta + columnStep, phi),
                        P2 = DomePoint(sp, radius, theta + columnStep, phi + rowStep), P3 = DomePoint(sp, radius, theta, phi + rowStep),
                        Uv0 = new Vector2(u, v), Uv1 = new Vector2(uNext, v), Uv2 = new Vector2(uNext, vNext), Uv3 = new Vector2(u, vNext),
                        Color = color,
                    };
                    draw.WorldQuad(batch, quad);
                }
            }
        }

        // O decalque no chão (lock-on e marcador de célula; rustnarok fx/cast_square.rs): um quadrado deitado Lift acima dos
        // pés, girando TurnPerTick por tick no rumo do Dome; a cor vai de Color a ColorB pela meia onda max(0, sen) de período
        // ColorTicks, e o alpha dela multiplica a envoltória. Os cantos seguem a ordem do anel; v 0 no lado −z da referência.
        static void WriteDecal(in LayeredPart part, int batch, int age, float alpha, in Space sp, ref EffectDrawSpan draw)
        {
            int n = age + 1;
            var color = part.Color;
            if (part.ColorTicks > 0f)
                color = Color.Lerp(part.Color, part.ColorB, Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * n / part.ColorTicks)));
            color.a *= alpha;
            float rad = part.TurnPerTick * n * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            float hx = part.Half.x, hz = part.Half.y;
            var quad = new EffectWorldQuad
            {
                P0 = DecalPoint(sp, part.Lift, -hx, -hz, cos, sin), P1 = DecalPoint(sp, part.Lift, -hx, hz, cos, sin),
                P2 = DecalPoint(sp, part.Lift, hx, hz, cos, sin), P3 = DecalPoint(sp, part.Lift, hx, -hz, cos, sin),
                Uv0 = new Vector2(0f, 0f), Uv1 = new Vector2(0f, 1f), Uv2 = new Vector2(1f, 1f), Uv3 = new Vector2(1f, 0f),
                Color = color,
            };
            draw.WorldQuad(batch, quad);
        }

        // (x, z) da referência girado no rumo do Dome: (0, 1) vai a (sen θ, cos θ).
        static Vector3 DecalPoint(in Space sp, float lift, float x, float z, float cos, float sin)
            => sp.World(x * cos + z * sin, lift, z * cos - x * sin);

        static Vector3 DomePoint(in Space sp, float radius, float theta, float phi)
        {
            float t = Lookup(theta) * Mathf.Deg2Rad, f = Lookup(phi) * Mathf.Deg2Rad;
            float flat = radius * Mathf.Cos(f);
            return sp.World(flat * Mathf.Sin(t), radius * Mathf.Sin(f), flat * Mathf.Cos(t));
        }

        static float Lookup(float degrees) => degrees < 0f ? degrees + 1f : degrees;

        // Uma partícula (first.rs: as fagulhas do Steal e os brilhos do Detoxify): sai a uma distância e inclinação
        // sorteadas, corre pelo rumo e sobe, as duas velocidades perdendo por tick; descendo abaixo dos pés, quica.
        static void WriteParticle(in LayeredPart part, int batch, int channel, int age, int spriteFrame, uint seed, in Color color,
            in Space sp, ref EffectDrawSpan draw)
        {
            float yaw = Turn(seed, channel + YawChannel) * Mathf.Deg2Rad;
            float around = Draw(seed, channel + AroundChannel, part.Around);
            float tilt = Draw(seed, channel + TiltChannel, part.Tilt) * Mathf.Deg2Rad;
            float run0 = Draw(seed, channel + RunChannel, part.Run), rise0 = Draw(seed, channel + RiseChannel, part.Rise);
            float sy = Mathf.Sin(yaw), cy = Mathf.Cos(yaw);

            float x = around * sy, y = around * cy * Mathf.Sin(tilt) + part.Lift, z = around * cy * Mathf.Cos(tilt);
            float run = run0, rise = rise0;
            int steps = age + 1;
            for (int k = 0; k < steps; k++)
            {
                if (part.RunDragTicks > 0f) run = Mathf.Max(run - run0 / part.RunDragTicks, 0f);
                x += run * sy;
                z += run * cy;
                if (part.RiseDragTicks > 0f) rise -= rise0 / part.RiseDragTicks;
                y += rise;
                if (part.Bounce > 0f && rise < 0f && y < 0f) rise /= -part.Bounce;
            }

            float scale = Draw(seed, channel + ScaleChannel, part.Scale);
            if (part.ShrinkTicks > 0f) scale *= 1f - steps / part.ShrinkTicks;
            if (IsSprite(part)) draw.Sprite(batch, 0, spriteFrame, sp.World(x, y, z), scale, part.SpinPerTick * steps, color);
            else
            {
                // Sem sprite (first.rs SPRINKLE_SAND): quadrado de textura de meia largura `scale` em unidades RO.
                float side = 2f * scale * sp.Ro;
                draw.Billboard(batch, sp.World(x, y, z), new Vector2(side, side), part.SpinPerTick * steps, color);
            }
        }
    }
}
