using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>fall_per_hit</c> (SPEC-0012 FR-13, plano 4.14, D52, D53): uma flecha por golpe, em duas faixas cruzadas, que
    /// cai até os pés da âncora de agora; um anel plano que abre no tick seguinte ao pouso; e, quando os dados pedem, faíscas
    /// de sprite que saem de onde está a flecha mais nova. Comportamento da referência (rustnarok, Cold Bolt e Fire Bolt),
    /// em forma fechada sobre o tick. Lotes: um por textura de flecha (0 em diante), o do anel e o das faíscas.
    /// </summary>
    internal sealed class FallPerHitProcedure : IEffectProcedure
    {
        // Ritmos fixos da referência (D53).
        const float Opaque = 254f / 255f;                 // flecha, anel e faísca
        const float RingGrowthDivisor = 70f;              // o passo da borda diminui 2 × RingStep a cada 70 ticks
        const float RingRise = 25.4f / 255f;              // alpha ganho por tick ao abrir
        const float RingFadeTicks = 10f;                  // ticks finais em que o anel some
        const float SparkTurnDegrees = 20f;               // desvio do rumo da flecha, para cada lado
        const float SparkPitchDegrees = 10f;              // inclinação, para cima ou para baixo
        const float SparkBrake = 1.5f;                    // a faísca perde velocidade / (1,5 × vida) por tick

        // Canais de sorteio: (objeto, parâmetro). As faíscas ficam numa faixa própria.
        const int ChannelsPerObject = 8, SparkChannels = 1 << 16;

        /// <summary>O sorteio de uma flecha, em unidades RO a partir dos pés.</summary>
        struct Arrow
        {
            public Vector3 From, Way;                     // Way unitário
            public int Lands;                             // idade em que chega à altura dos pés e para
        }

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is FallPerHitParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.TextureCount < 1 || p.MaxObjects < 1 || p.LengthTicks < 1 || !(p.SpeedRo > 0f) || !(p.StartBoxMin.y > 0f)
                || p.RingSides < 3)
            {
                problem = "has no textures, objects, length, speed, height or ring sides";
                return false;
            }

            int objects = ObjectCount(p, hits);
            for (int i = 0; i < p.TextureCount; i++)
                if (layout.Batch(p.FirstTexture + i, data.SrcBlend, data.DstBlend, EffectFacing.Ground, objects * 2) < 0)
                {
                    problem = "draws too many arrows";
                    return false;
                }
            if (layout.Batch(p.RingTexture, data.SrcBlend, data.DstBlend, EffectFacing.Ground, objects * p.RingSides) < 0)
            {
                problem = "draws too many rings";
                return false;
            }
            if (!string.IsNullOrEmpty(p.SparkSprite))
            {
                // Vivas ao mesmo tempo: as nascidas nos últimos SparkLife.Max ticks.
                int alive = p.SparkEvery > 0 ? Mathf.Max(1, Mathf.CeilToInt(p.SparkLife.Max / p.SparkEvery)) : 0;
                if (alive == 0 || !layout.HasSpriteAction(p.SparkSprite, 0)
                    || layout.SpriteBatch(p.SparkSprite, data.SrcBlend, data.DstBlend, alive) < 0)
                {
                    problem = "cannot draw the sparks of sprite '" + p.SparkSprite + "'";
                    return false;
                }
            }

            lengthSeconds = p.LengthTicks * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is FallPerHitParams p)) return;
            int objects = ObjectCount(p, frame.Hits);
            float ro = EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;
            var feet = frame.AnchorNow;

            for (int hit = 0; hit < objects; hit++)
            {
                int age = frame.Tick - BornAt(p, hit);
                if (age < 0) continue;
                var arrow = ArrowOf(p, hit, frame.Seed);
                WriteArrow(p, arrow, age, feet, ro, ref draw);
                WriteRing(p, age - arrow.Lands - 1, feet, ro, ref draw);
            }

            if (!string.IsNullOrEmpty(p.SparkSprite)) WriteSparks(p, frame, objects, ro, ref draw);
        }

        public int HitTick(EffectAsset asset, int hit, uint seed)
        {
            if (!(asset.Authored.Params is FallPerHitParams p) || hit < 0 || hit >= p.MaxObjects || !(p.SpeedRo > 0f)) return -1;
            return BornAt(p, hit) + ArrowOf(p, hit, seed).Lands;
        }

        public bool UsesHitsOf(EffectAsset asset) => true;

        static int ObjectCount(FallPerHitParams p, int hits) => Mathf.Clamp(hits, 1, p.MaxObjects);

        static int BornAt(FallPerHitParams p, int hit) => p.FirstTick + p.EveryTicks * hit;

        // Nasce na caixa inicial e mira um ponto a até AimSpread dos pés; o mesmo sorteio serve o desenho e o HitTick.
        static Arrow ArrowOf(FallPerHitParams p, int hit, uint seed)
        {
            int channel = hit * ChannelsPerObject;
            var from = new Vector3(
                EffectRandom.Range(seed, channel, p.StartBoxMin.x, p.StartBoxMax.x),
                EffectRandom.Range(seed, channel + 1, p.StartBoxMin.y, p.StartBoxMax.y),
                EffectRandom.Range(seed, channel + 2, p.StartBoxMin.z, p.StartBoxMax.z));
            var aim = new Vector3(
                EffectRandom.Range(seed, channel + 3, -p.AimSpread, p.AimSpread), 0f,
                EffectRandom.Range(seed, channel + 4, -p.AimSpread, p.AimSpread));
            var delta = aim - from;
            float length = delta.magnitude;
            return new Arrow
            {
                From = from,
                Way = delta / length,
                // O primeiro tick em que o percurso, (idade + 1) × velocidade, alcança a mira.
                Lands = Mathf.Max(0, Mathf.CeilToInt(length / p.SpeedRo) - 1),
            };
        }

        /// <summary>Onde a flecha está, em unidades RO a partir dos pés: anda até pousar e então fica.</summary>
        static Vector3 PlaceOf(FallPerHitParams p, in Arrow arrow, int age)
            => arrow.From + arrow.Way * (p.SpeedRo * (Mathf.Min(age, arrow.Lands) + 1));

        static void WriteArrow(FallPerHitParams p, in Arrow arrow, int age, in Vector3 feet, float ro, ref EffectDrawSpan draw)
        {
            // Ao pousar a vida salta para LandedAge.
            int life = age >= arrow.Lands ? p.LandedAge + age - arrow.Lands : age;
            if (life >= p.LifeTicks) return;
            float fade = life < p.FadeFrom ? 1f : (p.LifeTicks - life) / (float)(p.LifeTicks - p.FadeFrom);

            var way = arrow.Way;
            var across = new Vector3(way.z, 0f, -way.x);
            across = across.sqrMagnitude > 1e-12f ? across.normalized : Vector3.right;
            var middle = feet + PlaceOf(p, arrow, age) * ro;
            var along = way * (p.HalfLength * ro);
            var color = new Color(1f, 1f, 1f, Opaque * fade);
            int batch = age % p.TextureCount;             // a textura troca por tick
            WriteStreak(batch, middle, along, across * (p.HalfWidth * ro), color, ref draw);
            WriteStreak(batch, middle, along, Vector3.Cross(way, across) * (p.HalfWidth * ro), color, ref draw);
        }

        // A textura corre da ponta da frente (u 0) para a de trás.
        static void WriteStreak(int batch, in Vector3 middle, in Vector3 along, in Vector3 side, in Color color,
            ref EffectDrawSpan draw)
        {
            var quad = new EffectWorldQuad
            {
                P0 = middle + along - side, P1 = middle - along - side, P2 = middle - along + side, P3 = middle + along + side,
                Uv0 = new Vector2(0f, 0f), Uv1 = new Vector2(1f, 0f), Uv2 = new Vector2(1f, 1f), Uv3 = new Vector2(0f, 1f),
                Color = color,
            };
            draw.WorldQuad(batch, quad);
        }

        static void WriteRing(FallPerHitParams p, int age, in Vector3 feet, float ro, ref EffectDrawSpan draw)
        {
            if (age < 0 || age >= p.RingLife) return;
            // Soma dos passos RingStep × (1 − 2k / 70), k = 1 .. age + 1.
            int steps = age + 1;
            float outer = p.RingStep * (steps - steps * (steps + 1) / RingGrowthDivisor) * ro;
            float inner = outer - Mathf.Min(outer, p.RingWidth * ro);
            float alpha = Mathf.Min(Mathf.Min(Opaque, RingRise * steps), Opaque * (p.RingLife - age) / RingFadeTicks);

            var centre = feet + new Vector3(0f, p.RingLift * ro, 0f);
            var color = new Color(1f, 1f, 1f, alpha);
            var from = new Vector3(0f, 0f, 1f);
            for (int side = 0; side < p.RingSides; side++)
            {
                float u0 = side / (float)p.RingSides, u1 = (side + 1) / (float)p.RingSides;
                float turn = u1 * 2f * Mathf.PI;
                var to = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                var quad = new EffectWorldQuad
                {
                    P0 = centre + from * inner, P1 = centre + from * outer, P2 = centre + to * outer, P3 = centre + to * inner,
                    Uv0 = new Vector2(u0, 0f), Uv1 = new Vector2(u0, 1f), Uv2 = new Vector2(u1, 1f), Uv3 = new Vector2(u1, 0f),
                    Color = color,
                };
                draw.WorldQuad(p.TextureCount, quad);
                from = to;
            }
        }

        // Uma faísca a cada SparkEvery ticks até o fim do efeito; só as que ainda podem estar vivas são percorridas.
        static void WriteSparks(FallPerHitParams p, in EffectProcedureFrame frame, int objects, float ro, ref EffectDrawSpan draw)
        {
            int tick = frame.Tick, every = p.SparkEvery;
            for (int k = Mathf.Max(1, (tick - Mathf.CeilToInt(p.SparkLife.Max)) / every + 1); ; k++)
            {
                int born = k * every;
                if (born > tick || born >= p.LengthTicks) break;

                int channel = SparkChannels + k * ChannelsPerObject;
                int age = tick - born;
                int life = (int)EffectRandom.Range(frame.Seed, channel, p.SparkLife.Min, p.SparkLife.Max);
                if (age >= life) continue;

                // Sai de onde a flecha mais nova estava ao nascer a faísca, no rumo dela; antes da primeira, dos pés.
                var from = Vector3.zero;
                float yaw = 0f;
                if (born >= p.FirstTick)
                {
                    int hit = p.EveryTicks > 0 ? Mathf.Min((born - p.FirstTick) / p.EveryTicks, objects - 1) : objects - 1;
                    var arrow = ArrowOf(p, hit, frame.Seed);
                    from = PlaceOf(p, arrow, born - BornAt(p, hit));
                    yaw = Mathf.Atan2(arrow.Way.x, arrow.Way.z);
                }
                yaw += EffectRandom.Range(frame.Seed, channel + 1, -SparkTurnDegrees, SparkTurnDegrees) * Mathf.Deg2Rad;
                float pitch = EffectRandom.Range(frame.Seed, channel + 2, -SparkPitchDegrees, SparkPitchDegrees) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Cos(pitch) * Mathf.Sin(yaw), Mathf.Sin(pitch), Mathf.Cos(pitch) * Mathf.Cos(yaw));

                float speed = EffectRandom.Range(frame.Seed, channel + 3, p.SparkSpeed.Min, p.SparkSpeed.Max);
                int steps = age + 1;
                float moved = speed * steps - speed / (SparkBrake * life) * (steps * (steps + 1) * 0.5f);
                float share = (life - age) / (float)life;     // encolhe e some ao longo da vida
                float scale = EffectRandom.Range(frame.Seed, channel + 4, p.SparkScale.Min, p.SparkScale.Max) * share;

                draw.Sprite(p.TextureCount + 1, 0, tick / every, frame.AnchorNow + (from + way * moved) * ro, scale, 0f,
                    new Color(1f, 1f, 1f, Opaque * share));
            }
        }
    }
}
