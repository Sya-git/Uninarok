using UnityEngine;

namespace Uninarok.World.View
{
    /// <summary>
    /// O alvo sob o ponteiro (SPEC-0021 FR-3, FR-4, FR-5, FR-15; PLAN-0021 4.3): mede cada unidade e item na tela e deixa a
    /// ordem com o <see cref="TargetRules"/>. Não aloca.
    /// </summary>
    public sealed class UnitPicker
    {
        /// <summary>
        /// O melhor alvo sob <paramref name="pointer"/> (pixels de tela). Acerta o retângulo do desenho, expandido em volta do
        /// centro até <paramref name="unitMinPx"/> ou <paramref name="itemMinPx"/>; sem desenho, a área mínima na posição da
        /// unidade. Monstro e item também são acertados pela célula (<paramref name="cellX"/>, <paramref name="cellY"/>; -1:
        /// nenhuma). False quando não há alvo.
        /// </summary>
        public bool TryPick(WorldPresenter p, WorldModel model, Camera camera, Vector2 pointer, int cellX, int cellY, AimMode mode,
            float unitMinPx, float itemMinPx, out TargetCandidate best)
        {
            best = default;
            if (p == null || model == null || camera == null) return false;
            var view = camera.transform;
            var right = view.right;
            var up = view.up;
            var forward = view.forward;
            var eye = view.position;

            int limit = Mathf.Min(p.SlotLimit, model.SlotLimit);
            for (int slot = 0; slot < limit; slot++)
            {
                if (!model.IsUsed(slot)) continue;
                ref readonly var e = ref model[slot];
                var kind = TargetRules.KindOf(e, model.OwnId, !e.IsItem && EntityLookMapping.IsInvisible(e.Look));
                if (TargetRules.Rank(kind, mode) < 0) continue;

                Vector3 origin;
                Rect drawing;
                if (e.IsItem)
                {
                    var item = p.ItemAt(slot);
                    if (ReferenceEquals(item, null) || item == null) continue;
                    origin = item.transform.position + Vector3.up * item.Height;
                    drawing = item.PickRect;
                }
                else
                {
                    var unit = p.UnitAt(slot);
                    if (ReferenceEquals(unit, null) || unit == null || !unit.gameObject.activeInHierarchy) continue;
                    origin = unit.transform.position;
                    drawing = unit.PickRect;
                }

                float depth = Vector3.Dot(origin - eye, forward);
                if (depth <= 0f) continue; // atrás da câmera

                var hit = TargetHit.None;
                if (HitsDrawing(camera, pointer, origin, right, up, drawing, e.IsItem ? itemMinPx : unitMinPx)) hit = TargetHit.Drawing;
                else if (kind == TargetKind.Monster && Mathf.RoundToInt(e.PosX) == cellX && Mathf.RoundToInt(e.PosY) == cellY) hit = TargetHit.Cell;
                else if (kind == TargetKind.Item && e.CellX == cellX && e.CellY == cellY) hit = TargetHit.Cell;
                if (hit == TargetHit.None) continue;

                var candidate = new TargetCandidate(e.Id, kind, hit, depth);
                if (TargetRules.Better(candidate, best, mode)) best = candidate;
            }
            return best.Id != 0;
        }

        // O retângulo está no plano do pivô, de frente para a câmera: os dois cantos opostos bastam para projetá-lo.
        static bool HitsDrawing(Camera camera, Vector2 pointer, Vector3 origin, Vector3 right, Vector3 up, Rect drawing, float minPx)
        {
            Vector2 centre, size = Vector2.zero;
            if (drawing.width > 0f && drawing.height > 0f)
            {
                Vector2 min = camera.WorldToScreenPoint(origin + right * drawing.xMin + up * drawing.yMin);
                Vector2 max = camera.WorldToScreenPoint(origin + right * drawing.xMax + up * drawing.yMax);
                centre = (min + max) * 0.5f;
                size = max - min;
            }
            else centre = camera.WorldToScreenPoint(origin);
            return Mathf.Abs(pointer.x - centre.x) <= Mathf.Max(size.x, minPx) * 0.5f
                && Mathf.Abs(pointer.y - centre.y) <= Mathf.Max(size.y, minPx) * 0.5f;
        }
    }
}
