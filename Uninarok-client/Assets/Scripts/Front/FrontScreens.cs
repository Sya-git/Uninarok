using System;
using Uninarok.Networking.Flow;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1, FR-18; PLAN-0023 2 e 4.8. Tela visível a partir do estado do fluxo. Implementação na T3.3.
    public enum FrontScreen : byte { Login, ServerList, Characters, Loading, None }

    public static class FrontScreens
    {
        public static FrontScreen For(FlowState state, bool mapReady) => throw new NotImplementedException();
    }
}
