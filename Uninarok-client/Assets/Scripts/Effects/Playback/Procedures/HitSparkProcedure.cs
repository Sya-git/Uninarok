using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>hit_spark</c> (SPEC-0012 FR-13, plano 4.14, revisões 2026-12-10, segunda e terceira; D62, D63): o golpe padrão
    /// do client (EF_HIT1, 0) e o escuro (EF_HITDARK, 180), que a referência faz em código (rustnarok <c>effects.rs</c>,
    /// <c>HitSpark</c>). Um anel em pé, atravessado no rumo, que voa dos pés do alvo na direção para onde o alvo está virado (a
    /// outra ponta não conta), e quatro faíscas de sprite com
    /// rastro, duas à frente e duas atrás que pulam e quicam. Tudo fica onde estavam os pés do alvo ao nascer. Forma fechada
    /// sobre o tick, salvo o pulo das faíscas de trás, refeito por um laço de até a vida delas (≤ 30 ticks). Lotes: o do anel e
    /// o das faíscas.
    /// </summary>
    internal sealed class HitSparkProcedure : IEffectProcedure
    {
        // Ritmos fixos da referência (effects.rs, HitSpark; como D52).
        const float Opaque = 254f / 255f;
        const float RingStep = 0.7f, RingStepDrop = 0.035f;   // o passo k do anel é 0,7 − 0,035 k (ring_travel)
        const int RingHoldTicks = 4;                          // alpha 254 até o tick 4 ...
        const float RingAlphaDrop = 51f / 255f;               // ... e 51 a menos por tick depois (ring_alpha)
        const int SparkCount = 4, Trail = 3;                  // as duas primeiras à frente, as duas últimas atrás
        const float FrontTurnDegrees = 40f;                   // à frente: −40° a 40° do rumo
        const float BackFromDegrees = 140f, BackToDegrees = 220f;
        const float PitchDegrees = 50f;
        const float OutMin = 4f, OutMax = 7f;                 // saída no rumo da faísca
        const float SpeedMin = 0.6f, SpeedMax = 1.5f;         // por tick, no início
        const float RiseMin = 0.3f, RiseMax = 1.2f;           // subida inicial das de trás
        const float LifeMin = 6f, LifeMax = 30f;
        const float Bounce = -1.5f;                           // caindo abaixo do chão, a subida é dividida por −1,5

        const int ChannelsPerSpark = 8;

        /// <summary>Os sorteios de uma faísca (ângulos em radianos; comprimentos em RO).</summary>
        internal struct Spark
        {
            public float Yaw, Pitch, Out, Speed, Rise, Scale;
            public float Height;                          // saída acima dos pés: a do centro do anel
            public int Life;
            public bool Back;
        }

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is HitSparkParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.LengthTicks < 1 || p.RingSides < 3 || p.RingTicks < 1)
            {
                problem = "has no length, ring ticks or ring sides";
                return false;
            }
            if (layout.Batch(p.RingTexture, data.SrcBlend, data.DstBlend, EffectFacing.Ground, p.RingSides) < 0)
            {
                problem = "draws too many ring sides";
                return false;
            }
            if (!string.IsNullOrEmpty(p.SparkSprite)
                && (!layout.HasSpriteAction(p.SparkSprite, 0)
                    || layout.SpriteBatch(p.SparkSprite, data.SrcBlend, data.DstBlend, SparkCount * Trail) < 0))
            {
                problem = "cannot draw the sparks of sprite '" + p.SparkSprite + "'";
                return false;
            }
            lengthSeconds = p.LengthTicks * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is HitSparkParams p)) return;
            float ro = EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;
            var way = WayOf(frame.AnchorFacing);
            var feet = frame.AnchorBirth;
            int tick = frame.Tick;

            if (tick < p.RingTicks) WriteRing(p, tick, feet, way, ro, ref draw);
            if (string.IsNullOrEmpty(p.SparkSprite)) return;

            for (int i = 0; i < SparkCount; i++)
            {
                var spark = SparkOf(p, frame.Seed, i, way);
                if (tick >= spark.Life) continue;
                float alpha = Opaque * Mathf.Max(0f, 1f - (tick + 1f) / spark.Life);
                for (int copy = 0; copy < Trail; copy++)
                {
                    // A cópia i fica onde a faísca estava i ticks antes; antes do primeiro tick, nos pés.
                    var place = tick >= copy ? PlaceOf(spark, tick - copy) : Vector3.zero;
                    float share = (Trail - copy) / (float)Trail;
                    var tint = new Color(p.SparkColor.r, p.SparkColor.g, p.SparkColor.b, alpha * share);
                    draw.Sprite(1, 0, 0, feet + place * ro, spark.Scale * (6 - copy) / 6f, 0f, tint);
                }
            }
        }

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHitsOf(EffectAsset asset) => false;

        /// <summary>O rumo no chão (x leste, y = z norte): para onde o alvo estava virado ao nascer (effects.rs, <c>drift</c>);
        /// desconhecido, o sul, a direção 0 da referência (D63).</summary>
        internal static Vector2 WayOf(Vector2 facing) => facing.sqrMagnitude > 1e-8f ? facing.normalized : new Vector2(0f, -1f);

        /// <summary>A faísca <paramref name="index"/> da semente, para um anel que voa em <paramref name="way"/> (effects.rs, sparks).</summary>
        internal static Spark SparkOf(HitSparkParams p, uint seed, int index, Vector2 way)
        {
            int channel = index * ChannelsPerSpark;
            bool back = index >= SparkCount / 2;
            float toward = Mathf.Atan2(way.x, way.y);
            float turn = back
                ? EffectRandom.Range(seed, channel, BackFromDegrees, BackToDegrees)
                : EffectRandom.Range(seed, channel, -FrontTurnDegrees, FrontTurnDegrees);
            return new Spark
            {
                Yaw = toward + turn * Mathf.Deg2Rad,
                Pitch = EffectRandom.Range(seed, channel + 1, -PitchDegrees, PitchDegrees) * Mathf.Deg2Rad,
                Out = EffectRandom.Range(seed, channel + 2, OutMin, OutMax),
                Speed = EffectRandom.Range(seed, channel + 3, SpeedMin, SpeedMax),
                Back = back,
                Rise = back ? EffectRandom.Range(seed, channel + 4, RiseMin, RiseMax) : 0f,
                Scale = EffectRandom.Range(seed, channel + 5, p.SparkScale.Min, p.SparkScale.Max),
                Life = Mathf.Min((int)EffectRandom.Range(seed, channel + 6, LifeMin, LifeMax), (int)LifeMax),
                Height = p.RingHeightRo,
            };
        }

        /// <summary>
        /// Onde a faísca está no tick desenhado <paramref name="tick"/> (depois de tick + 1 passos), em RO a partir dos pés. As da
        /// frente andam no rumo com v·(n − n(n + 1)/(4L)); as de trás andam no chão, com a velocidade caindo à metade ao longo da
        /// vida, pulam e quicam no chão dos pés (plano, D62).
        /// </summary>
        internal static Vector3 PlaceOf(in Spark spark, int tick)
        {
            float sin = Mathf.Sin(spark.Yaw), cos = Mathf.Cos(spark.Yaw);
            // O rumo inclinado: a inclinação gira em torno do eixo leste–oeste (Spark::heading).
            var heading = new Vector3(sin, cos * Mathf.Sin(spark.Pitch), cos * Mathf.Cos(spark.Pitch));
            var place = heading * spark.Out;
            place.y += spark.Height;
            int steps = tick + 1;
            if (!spark.Back)
                return place + heading * (spark.Speed * (steps - steps * (steps + 1f) / (4f * spark.Life)));

            float up = spark.Rise;
            for (int step = 1; step <= steps; step++)
            {
                float speed = spark.Speed * (1f - 0.5f * step / spark.Life);
                up -= 2f * spark.Rise / spark.Life;
                place.x += sin * speed;
                place.y += up;
                place.z += cos * speed;
                if (up < 0f && place.y < 0f) up /= Bounce;
            }
            return place;
        }

        static void WriteRing(HitSparkParams p, int tick, in Vector3 feet, Vector2 way, float ro, ref EffectDrawSpan draw)
        {
            int steps = Mathf.Min(tick, p.RingTicks - 1) + 1;
            float travel = RingStep * steps - RingStepDrop * steps * (steps + 1) * 0.5f;
            float alpha = Mathf.Max(0f, Opaque - RingAlphaDrop * Mathf.Max(0, tick - RingHoldTicks));
            if (alpha <= 0f) return;

            var along = new Vector3(way.x, 0f, way.y);
            var across = new Vector3(way.y, 0f, -way.x);          // o horizontal do plano em pé
            var middle = feet + (along * travel + Vector3.up * p.RingHeightRo) * ro;
            var color = new Color(1f, 1f, 1f, alpha);
            var funnel = along * (p.RingFunnelRo * ro);
            float inner = p.RingInnerRo * ro, outer = p.RingOuterRo * ro;

            var from = across;                                    // lado 0: cos 1, sen 0
            for (int side = 0; side < p.RingSides; side++)
            {
                float turn = (side + 1) / (float)p.RingSides * 2f * Mathf.PI;
                var to = across * Mathf.Cos(turn) + Vector3.up * Mathf.Sin(turn);
                // u sobe 0,25 por lado e recomeça a cada quatro; v de 0 (dentro, o lado cheio da textura) a 1 (fora). A
                // referência conta v do topo da imagem (1 dentro); no Unity o 0 é a base.
                float u0 = side % 4 * 0.25f, u1 = u0 + 0.25f;
                var quad = new EffectWorldQuad
                {
                    P0 = middle + from * inner, P1 = middle + from * outer + funnel,
                    P2 = middle + to * outer + funnel, P3 = middle + to * inner,
                    Uv0 = new Vector2(u0, 0f), Uv1 = new Vector2(u0, 1f), Uv2 = new Vector2(u1, 1f), Uv3 = new Vector2(u1, 0f),
                    Color = color,
                };
                draw.WorldQuad(0, quad);
                from = to;
            }
        }
    }
}
