using NUnit.Framework;

namespace Uninarok.Front.Tests
{
    // SPEC-0023 FR-1; PLAN-0023 4.8: usuário e senha com 4 a 23 caracteres; fora disso nada é enviado.
    public class LoginValidationTests
    {
        const string Longest = "abcdefghijklmnopqrstuvw"; // 23
        const string TooLong = Longest + "x";

        [Ignore("pending T3.7")]
        [TestCase("abcd", "1234")]
        [TestCase(Longest, Longest)]
        public void IsValid_WithinLimits_True(string user, string password)
        {
            Assert.IsTrue(LoginView.LoginValidation.IsValid(user, password));
        }

        [Ignore("pending T3.7")]
        [TestCase("abc", "1234")]
        [TestCase("abcd", "123")]
        [TestCase("", "1234")]
        [TestCase("abcd", "")]
        [TestCase(null, "1234")]
        [TestCase("abcd", null)]
        [TestCase(TooLong, "1234")]
        [TestCase("abcd", TooLong)]
        public void IsValid_OutsideLimits_False(string user, string password)
        {
            Assert.IsFalse(LoginView.LoginValidation.IsValid(user, password));
        }
    }
}
