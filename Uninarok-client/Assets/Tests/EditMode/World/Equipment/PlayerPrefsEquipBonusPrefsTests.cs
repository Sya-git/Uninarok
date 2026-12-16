using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.World.UI;

namespace Uninarok.World.Tests
{
    // SPEC-0027 FR-13; PLAN-0027 4.7. O tamanho volta de uma instância nova. As chaves de quem desenvolve são guardadas
    // antes de cada teste e devolvidas depois.
    public class PlayerPrefsEquipBonusPrefsTests
    {
        static readonly string[] Keys = { PlayerPrefsEquipBonusPrefs.WidthKey, PlayerPrefsEquipBonusPrefs.HeightKey };

        int?[] _saved;

        [SetUp]
        public void SetUp()
        {
            _saved = new int?[Keys.Length];
            for (int i = 0; i < Keys.Length; i++)
            {
                if (PlayerPrefs.HasKey(Keys[i])) _saved[i] = PlayerPrefs.GetInt(Keys[i]);
                PlayerPrefs.DeleteKey(Keys[i]);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                PlayerPrefs.DeleteKey(Keys[i]);
                if (_saved[i].HasValue) PlayerPrefs.SetInt(Keys[i], _saved[i].Value);
            }
            PlayerPrefs.Save();
        }

        [Test]
        public void Keys_FollowThePlan()
        {
            Assert.That(PlayerPrefsEquipBonusPrefs.WidthKey, Is.EqualTo("Uninarok.EquipBonus.Width"));
            Assert.That(PlayerPrefsEquipBonusPrefs.HeightKey, Is.EqualTo("Uninarok.EquipBonus.Height"));
        }

        [Test]
        public void NothingSaved_ReturnsZero()
        {
            var prefs = new PlayerPrefsEquipBonusPrefs();

            Assert.That(prefs.Width, Is.EqualTo(0));
            Assert.That(prefs.Height, Is.EqualTo(0));
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(200, 200)]
        [TestCase(431, 317)]
        [TestCase(800, 600)]
        public void SavedSize_ComesBackInANewInstance(int width, int height)
        {
            new PlayerPrefsEquipBonusPrefs { Width = width, Height = height };

            var loaded = new PlayerPrefsEquipBonusPrefs();

            Assert.That(loaded.Width, Is.EqualTo(width));
            Assert.That(loaded.Height, Is.EqualTo(height));
        }

        [TestCase(-1)]
        [TestCase(199)]
        [TestCase(100000)]
        public void OutOfRangeSize_IsZeroWithAWarning(int value)
        {
            PlayerPrefs.SetInt(PlayerPrefsEquipBonusPrefs.WidthKey, value);
            PlayerPrefs.SetInt(PlayerPrefsEquipBonusPrefs.HeightKey, value);
            var prefs = new PlayerPrefsEquipBonusPrefs();

            ExpectWarning("fora da faixa em " + PlayerPrefsEquipBonusPrefs.WidthKey);
            Assert.That(prefs.Width, Is.EqualTo(0));
            ExpectWarning("fora da faixa em " + PlayerPrefsEquipBonusPrefs.HeightKey);
            Assert.That(prefs.Height, Is.EqualTo(0));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void UnreadableValue_IsZeroWithAWarning()
        {
            PlayerPrefs.SetString(PlayerPrefsEquipBonusPrefs.WidthKey, "300");
            PlayerPrefs.SetFloat(PlayerPrefsEquipBonusPrefs.HeightKey, 300f);
            var prefs = new PlayerPrefsEquipBonusPrefs();

            ExpectWarning("ilegível em " + PlayerPrefsEquipBonusPrefs.WidthKey);
            Assert.That(prefs.Width, Is.EqualTo(0));
            ExpectWarning("ilegível em " + PlayerPrefsEquipBonusPrefs.HeightKey);
            Assert.That(prefs.Height, Is.EqualTo(0));
            LogAssert.NoUnexpectedReceived();
        }

        static void ExpectWarning(string text) => LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(text)));
    }
}
