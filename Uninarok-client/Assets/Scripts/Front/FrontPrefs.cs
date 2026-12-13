using UnityEngine;

namespace Uninarok.Front
{
    // SPEC-0023 FR-2, FR-3; PLAN-0023 4.8. Preferências em PlayerPrefs. A senha nunca é gravada.
    public static class FrontPrefs
    {
        const string SaveIdKey = "Uninarok.Login.SaveId";
        const string UserKey = "Uninarok.Login.User";

        internal static bool SaveId => PlayerPrefs.GetInt(SaveIdKey, 0) != 0;

        // Vazio quando não há usuário salvo.
        internal static string User => PlayerPrefs.GetString(UserKey, string.Empty);

        // Chamado ao conectar: marcado, grava só o usuário; desmarcado, apaga a chave do usuário.
        internal static void SaveLogin(bool saveId, string user)
        {
            PlayerPrefs.SetInt(SaveIdKey, saveId ? 1 : 0);
            if (saveId) PlayerPrefs.SetString(UserKey, user);
            else PlayerPrefs.DeleteKey(UserKey);
            PlayerPrefs.Save();
        }
    }
}
