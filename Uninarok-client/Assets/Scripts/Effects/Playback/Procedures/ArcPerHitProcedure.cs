using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>arc_per_hit</c> (SPEC-0012 FR-13, plano 4.14, D58): um sprite por golpe, de onde a outra ponta estava até
    /// onde a âncora estava; recua e depois acelera, abre em leque ao redor da linha até o alvo e deixa um rastro das
    /// posições anteriores. Comportamento das referências (roBrowserLegacy e rustnarok, Soul Strike), em forma fechada sobre o
    /// tick. Com mais golpes que <c>MaxObjects</c> nada é desenhado. Um lote só, o 0, do sprite.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // tabela imutável: nada a limpar
    internal sealed class ArcPerHitProcedure : IEffectProcedure
    {
        // Passo do leque, em graus, por número de golpes, de 1 a 7 (D58).
        static readonly float[] Steps = { 1f, 180f, 90f, 60f, 45f, 30f, 25f };
        const float Base = -90f;                          // com mais de um golpe; com um só, 0

        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is ArcPerHitParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.MaxObjects < 1 || p.MaxObjects > Steps.Length || p.FlightTicks < 1 || p.TrailCount < 1)
            {
                problem = "needs 1 to " + Steps.Length + " objects, a flight time and a trail count";
                return false;
            }

            int objects = Mathf.Clamp(hits, 1, p.MaxObjects);
            if (!layout.HasSpriteAction(p.SpriteName, p.Action)
                || layout.SpriteBatch(p.SpriteName, data.SrcBlend, data.DstBlend, objects * p.TrailCount) < 0)
            {
                problem = "cannot draw action " + p.Action + " of sprite '" + p.SpriteName + "'";
                return false;
            }

            lengthSeconds = (BornAt(p, objects - 1) + p.FlightTicks) * layout.ProcedureTickSeconds;
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is ArcPerHitParams p) || frame.Hits > p.MaxObjects) return;
            int hits = Mathf.Max(1, frame.Hits);
            float ro = EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;

            var across = frame.AnchorBirth - frame.OtherBirth;
            float drop = across.y;
            across.y = 0f;
            float distance = across.magnitude;
            var heading = Vector3.forward;                // pontas no mesmo lugar: rumo +z, sem desnível
            if (distance > 1e-4f) heading = across / distance;
            else drop = 0f;
            var right = new Vector3(heading.z, 0f, -heading.x);
            float distanceRo = distance / ro;

            for (int hit = 0; hit < hits; hit++)
            {
                int n = frame.Tick - BornAt(p, hit) + 1;
                if (n < 1 || n > p.FlightTicks) continue;

                float angle = ((hit + 1) * Steps[hits - 1] + (hits == 1 ? 0f : Base)) * Mathf.Deg2Rad;
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);

                // O passo 0 é o objeto; os demais mostram onde ele estava, cada vez mais fracos e menores.
                for (int i = 0; i < p.TrailCount && n - i >= 1; i++)
                {
                    int m = n - i;
                    float along = m * distanceRo / p.FlightTicks
                                  - (p.BackRo * m - 2f * p.BackRo / p.FlightTicks * (m * (m + 1) * 0.5f));
                    float away = p.BowRo * m - 2f * p.BowRo / p.FlightTicks * (m * (m - 1) * 0.5f);
                    float height = (p.RiseRo - away * cos) * ro;
                    if (distance > 1e-4f) height += drop * (along / distanceRo);

                    var place = frame.OtherBirth + heading * (along * ro) + right * (away * sin * ro);
                    place.y += height;
                    var color = p.Color;
                    color.a *= 1f - i / (float)p.TrailCount;
                    draw.Sprite(0, p.Action, n - 1, place, p.Scale * (1f - i / (2f * p.TrailCount)), 0f, color);
                }
            }
        }

        public int HitTick(EffectAsset asset, int hit, uint seed)
        {
            if (!(asset.Authored.Params is ArcPerHitParams p) || hit < 0 || hit >= p.MaxObjects) return -1;
            return BornAt(p, hit) + p.FlightTicks;
        }

        public bool UsesHitsOf(EffectAsset asset) => true;

        static int BornAt(ArcPerHitParams p, int hit) => p.FirstTick + p.EveryTicks * hit;
    }
}
