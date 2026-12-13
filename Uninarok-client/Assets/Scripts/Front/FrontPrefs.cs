using UnityEngine;

namespace Uninarok.Front
{
    // SPEC-0023 FR-2, FR-3; PLAN-0023 4.8. Preferências em PlayerPrefs. A senha nunca é gravada.
    public static class FrontPrefs
    {
        const string SaveIdKey = "Uninarok.Login.SaveId";
        const string UserKey = "Uninarok.Login.User";
        const string LastCharacterKey = "Uninarok.Front.LastCharacter.";   // mais o id da conta

        internal static bool SaveId => PlayerPrefs.GetInt(SaveIdKey, 0) != 0;

        // Vazio quando não há usuário salvo.
        internal static string User => PlayerPrefs.GetString(UserKey, string.Empty);

        // CharId do último personagem escolhido nesta conta; 0 quando não há.
        internal static int LastCharacter(uint accountId) => PlayerPrefs.GetInt(LastCharacterKey + accountId, 0);

        internal static void SaveLastCharacter(uint accountId, int charId)
        {
            PlayerPrefs.SetInt(LastCharacterKey + accountId, charId);
            PlayerPrefs.Save();
        }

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
