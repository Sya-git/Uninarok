using UnityEngine;

namespace Uninarok.UI
{
    // SPEC-0018 FR-2; PLAN-0018 4.2. Guarda a posição, em unidades de painel, de janelas e blocos.
    public interface IWindowPositionStore
    {
        bool TryLoad(string id, out Vector2 position);
        void Save(string id, Vector2 position);
    }
}
