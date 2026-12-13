using System;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1; PLAN-0023 4.8. Tela de login. Implementação na T3.7.
    internal sealed class LoginView
    {
        internal static class LoginValidation
        {
            // Usuário e senha com 4 a 23 caracteres; fora disso a tela avisa e não envia.
            internal static bool IsValid(string user, string password) => throw new NotImplementedException();
        }
    }
}
