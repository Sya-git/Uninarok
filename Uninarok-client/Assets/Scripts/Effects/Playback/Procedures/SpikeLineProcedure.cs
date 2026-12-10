using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>spike_line</c> (SPEC-0014 FR-10; PLAN-0014 4.9, contrato do PLAN-0012 4.14): espinhos, pirâmides abertas de
    /// quatro faces, que sobem do chão pelo próprio eixo e somem. Em linha, um por tick, de onde a outra ponta estava até
    /// onde a âncora estava; ou todos de uma vez em volta da âncora (<c>ClusterCount</c>). Comportamento da referência
    /// (rustnarok, src/fx/prims/stone.rs, <c>frost_line</c> e <c>frost_hit</c>), puro no tick. A linha anda na altura da
    /// outra ponta e segue o grau inteiro anterior ao do rumo; acaba no espinho perto da âncora ou, se o desvio a fizer
    /// passar ao lado, no que chega à altura dela. Um lote só, o 0.
    /// </summary>
    internal sealed class SpikeLineProcedure : IEffectProcedure
    {
        const int Faces = 4;
        const float FaceU = 0.2f;                         // a textura atravessa as faces um quinto por vez
        const int DrawsPerSpike = 6;                      // canais de sorteio: giro, afastamento, base, altura, rumo, inclinação

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is SpikeLineParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.LengthTicks < 1 || p.LifeTicks < 1 || p.FadeTicks < 1) { problem = "has no length, life or fade"; return false; }
            if (p.ClusterCount <= 0 && p.StepRo <= 0f) { problem = "has neither a cluster nor a line step"; return false; }

            int alive = p.ClusterCount > 0 ? p.ClusterCount : Mathf.Min(p.LifeTicks, p.LengthTicks);     // um por tick na linha
            int quads = (int)System.Math.Min((long)alive * Faces, int.MaxValue);
            if (layout.Batch(p.Texture, data.SrcBlend, data.DstBlend, EffectFacing.Ground, quads) < 0)
            {
                problem = "draws too many spikes";
                return false;
            }

            lengthSeconds = p.LengthTicks * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is SpikeLineParams p)) return;
            int tick = frame.Tick;
            if (tick < 0 || tick >= p.LengthTicks) return;
            float ro = EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;

            if (p.ClusterCount > 0)
            {
                for (int i = 0; i < p.ClusterCount; i++)
                    WriteSpike(p, frame.Seed, i, tick + 1, frame.AnchorBirth, ro, ref draw);
                return;
            }

            var across = frame.AnchorBirth - frame.OtherBirth;
            across.y = 0f;
            // O rumo da referência: 0 para −z, 90 para +x; a linha usa o grau inteiro anterior (0 abaixo de 1°).
            int whole = (int)Mathf.Repeat(Mathf.Atan2(across.x, -across.z) * Mathf.Rad2Deg, 360f);
            float heading = (whole == 0 ? 0 : whole - 1) * Mathf.Deg2Rad;
            var way = new Vector3(Mathf.Sin(heading), 0f, -Mathf.Cos(heading));
            float closest = Vector3.Dot(across, way);         // percurso em que a linha passa mais perto da âncora
            float reach = p.ReachRo * ro;

            // Do primeiro espinho ao deste tick: o fim da linha depende das posições, e os já mortos não são escritos.
            for (int i = 0; i <= tick; i++)
            {
                float travelled = (p.FirstRo + p.StepRo * i) * ro;
                if (tick - i < p.LifeTicks)
                    WriteSpike(p, frame.Seed, i, tick - i + 1, frame.OtherBirth + way * travelled, ro, ref draw);
                if (travelled >= closest || (across - way * travelled).sqrMagnitude <= reach * reach) break;
            }
        }

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHitsOf(EffectAsset asset) => false;

        // `age` conta os passos da referência: 1 no tick em que o espinho nasce.
        static void WriteSpike(SpikeLineParams p, uint seed, int index, int age, in Vector3 at, float ro, ref EffectDrawSpan draw)
        {
            int faded = Mathf.Max(0, age - (p.LifeTicks - p.FadeTicks));
            float alpha = p.Alpha * (1f - faded / (float)p.FadeTicks) / 255f;
            if (alpha <= 0f) return;

            int moved = Mathf.Min(age, p.StopAge + 1);
            float rise = p.SpeedRo * moved + p.SpeedChangeRo * moved * (moved + 1) * 0.5f;

            int channel = index * DrawsPerSpike;
            float turn = EffectRandom.Range(seed, channel, 0f, 360f) * Mathf.Deg2Rad;
            float around = EffectRandom.Range(seed, channel + 1, p.AroundRo.Min, p.AroundRo.Max);
            float half = EffectRandom.Range(seed, channel + 2, p.HalfRo.Min, p.HalfRo.Max);
            float height = EffectRandom.Range(seed, channel + 3, p.HeightRo.Min, p.HeightRo.Max);
            float yaw = EffectRandom.Range(seed, channel + 4, 0f, 360f) * Mathf.Deg2Rad;
            float pitch = EffectRandom.Range(seed, channel + 5, p.PitchDegrees.Min, p.PitchDegrees.Max) * Mathf.Deg2Rad;

            // Os eixos da referência: dois através da base e o do comprimento (inclinação 90: em pé).
            float sy = Mathf.Sin(yaw), cy = Mathf.Cos(yaw), sp = Mathf.Sin(pitch), cp = Mathf.Cos(pitch);
            var wide = new Vector3(cy, 0f, -sy) * (half * ro);
            var deep = new Vector3(sp * sy, -cp, sp * cy) * (half * ro);
            var up = new Vector3(cp * sy, sp, cp * cy) * ro;

            var foot = at + new Vector3(Mathf.Sin(turn) * around, -p.DepthRo, -Mathf.Cos(turn) * around) * ro + up * rise;
            var apex = foot + up * height;
            var color = new Color(1f, 1f, 1f, alpha);

            Vector3 c0 = foot - wide - deep, c1 = foot + wide - deep, c2 = foot - wide + deep, c3 = foot + wide + deep;
            WriteFace(0, apex, c0, c1, color, ref draw);
            WriteFace(1, apex, c0, c2, color, ref draw);
            WriteFace(2, apex, c2, c3, color, ref draw);
            WriteFace(3, apex, c3, c1, color, ref draw);
        }

        // Um triângulo é um quad com os dois primeiros cantos no ápice.
        static void WriteFace(int face, in Vector3 apex, in Vector3 from, in Vector3 to, in Color color, ref EffectDrawSpan draw)
        {
            float u = face * FaceU;
            var quad = new EffectWorldQuad
            {
                P0 = apex, P1 = apex, P2 = to, P3 = from,
                Uv0 = new Vector2(u, 1f), Uv1 = new Vector2(u, 1f), Uv2 = new Vector2(u + FaceU, 0f), Uv3 = new Vector2(u, 0f),
                Color = color,
            };
            draw.WorldQuad(0, quad);
        }
    }
}
