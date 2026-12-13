using System;
using Uninarok.ClientData;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;

namespace Uninarok.Front
{
    // SPEC-0023 FR-4, FR-18; PLAN-0023 4.8. Textos dos avisos. Implementação na T3.3.
    public static class FrontMessages
    {
        public static string ForFailure(FlowFailure failure, ClientMessageTable table) =>
            throw new NotImplementedException();

        public static string ForCreation(byte code, ClientMessageTable table) => throw new NotImplementedException();

        public static string ForDelete(CharacterRequest request, int result, ClientMessageTable table) =>
            throw new NotImplementedException();

        public static string ForPin(PinError error, ClientMessageTable table) => throw new NotImplementedException();
    }
}
