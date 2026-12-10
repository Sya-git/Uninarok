using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>projectile</c> (SPEC-0012 FR-13, plano 4.14, D52, D53): um sprite por tick de lançamento, de onde a outra
    /// ponta estava até onde a âncora estava, um passo por tick. Comportamento da referência (rustnarok, Fire Ball): o voo
    /// segue o grau inteiro anterior ao do rumo (até 2° de desvio) e é horizontal, na altura de <c>OtherBirth</c> mais
    /// <c>RiseCells</c>, qualquer que seja a altura da âncora. Um lote só, o 0, do sprite ou, sem sprite, da textura (a pedra
    /// do Arremessar Pedra, 308, prims/throw.rs: quadrado voltado à câmera que gira por passo e sobe num arco).
    /// </summary>
    internal sealed class ProjectileProcedure : IEffectProcedure
    {
        public bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem)
        {
            lengthSeconds = 0f;
            problem = null;
            var data = asset.Authored;
            if (!(data.Params is ProjectileParams p)) { problem = "has parameters of another procedure"; return false; }
            if (p.LaunchTicks == null || p.LaunchTicks.Length == 0 || p.FlightTicks < 1)
            {
                problem = "has no launch ticks or no flight time";
                return false;
            }
            if (p.Looks == null || p.Looks.Length < p.LaunchTicks.Length) { problem = "has fewer looks than launches"; return false; }
            if (IsTexture(p))
            {
                if (layout.Batch(p.Texture, data.SrcBlend, data.DstBlend, EffectFacing.Camera, p.LaunchTicks.Length) < 0)
                {
                    problem = "cannot draw texture " + p.Texture;
                    return false;
                }
            }
            else if (!layout.HasSpriteAction(p.SpriteName, p.Action)
                || layout.SpriteBatch(p.SpriteName, data.SrcBlend, data.DstBlend, p.LaunchTicks.Length) < 0)
            {
                problem = "cannot draw action " + p.Action + " of sprite '" + p.SpriteName + "'";
                return false;
            }

            int last = 0;
            for (int i = 0; i < p.LaunchTicks.Length; i++) last = Mathf.Max(last, p.LaunchTicks[i]);
            lengthSeconds = (last + p.FlightTicks + 1) * layout.ProcedureTickSeconds;     // o tick da chegada ainda desenha
            return true;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is ProjectileParams p)) return;
            var across = frame.AnchorBirth - frame.OtherBirth;
            across.y = 0f;

            // O rumo da referência: 0 para −z, 90 para +x; o voo usa o grau inteiro anterior (0 abaixo de 1°).
            int whole = (int)Mathf.Repeat(Mathf.Atan2(across.x, -across.z) * Mathf.Rad2Deg, 360f);
            float heading = (whole == 0 ? 0 : whole - 1) * Mathf.Deg2Rad;
            var direction = new Vector3(Mathf.Sin(heading), 0f, -Mathf.Cos(heading));
            float step = across.magnitude / p.FlightTicks;
            float closest = Vector3.Dot(across, direction);          // percurso em que o voo passa mais perto da mira

            var from = frame.OtherBirth;
            from.y += p.RiseCells * EffectUnits.GatCell;
            // O giro na tela é o rumo de bússola (0 = +z) menos o da câmera, no sentido horário.
            float angle = p.TurnToBearing ? frame.View.YawDegrees - Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg : 0f;
            float near = p.NearCells * EffectUnits.GatCell;
            bool texture = IsTexture(p);
            float side = 2f * p.Scale * EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;
            float hop = p.HopCells * EffectUnits.GatCell;

            for (int i = 0; i < p.LaunchTicks.Length; i++)
            {
                int moves = frame.Tick - p.LaunchTicks[i];
                if (moves < 0 || moves > p.FlightTicks) continue;
                float travelled = step * moves;
                // Depois de chegar perto da mira não volta: o teste para no ponto de maior aproximação.
                if (near > 0f && moves > 0 && (across - direction * Mathf.Min(travelled, closest)).sqrMagnitude <= near * near)
                    continue;
                var at = from + direction * travelled;
                if (hop != 0f) at.y += hop * Mathf.Sin(Mathf.PI * moves / p.FlightTicks);     // throw.rs: hop × sen(180° × t)
                float turn = angle + p.SpinPerTick * (moves + 1);                              // throw.rs: o primeiro passo já gira
                if (texture) draw.Billboard(0, at, new Vector2(side, side), turn, p.Looks[i]);
                else draw.Sprite(0, p.Action, moves, at, p.Scale, turn, p.Looks[i]);
            }
        }

        /// <summary>Sem <c>SpriteName</c>, um quadrado de textura (a pedra do Arremessar Pedra, 308).</summary>
        static bool IsTexture(ProjectileParams p) => string.IsNullOrEmpty(p.SpriteName);

        public int HitTick(EffectAsset asset, int hit, uint seed) => -1;

        public bool UsesHits => false;
    }
}
