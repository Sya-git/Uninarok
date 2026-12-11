using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>burst</c> (SPEC-0014 FR-10; PLAN-0014 4.9, contrato do PLAN-0012 4.14): um disco macio e raios finos que
    /// giram e crescem, chapados na tela acima dos pés da âncora de agora, por cima da cena. Comportamento da referência
    /// (rustnarok, src/fx/prims/burst.rs), puro no tick. Os pixels de tela da referência viram unidades pelo
    /// <c>PixelsPerCell</c>; os quads são montados no plano da câmera (um triângulo é um quad com um canto repetido).
    /// Lotes: o do disco (se houver) e o dos raios.
    /// </summary>
    internal sealed class BurstProcedure : IEffectProcedure
    {
        // Formas e sorteios fixos da referência. Os rand(n) vão de 0 a n − 1.
        const int DiscSegments = 10;                      // setores de 36°
        const float DiscSegmentDegrees = 36f;
        const int DiscTextureSegments = 4;                // a textura se repete a cada 4 setores
        const int AngleDraws = 360;
        const int TurnDraws = 60, TurnBase = 10;          // giro por tick, em décimos de grau
        const int HalfDraws = 25, HalfBase = 5;           // meia largura, em décimos de grau
        const float Tenth = 0.1f;

        // Canais de sorteio: (raio, parâmetro).
        const int ChannelsPerRay = 8;
        const int AngleChannel = 0, TurnChannel = 1, HalfChannel = 2, LengthChannel = 3, GrowthChannel = 4;

        /// <summary>Um raio ao nascer: ângulo e meia largura em graus, comprimento em pixels; giro e crescimento por tick.</summary>
        internal struct Ray
        {
            public float Angle, Turn, Half, Length, Growth;
        }

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is BurstParams p)) { problem = "has parameters of another procedure"; return false; }
            bool disc = p.DiscRadius > 0f;
            if (p.LifeTicks < 1 || p.RayCount < 0 || (!disc && p.RayCount == 0)) { problem = "has no life, disc or rays"; return false; }
            if (p.RayCount > 0 && !(p.RayTurnDrag > 0f)) { problem = "has rays without a turn drag"; return false; }

            if (disc && layout.Batch(p.DiscTexture, data.SrcBlend, data.DstBlend, EffectFacing.Ground, DiscSegments, true) < 0)
            {
                problem = "cannot draw the disc";
                return false;
            }
            if (p.RayCount > 0
                && layout.Batch(p.RayTexture, data.SrcBlend, data.DstBlend, EffectFacing.Ground, p.RayCount, true) < 0)
            {
                problem = "draws too many rays";
                return false;
            }

            lengthSeconds = p.LifeTicks * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is BurstParams p)) return;
            int tick = frame.Tick;
            if (tick < 0 || tick >= p.LifeTicks) return;

            float pixel = EffectUnits.GatCell / frame.Settings.PixelsPerCell;
            Vector3 right = frame.View.Right * pixel, up = frame.View.Up * pixel;
            Vector3 center = frame.AnchorNow + up * p.RisePixels;
            bool disc = p.DiscRadius > 0f;

            if (disc) WriteDisc(p, tick, center, right, up, ref draw);
            if (p.RayCount > 0) WriteRays(p, tick, frame.Seed, disc ? 1 : 0, center, right, up, ref draw);
        }

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHitsOf(EffectAsset asset) => false;

        internal static Ray RayOf(BurstParams p, uint seed, int index)
        {
            int channel = index * ChannelsPerRay;
            return new Ray
            {
                Angle = Draw(seed, channel + AngleChannel, AngleDraws),
                Turn = (Draw(seed, channel + TurnChannel, TurnDraws) + TurnBase) * Tenth,
                Half = (Draw(seed, channel + HalfChannel, HalfDraws) + HalfBase) * Tenth,
                Length = Draw(seed, channel + LengthChannel, p.RayLengthRandom) + p.RayLength,
                Growth = (Draw(seed, channel + GrowthChannel, p.RayGrowthRandom) + p.RayGrowth) * Tenth,
            };
        }

        static int Draw(uint seed, int channel, int n)
            => n <= 0 ? 0 : Mathf.Min(n - 1, (int)EffectRandom.Range(seed, channel, 0f, n));

        /// <summary>Alpha (0 a 255, inteiro) no tick: sobe <c>Step</c> por tick até <c>Max</c> e, a partir de <c>FadeTick</c>,
        /// desce por igual até zero em <paramref name="life"/>. Passo a passo em float, como a referência; o laço é limitado
        /// pela vida.</summary>
        static int AlphaAt(int tick, in BurstAlpha a, int life)
        {
            float alpha = 0f, step = a.Step;
            for (int age = 0; age <= tick; age++)
            {
                if (age == a.FadeTick) step = -alpha / (life - age);
                alpha = Mathf.Clamp(alpha + step, 0f, a.Max);
            }
            return (int)alpha;
        }

        // Ponto a `radius` do centro, anti-horário na tela, em graus inteiros; um ângulo negativo é lido um grau acima, como
        // as tabelas do jogo.
        static Vector3 Point(in Vector3 center, in Vector3 right, in Vector3 up, float radius, float degrees)
        {
            int whole = (int)degrees;
            if (degrees <= -1f) whole++;
            float rad = whole * Mathf.Deg2Rad;
            return center + right * (radius * Mathf.Cos(rad)) + up * (radius * Mathf.Sin(rad));
        }

        // Os uv têm v invertido para a convenção do Unity: a referência usa v 1 no centro do disco e 0 na borda.
        static void WriteDisc(BurstParams p, int tick, in Vector3 center, in Vector3 right, in Vector3 up, ref EffectDrawSpan draw)
        {
            int alpha = AlphaAt(tick, p.DiscAlpha, p.LifeTicks);
            if (alpha <= 0) return;
            var color = new Color(1f, 1f, 1f, alpha / 255f);
            for (int i = 0; i < DiscSegments; i++)
            {
                float u = (i % DiscTextureSegments) / (float)DiscTextureSegments;
                float next = u + 1f / DiscTextureSegments;
                var from = Point(center, right, up, p.DiscRadius, i * DiscSegmentDegrees);
                var to = Point(center, right, up, p.DiscRadius, (i + 1) * DiscSegmentDegrees);
                var quad = new EffectWorldQuad
                {
                    P0 = center, P1 = to, P2 = from, P3 = from,
                    Uv0 = new Vector2(u, 0f), Uv1 = new Vector2(next, 1f), Uv2 = new Vector2(u, 1f), Uv3 = new Vector2(u, 1f),
                    Color = color,
                };
                draw.WorldQuad(0, quad);
            }
        }

        // Cada raio é um triângulo fino a partir do centro; o giro perde Turn / RayTurnDrag antes de cada passo.
        static void WriteRays(BurstParams p, int tick, uint seed, int batch, in Vector3 center, in Vector3 right, in Vector3 up,
            ref EffectDrawSpan draw)
        {
            int alpha = AlphaAt(tick, p.RayAlpha, p.LifeTicks);
            if (alpha <= 0) return;
            var color = new Color(1f, 1f, 1f, alpha / 255f);
            int steps = tick + 1;
            for (int i = 0; i < p.RayCount; i++)
            {
                var ray = RayOf(p, seed, i);
                float angle = ray.Angle + ray.Turn * steps - ray.Turn / p.RayTurnDrag * steps * (steps + 1) * 0.5f;
                float length = ray.Length + ray.Growth * steps;
                var low = Point(center, right, up, length, angle - ray.Half);
                var high = Point(center, right, up, length, angle + ray.Half);
                var quad = new EffectWorldQuad
                {
                    P0 = center, P1 = low, P2 = high, P3 = high,
                    Uv0 = new Vector2(0.5f, 1f), Uv1 = new Vector2(1f, 0f), Uv2 = new Vector2(0f, 0f), Uv3 = new Vector2(0f, 0f),
                    Color = color,
                };
                draw.WorldQuad(batch, quad);
            }
        }
    }
}
