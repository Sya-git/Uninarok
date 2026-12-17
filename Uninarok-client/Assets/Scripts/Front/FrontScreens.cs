using Uninarok.Networking.Flow;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1, FR-18; PLAN-0023 2 e 4.8. Tela visível a partir do estado do fluxo.
    public enum FrontScreen : byte { Login, ServerList, Characters, Loading, None }

    public static class FrontScreens
    {
        // SPEC-0024 FR-3: ao voltar à seleção de personagens, ConnectingToChar mostra o carregamento
        // (a lista de servidores piscaria).
        public static FrontScreen For(FlowState state, bool mapReady, bool returning = false)
        {
            switch (state)
            {
                case FlowState.ConnectingToChar:
                    return returning ? FrontScreen.Loading : FrontScreen.ServerList;
                case FlowState.ServerSelection:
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
