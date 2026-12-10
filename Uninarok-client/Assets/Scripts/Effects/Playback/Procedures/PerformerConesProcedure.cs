using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>performer_cones</c> (SPEC-0014 FR-10; PLAN-0014 4.9, contrato do PLAN-0012 4.14): cones de bolhas abertos
    /// para cima em volta da âncora de agora, que giram, pulsam no raio e ondulam no topo. Comportamento da referência
    /// (rustnarok, src/fx/prims/songs.rs, <c>Cone</c>), puro no tick. Cada tick usa uma das texturas da sequência e desenha
    /// os cones duas vezes: brancos, com o blend do asset, e depois somados na cor do efeito.
    /// Lotes: um por textura na camada branca e, depois, um por textura na camada somada.
    /// </summary>
    internal sealed class PerformerConesProcedure : IEffectProcedure
    {
        // Formas e ritmos fixos da referência. Alphas em 0..255.
        const int Segments = 21;                          // pontos de uma volta: 20 quads de 18°
        const float SegmentDegrees = 18f;
        const float TurnPerTick = 3f;
        const float RadiusSwing = 1f;                     // o raio pulsa com o seno do giro
        const float HeightSwing = 0.3f;                   // fração da altura que ondula
        const int AlphaRise = 3, AlphaRiseAge = 30, AlphaHeld = 87, AlphaFall = 2;
        const byte GlowDstBlend = 2;                      // a camada na cor soma

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is PerformerConesParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.LifeTicks < 1 || p.TextureCount < 1 || p.Cones == null || p.Cones.Length == 0)
            {
                problem = "has no life, textures or cones";
                return false;
            }

            int quads = (int)System.Math.Min((long)p.Cones.Length * (Segments - 1), int.MaxValue);
            for (int layer = 0; layer < 2; layer++)
            {
                byte dst = layer == 0 ? data.DstBlend : GlowDstBlend;
                for (int i = 0; i < p.TextureCount; i++)
                    if (layout.Batch(p.FirstTexture + i, data.SrcBlend, dst, EffectFacing.Ground, quads) < 0)
                    {
                        problem = "draws too many cones";
                        return false;
                    }
            }

            lengthSeconds = p.LifeTicks * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is PerformerConesParams p)) return;
            if (frame.Tick < 0 || frame.Tick >= p.LifeTicks) return;
            int age = frame.Tick + 1;                     // a referência já deu um passo no primeiro tick

            int alpha = age < AlphaRiseAge
                ? AlphaRise * age
                : Mathf.Max(0, AlphaHeld - AlphaFall * Mathf.Max(0, age - p.FadeAge));
            if (alpha <= 0) return;

            int picture = age % p.TextureCount;           // o primeiro tick mostra a segunda textura
            float ro = EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;
            int glow = Mathf.Min((int)(p.Strength * alpha), 255);

            WriteCones(p, age, picture, frame.AnchorNow, ro, new Color(1f, 1f, 1f, alpha / 255f), ref draw);
            WriteCones(p, age, p.TextureCount + picture, frame.AnchorNow, ro,
                new Color(p.Color.r, p.Color.g, p.Color.b, glow / 255f), ref draw);
        }

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHitsOf(EffectAsset asset) => false;

        // Cada cone é uma volta de quads com a base no chão; o topo se deita para fora e ondula ao longo da volta.
        static void WriteCones(PerformerConesParams p, int age, int batch, in Vector3 feet, float ro, in Color color,
            ref EffectDrawSpan draw)
        {
            for (int k = 0; k < p.Cones.Length; k++)
            {
                var cone = p.Cones[k];
                float turn = (cone.StartDegrees + TurnPerTick * age) % 360f;
                float radius = p.Radius + RadiusSwing * Mathf.Sin(turn * Mathf.Deg2Rad);
                float lean = cone.LeanDegrees * Mathf.Deg2Rad;
                float outward = Mathf.Cos(lean), upward = Mathf.Sin(lean);
                float wave = Mathf.Sin((cone.WaveSpeed * age + cone.WavePhaseDegrees) % 360f * Mathf.Deg2Rad);

                Vector3 lastBottom = default, lastTop = default;
                for (int j = 0; j < Segments; j++)
                {
                    float hump = Mathf.Sin(Mathf.PI * j / (Segments - 1));      // 0 nas pontas, 1 no meio
                    float height = p.Height * (1f + HeightSwing * hump * wave);
                    float theta = (turn + SegmentDegrees * j) * Mathf.Deg2Rad;
                    var way = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    var bottom = feet + way * (radius * ro);
                    var top = bottom + (way * (height * outward) + Vector3.up * (height * upward)) * ro;

                    if (j > 0)
                    {
                        float u0 = (j - 1) / (float)Segments, u1 = j / (float)Segments;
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
    }
}
