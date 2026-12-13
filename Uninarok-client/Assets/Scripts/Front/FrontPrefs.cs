using System;

namespace Uninarok.Front
{
    // SPEC-0023 FR-2, FR-3; PLAN-0023 4.8. Preferências em PlayerPrefs: Uninarok.Login.SaveId e
    // Uninarok.Login.User. Implementação na T3.3.
    public static class FrontPrefs
    {
        internal static bool SaveId => throw new NotImplementedException();

        // Vazio quando não há usuário salvo.
        internal static string User => throw new NotImplementedException();

        // Chamado ao conectar: marcado, grava só o usuário; desmarcado, apaga a chave do usuário.
        internal static void SaveLogin(bool saveId, string user) => throw new NotImplementedException();
    }
}
