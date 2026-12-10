using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>rising_bands</c> (SPEC-0012 FR-13, plano 4.14, D52): faixas de segmentos em volta da âncora de agora, que
    /// crescem, ondulam e somem, e grupos de brilhos billboard que sobem por dentro delas. Comportamento da referência
    /// (rustnarok, objeto de cura), em forma fechada sobre o tick. Lotes: um por textura de faixa (na ordem em que aparecem),
    /// os dos brilhos e do clarão de cada conjunto de brilhos. As auras de cast (SPEC-0014 FR-10; rustnarok, src/fx/effects.rs, <c>turning</c> e
    /// <c>bloom</c>) são os movimentos <see cref="RisingBandMotion.Turning"/> e <see cref="RisingBandMotion.Blooming"/>.
    /// </summary>
    internal sealed class RisingBandsProcedure : IEffectProcedure
    {
        // Ritmos fixos da referência (D52; rustnarok, src/fx/world_fx/heal.rs). Alphas em 0..255.
        const int GrowAge = 90;                           // a altura segue sen(idade) até esta idade
        const float WaveBase = 0.75f, WaveSwing = 0.25f;  // fração da altura em função da onda
        const int WaveSegmentDegrees = 34;                // fase da onda entre segmentos vizinhos
        const int BandRise = 5, BandRiseTicks = 16;       // alpha da faixa ganho por tick ao abrir
        const int BandFall = 2;                           // alpha perdido por tick a partir de FadeAge
        const int SparkleRise = 15, SparkleRiseAge = 10;  // alpha do brilho ganho por tick até esta idade
        const int SparkleFall = 3;                        // alpha perdido em todo tick
        const float SparkleSpinDegrees = 5f;              // por tick; na tela, anti-horário
        const float SparklePhaseDegrees = -45f;           // os cantos da textura ficam nos eixos da tela
        const float DiagonalToSide = 1.41421356f;         // Size é a meia diagonal do brilho
        const int FlashAge = 35, FlashStep = 7;           // clarão quando idade + 7 × k é 35 ou 36

        // Ritmos fixos do cone que floresce; raios em centésimos de unidade RO, para os passos fecharem em 4,00.
        const int BloomStartRadius = 410, BloomStartLean = 80, BloomRestartRadius = 337, BloomRestartLean = 74;
        const int BloomWiden = 7, BloomFullRadius = 400, BloomGoneLean = 10;          // por tick: +0,07 e -1 grau
        const int BloomRise = 10, BloomFall = 3;                                      // alpha abaixo e a partir de 4,00
        const float BloomSwing = 0.3f;                                                // fração da altura que ondula
        const int BloomRiseTicks = (BloomFullRadius - BloomRestartRadius + BloomWiden - 1) / BloomWiden;
        const int BloomPeriod = BloomRiseTicks + (BloomRiseTicks * BloomRise + BloomFall - 1) / BloomFall;

        // Canais de sorteio: (faixa, passada, parâmetro); os brilhos ficam numa faixa própria.
        const int ChannelsPerBand = 1 << 16, ChannelsPerPass = 1 << 8, ChannelsPerSparkle = 4, SparkleChannels = 1 << 28;
        const int SecondSparkleChannels = 1 << 29;
        const int StartChannel = 0, RadiusChannel = 1, HeightChannel = 2, SegmentHeightChannel = 3;

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is RisingBandsParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.LengthTicks < 1 || p.Bands == null || p.Bands.Length == 0) { problem = "has no length or bands"; return false; }
            for (int i = 0; i < p.Bands.Length; i++)
                if (p.Bands[i].Segments < 2 || p.Bands[i].Passes == null || p.Bands[i].Passes.Length == 0)
                {
                    problem = "has a band without segments or passes";
                    return false;
                }

            for (int i = 0; i < p.Bands.Length; i++)
            {
                if (!IsFirstOfTexture(p.Bands, i)) continue;
                long quads = 0;
                for (int j = i; j < p.Bands.Length; j++)
                    if (p.Bands[j].Texture == p.Bands[i].Texture)
                        quads += (long)p.Bands[j].Passes.Length * (p.Bands[j].Segments - 1);
                if (layout.Batch(p.Bands[i].Texture, data.SrcBlend, data.DstBlend, EffectFacing.Ground,
                        (int)System.Math.Min(quads, int.MaxValue)) < 0)
                {
                    problem = "draws too many bands";
                    return false;
                }
            }

            if (!LayoutSparkles(p.Sparkles, data, ref layout) || !LayoutSparkles(p.SecondSparkles, data, ref layout))
            {
                problem = "draws too many sparkles";
                return false;
            }

            lengthSeconds = p.LengthTicks * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is RisingBandsParams p)) return;
            float ro = EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;

            int batches = 0;                              // lotes de faixa, contados como no Layout
            for (int i = 0; i < p.Bands.Length; i++)
            {
                int batch = batches;
                if (IsFirstOfTexture(p.Bands, i)) batches++;
                else batch = BandBatch(p.Bands, p.Bands[i].Texture);
                // Cura: o tick da volta. Auras: o tempo segue através das voltas do laço, sem emenda.
                int age = p.Bands[i].Motion == RisingBandMotion.Wall ? frame.Tick : frame.Cycle * p.LengthTicks + frame.Tick;
                WriteBand(p.Bands[i], i, batch, age, frame, ro, ref draw);
            }

            if (HasSparkles(p.Sparkles))
            {
                WriteSparkles(p.Sparkles, batches, SparkleChannels, frame, ro, ref draw);
                batches += HasFlashBatch(p.Sparkles) ? 2 : 1;
            }
            if (HasSparkles(p.SecondSparkles))
                WriteSparkles(p.SecondSparkles, batches, SecondSparkleChannels, frame, ro, ref draw);
        }

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHitsOf(EffectAsset asset) => false;

        static bool IsFirstOfTexture(RisingBand[] bands, int index)
        {
            for (int i = 0; i < index; i++)
                if (bands[i].Texture == bands[index].Texture) return false;
            return true;
        }

        static int BandBatch(RisingBand[] bands, int texture)
        {
            int batch = 0;
            for (int i = 0; i < bands.Length; i++)
            {
                if (!IsFirstOfTexture(bands, i)) continue;
                if (bands[i].Texture == texture) break;
                batch++;
            }
            return batch;
        }

        static bool HasSparkles(in RisingSparkles s) => s.Count > 0 && s.EveryTicks > 0 && s.LastTick >= s.FirstTick;

        static bool HasFlashBatch(in RisingSparkles s) => s.FlashTexture >= 0 && s.FlashTexture != s.Texture;

        // O lote dos brilhos de um conjunto e o do clarão, com lugar para os vivos ao mesmo tempo.
        static bool LayoutSparkles(in RisingSparkles s, AuthoredData data, ref EffectLayoutBuilder layout)
        {
            if (!HasSparkles(s)) return true;
            // Vivos ao mesmo tempo: os grupos nascidos durante a vida de um brilho, no máximo todos.
            int alive = Mathf.Min((SparkleLife() - 1) / s.EveryTicks, (s.LastTick - s.FirstTick) / s.EveryTicks) + 1;
            int quads = (int)System.Math.Min((long)alive * s.Count, int.MaxValue);
            return layout.Batch(s.Texture, data.SrcBlend, data.DstBlend, EffectFacing.Camera, quads) >= 0
                && (!HasFlashBatch(s) || layout.Batch(s.FlashTexture, data.SrcBlend, data.DstBlend, EffectFacing.Camera, quads) >= 0);
        }

        static int BandAlpha(int tick, int fadeAge)
            => Mathf.Max(0, BandRise * Mathf.Max(0, Mathf.Min(tick + 1, Mathf.Min(BandRiseTicks, fadeAge)))
                            - BandFall * Mathf.Max(0, tick - fadeAge + 1));

        static int SparkleAlpha(int age)
            => Mathf.Max(0, (SparkleRise - SparkleFall) * (Mathf.Min(age, SparkleRiseAge) + 1)
                            - SparkleFall * Mathf.Max(0, age - SparkleRiseAge));

        /// <summary>A primeira idade em que o brilho já sumiu.</summary>
        static int SparkleLife()
            => SparkleRiseAge + (SparkleRise - SparkleFall) * (SparkleRiseAge + 1) / SparkleFall;

        // O cone em um tick, em forma fechada: o primeiro perde alpha a partir do inicial; cada renascido dura BloomPeriod
        // ticks. Devolve o alpha; 0 no tick em que um cone some e outro nasce.
        static int Bloom(int tick, int firstAlpha, out int radius, out int lean)
        {
            int gone = Mathf.Min((firstAlpha + BloomFall - 1) / BloomFall, BloomStartLean - BloomGoneLean) - 1;
            if (tick < gone)
            {
                radius = BloomStartRadius + BloomWiden * (tick + 1);
                lean = BloomStartLean - (tick + 1);
                return firstAlpha - BloomFall * (tick + 1);
            }

            radius = lean = 0;
            int since = tick - gone;
            if (since <= 0) return 0;
            int age = (since - 1) % BloomPeriod + 1;
            radius = BloomRestartRadius + BloomWiden * age;
            lean = BloomRestartLean - age;
            return age <= BloomRiseTicks
                ? BloomRise * age
                : Mathf.Max(0, BloomRise * BloomRiseTicks - BloomFall * (age - BloomRiseTicks));
        }

        // Cada passada é uma volta de segmentos; um quad liga cada segmento ao anterior, com a base no chão.
        static void WriteBand(in RisingBand band, int index, int batch, int age, in EffectProcedureFrame frame, float ro,
            ref EffectDrawSpan draw)
        {
            int wallAlpha = band.Motion == RisingBandMotion.Wall ? BandAlpha(age, band.FadeAge) : 0;
            if (band.Motion == RisingBandMotion.Wall && wallAlpha <= 0) return;

            float grow = age <= GrowAge ? Mathf.Sin(age * Mathf.Deg2Rad) : 1f;
            int bandChannel = index * ChannelsPerBand;
            float sharedDraw = EffectRandom.Range(frame.Seed, bandChannel + ChannelsPerBand - 1, 0f, 1f);

            for (int pass = 0; pass < band.Passes.Length; pass++)
            {
                var ring = band.Passes[pass];
                int alpha = wallAlpha, bloomRadius = 0, bloomLean = 0;
                if (band.Motion == RisingBandMotion.Turning)
                    alpha = ring.Alpha;
                else if (band.Motion == RisingBandMotion.Blooming)
                    alpha = Bloom(age, ring.Alpha, out bloomRadius, out bloomLean);
                if (alpha <= 0) continue;

                var color = new Color(band.Color.r, band.Color.g, band.Color.b, alpha / 255f);
                int channel = bandChannel + pass * ChannelsPerPass;
                float start = ring.RandomStart
                    ? EffectRandom.Range(frame.Seed, channel + StartChannel, 0f, 360f)
                    : ring.StartDegrees;
                float radius = ring.Radius + EffectRandom.Range(frame.Seed, channel + RadiusChannel, 0f, ring.RadiusRandom);
                float leanDegrees = ring.LeanDegrees;
                if (band.Motion == RisingBandMotion.Turning)
                    start += ring.TurnPerTick * age;
                else if (band.Motion == RisingBandMotion.Blooming)
                {
                    radius = bloomRadius / 100f;
                    leanDegrees = bloomLean;
                }
                float passDraw = band.SharedHeightDraw
                    ? sharedDraw
                    : EffectRandom.Range(frame.Seed, channel + HeightChannel, 0f, 1f);
                float lean = leanDegrees * Mathf.Deg2Rad;
                float swing = Mathf.Sin((ring.WaveSpeed * age + ring.WavePhaseDegrees) % 360f * Mathf.Deg2Rad);
                float outward = Mathf.Cos(lean), upward = Mathf.Sin(lean);

                Vector3 lastBottom = default, lastTop = default;
                for (int j = 0; j < band.Segments; j++)
                {
                    float heightDraw = ring.HeightPerSegment
                        ? EffectRandom.Range(frame.Seed, channel + SegmentHeightChannel + j, 0f, 1f)
                        : passDraw;
                    float shape;
                    if (band.Motion == RisingBandMotion.Wall)
                    {
                        int wave = (ring.WaveSpeed * age + WaveSegmentDegrees * j) % 360;
                        shape = (WaveBase + WaveSwing * Mathf.Sin(wave * Mathf.Deg2Rad)) * grow;
                    }
                    else
                    {
                        float hump = Mathf.Sin(Mathf.PI * j / (band.Segments - 1));       // 0 nas pontas, 1 no meio
                        shape = band.Motion == RisingBandMotion.Turning ? hump * grow : 1f + BloomSwing * hump * swing;
                    }
                    float height = Mathf.Max(0f, (ring.Height + ring.HeightRandom * heightDraw) * shape);
                    float theta = (start + band.SegmentStepDegrees * j) * Mathf.Deg2Rad;
                    var way = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    var bottom = frame.AnchorNow + way * (radius * ro);
                    var top = bottom + (way * (height * outward) + Vector3.up * (height * upward)) * ro;

                    if (j > 0)
                    {
                        float u0 = (j - 1) / (float)band.Segments, u1 = j / (float)band.Segments;
                        var quad = new EffectWorldQuad
                        {
                            P0 = lastTop, P1 = top, P2 = bottom, P3 = lastBottom,
                            Uv0 = new Vector2(u0, 1f), Uv1 = new Vector2(u1, 1f), Uv2 = new Vector2(u1, 0f), Uv3 = new Vector2(u0, 0f),
                            Color = color,
                        };
                        draw.WorldQuad(batch, quad);
                    }
                    lastBottom = bottom;
                    lastTop = top;
                }
            }
        }

        // Um grupo de Count brilhos a cada EveryTicks, de FirstTick até LastTick; no clarão o brilho troca de textura.
        static void WriteSparkles(in RisingSparkles s, int batch, int channels, in EffectProcedureFrame frame, float ro,
            ref EffectDrawSpan draw)
        {
            int tick = frame.Tick;
            if (tick < s.FirstTick) return;
            int newest = (Mathf.Min(tick, s.LastTick) - s.FirstTick) / s.EveryTicks;
            for (int group = 0; group <= newest; group++)
            {
                int age = tick - s.FirstTick - group * s.EveryTicks;
                int alpha = SparkleAlpha(age);
                if (alpha <= 0) continue;

                var color = new Color(s.Color.r, s.Color.g, s.Color.b, alpha / 255f);
                float angle = SparklePhaseDegrees + SparkleSpinDegrees * (age + 1);
                for (int k = 0; k < s.Count; k++)
                {
                    int channel = channels + (group * s.Count + k) * ChannelsPerSparkle;
                    float x = EffectRandom.Range(frame.Seed, channel, -s.Spread, s.Spread);
                    float z = EffectRandom.Range(frame.Seed, channel + 1, -s.Spread, s.Spread);
                    float size = s.Size + EffectRandom.Range(frame.Seed, channel + 2, 0f, s.SizeRandom);
                    float rise = s.Rise + EffectRandom.Range(frame.Seed, channel + 3, 0f, s.RiseRandom);

                    // Já sobe um passo no primeiro tick.
                    var pivot = frame.AnchorNow + new Vector3(x, rise * (age + 1), z) * ro;
                    bool flash = HasFlashBatch(s) && age > SparkleRiseAge
                                 && (age + FlashStep * k == FlashAge || age + FlashStep * k == FlashAge + 1);
                    float side = size * DiagonalToSide * ro;
                    draw.Billboard(flash ? batch + 1 : batch, pivot, new Vector2(side, side), angle, color);
                }
            }
        }
    }
}
