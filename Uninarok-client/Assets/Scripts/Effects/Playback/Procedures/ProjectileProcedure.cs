using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Família <c>projectile</c> (SPEC-0012 FR-13, plano 4.14, D52, D53): um sprite por tick de lançamento, de onde a outra
    /// ponta estava até onde a âncora estava, um passo por tick. Comportamento da referência (rustnarok, Fire Ball): o voo
    /// segue o grau inteiro anterior ao do rumo (até 2° de desvio) e é horizontal, na altura de <c>OtherBirth</c> mais
    /// <c>RiseCells</c>, qualquer que seja a altura da âncora. Um lote só, o 0, do sprite ou, sem sprite, da textura (a pedra
    /// do Arremessar Pedra, 308, prims/throw.rs: quadrado voltado à câmera que gira por passo e sobe num arco).
    /// <para>Revisão 2026-12-10 (D59, D60): com <c>HitOnArrival</c> todo golpe chega com o último lançamento. Com
    /// <c>AroundCells</c> (as flechas da Chuva de Flechas, rustnarok arrows.rs) há um voo por ponto, todos no tick de
    /// <c>LaunchTicks[0]</c>: à âncora (se <c>AimAnchor</c>) e ao centro de cada célula em volta, em linha reta de
    /// <c>RiseCells</c> acima da outra ponta a <c>PointRiseCells</c> acima do ponto. <c>WaitTicks</c> atrasa todo voo e
    /// <c>ActionByDirection</c> escolhe a ação pela direção do voo vista pela câmera, com a regra das unidades.</para>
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
            int objects = Objects(p);
            if (p.Looks == null || p.Looks.Length < (HasPoints(p) ? 1 : objects)) { problem = "has fewer looks than launches"; return false; }
            if (objects < 1) { problem = "has no point to fly to"; return false; }
            if (IsTexture(p))
            {
                if (layout.Batch(p.Texture, data.SrcBlend, data.DstBlend, EffectFacing.Camera, objects) < 0)
                {
                    problem = "cannot draw texture " + p.Texture;
                    return false;
                }
            }
            else if (!layout.HasSpriteAction(p.SpriteName, p.Action)
                || layout.SpriteBatch(p.SpriteName, data.SrcBlend, data.DstBlend, objects) < 0)
            {
                problem = "cannot draw action " + p.Action + " of sprite '" + p.SpriteName + "'";
                return false;
            }

            lengthSeconds = (ArrivalTick(p) + 1) * layout.ProcedureTickSeconds;     // o tick da chegada ainda desenha
            return true;
        }

        /// <summary>Com <c>AroundCells</c>, um objeto por ponto; sem, um por lançamento.</summary>
        static bool HasPoints(ProjectileParams p) => p.AroundCells != null && p.AroundCells.Length > 0;

        static int Objects(ProjectileParams p) => HasPoints(p) ? p.AroundCells.Length + (p.AimAnchor ? 1 : 0) : p.LaunchTicks.Length;

        /// <summary>O tick de chegada do último lançamento, espera incluída.</summary>
        static int ArrivalTick(ProjectileParams p)
        {
            int last = 0;
            if (HasPoints(p)) last = p.LaunchTicks[0];
            else for (int i = 0; i < p.LaunchTicks.Length; i++) last = Mathf.Max(last, p.LaunchTicks[i]);
            return last + Mathf.Max(0, p.WaitTicks) + p.FlightTicks;
        }

        public void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw)
        {
            if (!(frame.Params is ProjectileParams p)) return;
            if (HasPoints(p)) { WritePoints(frame, p, ref draw); return; }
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

            int action = p.ActionByDirection ? p.Action + ShownDirection(direction, frame.View.YawDegrees) : p.Action;
            for (int i = 0; i < p.LaunchTicks.Length; i++)
            {
                int moves = frame.Tick - p.LaunchTicks[i] - Mathf.Max(0, p.WaitTicks);
                if (moves < 0 || moves > p.FlightTicks) continue;
                float travelled = step * moves;
                // Depois de chegar perto da mira não volta: o teste para no ponto de maior aproximação.
                if (near > 0f && moves > 0 && (across - direction * Mathf.Min(travelled, closest)).sqrMagnitude <= near * near)
                    continue;
                var at = from + direction * travelled;
                if (hop != 0f) at.y += hop * Mathf.Sin(Mathf.PI * moves / p.FlightTicks);     // throw.rs: hop × sen(180° × t)
                float turn = angle + p.SpinPerTick * (moves + 1);                              // throw.rs: o primeiro passo já gira
                if (texture) draw.Billboard(0, at, new Vector2(side, side), turn, p.Looks[i]);
                else draw.Sprite(0, action, moves, at, p.Scale, turn, p.Looks[i]);
            }
        }

        // Um voo reto por ponto, todos no tick de LaunchTicks[0] (rustnarok arrows.rs): da outra ponta, RiseCells acima, ao
        // ponto, PointRiseCells acima; a âncora primeiro (se AimAnchor), depois o centro de cada célula em volta, na ordem.
        static void WritePoints(in EffectProcedureFrame frame, ProjectileParams p, ref EffectDrawSpan draw)
        {
            int moves = frame.Tick - p.LaunchTicks[0] - Mathf.Max(0, p.WaitTicks);
            if (moves < 0 || moves > p.FlightTicks) return;
            float share = (float)moves / p.FlightTicks;
            var from = frame.OtherBirth;
            from.y += p.RiseCells * EffectUnits.GatCell;
            float rise = p.PointRiseCells * EffectUnits.GatCell;
            bool texture = IsTexture(p);
            float side = 2f * p.Scale * EffectUnits.GatCell / frame.Settings.RoUnitsPerCell;
            float hop = p.HopCells * EffectUnits.GatCell * Mathf.Sin(Mathf.PI * share);
            int count = Objects(p);
            for (int i = 0; i < count; i++)
            {
                var to = frame.AnchorBirth;
                int cell = p.AimAnchor ? i - 1 : i;
                if (cell >= 0) to += new Vector3(p.AroundCells[cell].x, 0f, p.AroundCells[cell].y) * EffectUnits.GatCell;
                to.y += rise;
                var way = to - from;
                var at = from + way * share;
                at.y += hop;
                float angle = p.TurnToBearing ? frame.View.YawDegrees - Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg : 0f;
                float turn = angle + p.SpinPerTick * (moves + 1);
                var look = p.Looks[Mathf.Min(i, p.Looks.Length - 1)];
                if (texture) draw.Billboard(0, at, new Vector2(side, side), turn, look);
                else
                {
                    int action = p.ActionByDirection ? p.Action + ShownDirection(way, frame.View.YawDegrees) : p.Action;
                    draw.Sprite(0, action, moves, at, p.Scale, turn, look);
                }
            }
        }

        /// <summary>
        /// A direção da ação de um voo pelo chão, como a câmera a vê: a regra das unidades (Uninarok.Units.UnitFacing), 0 de
        /// frente, depois no sentido horário. O rumo de bússola (0 = +z, 90 = +x) vale ⌊rumo/45 + ½⌋ setores; a câmera, o setor
        /// do seu yaw com bordas a 22,5°.
        /// </summary>
        static int ShownDirection(Vector3 way, float yawDegrees)
        {
            if (way.x == 0f && way.z == 0f) return 0;
            float bearing = Mathf.Repeat(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 360f);
            int heading = Mathf.FloorToInt(bearing / 45f + 0.5f);
            int camera = Mathf.FloorToInt((yawDegrees + 22.5f) / 45f);
            return (4 + heading - camera) & 7;
        }

        /// <summary>Sem <c>SpriteName</c>, um quadrado de textura (a pedra do Arremessar Pedra, 308).</summary>
        static bool IsTexture(ProjectileParams p) => string.IsNullOrEmpty(p.SpriteName);

        /// <summary>Com <c>HitOnArrival</c>, todo golpe chega com o último lançamento (D59); sem, a família não tem golpes.</summary>
        public int HitTick(EffectAsset asset, int hit, uint seed)
        {
            var p = asset != null && asset.Authored != null ? asset.Authored.Params as ProjectileParams : null;
            if (p == null || !p.HitOnArrival || hit < 0 || p.LaunchTicks == null || p.LaunchTicks.Length == 0) return -1;
            return ArrivalTick(p);
        }

        public bool UsesHitsOf(EffectAsset asset) =>
            asset != null && asset.Authored != null && asset.Authored.Params is ProjectileParams p && p.HitOnArrival;
    }
}
