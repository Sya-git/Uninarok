using System;

namespace Uninarok.UI
{
    // SPEC-0018 FR-3; PLAN-0018 4.4. Pilha de prioridades do Esc.
    public sealed class UiEscapeStack
    {
        // menor roda antes; true consome
        public void Register(int priority, Func<bool> handler)
        {
            throw new NotImplementedException("T1.2");
        }

        public bool Dispatch()
        {
            throw new NotImplementedException("T1.2");
        }
    }
}
