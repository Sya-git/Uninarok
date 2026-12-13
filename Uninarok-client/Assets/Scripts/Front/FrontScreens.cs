using Uninarok.Networking.Flow;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1, FR-18; PLAN-0023 2 e 4.8. Tela visível a partir do estado do fluxo.
    public enum FrontScreen : byte { Login, ServerList, Characters, Loading, None }

    public static class FrontScreens
    {
        public static FrontScreen For(FlowState state, bool mapReady)
        {
            switch (state)
            {
                case FlowState.ServerSelection:
                case FlowState.ConnectingToChar:
                    return FrontScreen.ServerList;
                case FlowState.CharSelection:
                case FlowState.CreatingCharacter:
                case FlowState.SelectingCharacter:
                    return FrontScreen.Characters;
                case FlowState.ConnectingToMap:
                case FlowState.LoadingMap:
                    return FrontScreen.Loading;
                case FlowState.InGame:
                    // Em jogo, o loading só sai quando o mapa está pronto.
                    return mapReady ? FrontScreen.None : FrontScreen.Loading;
                default:
                    // Idle, LoggingIn, Failed e Disconnected.
                    return FrontScreen.Login;
            }
        }
    }
}
