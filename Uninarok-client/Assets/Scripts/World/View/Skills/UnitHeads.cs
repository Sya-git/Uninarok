using UnityEngine;

namespace Uninarok.World.View
{
    /// <summary>
    /// Onde fica o topo da cabeça de uma unidade (mundo), para a câmera dada: o que a barra de cast e os rótulos de skill usam
    /// para se posicionar. Falso se a unidade não está à vista.
    /// </summary>
    public delegate bool UnitHead(uint id, Camera camera, out Vector3 head);

    public static class UnitHeads
    {
        /// <summary>O topo do sprite em pé da unidade do apresentador, como a marca de alvo (SPEC-0011 FR-16).</summary>
        public static bool Of(WorldPresenter presenter, uint id, Camera camera, out Vector3 head)
        {
            head = default;
            if (presenter == null || camera == null) return false;
            var view = presenter.ViewOf(id);
            if (view == null || !view.gameObject.activeInHierarchy || view.PickRect.height <= 0f) return false;
            head = view.transform.position + camera.transform.up * view.StandingTop;
            return true;
        }

        /// <summary>Acima de tudo: o topo do corpo mais o que a cabeça e os chapéus passam dele (SPEC-0022 FR-9).</summary>
        public static bool Over(WorldPresenter presenter, uint id, Camera camera, out Vector3 head)
        {
            if (!Of(presenter, id, camera, out head)) return false;
            head += camera.transform.up * presenter.ViewOf(id).HeadProtrusion;
            return true;
        }
    }
}
