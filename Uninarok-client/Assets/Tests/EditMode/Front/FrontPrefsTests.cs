using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Front.Tests
{
    // SPEC-0023 FR-2, FR-3; PLAN-0023 4.8. Usa o PlayerPrefs real: os valores do desenvolvedor são repostos ao final.
    public class FrontPrefsTests
    {
        const string SaveIdKey = "Uninarok.Login.SaveId";
        const string UserKey = "Uninarok.Login.User";

        bool _hadSaveId;
        bool _hadUser;
        int _previousSaveId;
        string _previousUser;

        [SetUp]
        public void SetUp()
        {
            _hadSaveId = PlayerPrefs.HasKey(SaveIdKey);
            _hadUser = PlayerPrefs.HasKey(UserKey);
            _previousSaveId = PlayerPrefs.GetInt(SaveIdKey);
            _previousUser = PlayerPrefs.GetString(UserKey);
            PlayerPrefs.DeleteKey(SaveIdKey);
            PlayerPrefs.DeleteKey(UserKey);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(SaveIdKey);
            PlayerPrefs.DeleteKey(UserKey);
            if (_hadSaveId) PlayerPrefs.SetInt(SaveIdKey, _previousSaveId);
            if (_hadUser) PlayerPrefs.SetString(UserKey, _previousUser);
        }

        [Test, Ignore("pending T3.3")]
        public void NothingSaved_IsUncheckedWithEmptyUser()
        {
            Assert.IsFalse(FrontPrefs.SaveId);
            Assert.AreEqual(string.Empty, FrontPrefs.User);
        }

        [Test, Ignore("pending T3.3")]
        public void SaveLogin_Checked_RemembersUser()
        {
            FrontPrefs.SaveLogin(true, "jogador");

            Assert.IsTrue(FrontPrefs.SaveId);
            Assert.AreEqual("jogador", FrontPrefs.User);
            Assert.IsTrue(PlayerPrefs.HasKey(SaveIdKey));
            Assert.AreEqual("jogador", PlayerPrefs.GetString(UserKey));
        }

        [Test, Ignore("pending T3.3")]
        public void SaveLogin_Unchecked_DeletesUserKey()
        {
            FrontPrefs.SaveLogin(true, "jogador");

            FrontPrefs.SaveLogin(false, "jogador");

            Assert.IsFalse(FrontPrefs.SaveId);
            Assert.AreEqual(string.Empty, FrontPrefs.User);
            Assert.IsFalse(PlayerPrefs.HasKey(UserKey));
        }

        // A senha nunca chega às preferências: o que se grava é só o usuário.
        [Test, Ignore("pending T3.7")]
        public void SaveLogin_AfterValidLogin_DoesNotStoreThePassword()
        {
            const string user = "jogador";
            const string password = "s3nha-secreta";
            Assert.IsTrue(LoginView.LoginValidation.IsValid(user, password));

            FrontPrefs.SaveLogin(true, user);

            Assert.AreEqual(user, PlayerPrefs.GetString(UserKey));
            StringAssert.DoesNotContain(password, PlayerPrefs.GetString(UserKey));
            StringAssert.DoesNotContain(password, PlayerPrefs.GetString(SaveIdKey));
        }
    }
}
