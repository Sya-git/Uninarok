using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.World.UI;

namespace Uninarok.World.Tests
{
    // SPEC-0020 FR-7, FR-8, FR-9; PLAN-0020 4.3 e 6. A versão e a visibilidade voltam de uma instância nova. As chaves de
    // quem desenvolve são guardadas antes de cada teste e devolvidas depois.
    public class PlayerPrefsHotbarPrefsTests
    {
        static readonly string[] Keys =
        {
            PlayerPrefsHotbarPrefs.TabKey, PlayerPrefsHotbarPrefs.RowsKey, PlayerPrefsHotbarPrefs.HiddenKey,
        };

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
            Assert.That(PlayerPrefsHotbarPrefs.TabKey, Is.EqualTo("Uninarok.UI.Hotbar.Tab"));
            Assert.That(PlayerPrefsHotbarPrefs.RowsKey, Is.EqualTo("Uninarok.UI.Hotbar.Rows"));
            Assert.That(PlayerPrefsHotbarPrefs.HiddenKey, Is.EqualTo("Uninarok.UI.Hotbar.Hidden"));
        }

        [Test]
        public void NothingSaved_ReturnsTheDefaults()
        {
            var prefs = new PlayerPrefsHotbarPrefs();

            Assert.That(prefs.Tab, Is.EqualTo(0));
            Assert.That(prefs.Rows, Is.EqualTo(1));
            Assert.That(prefs.Hidden, Is.EqualTo(HotbarHidden.Shown));
        }

        [TestCase(1, 4, HotbarHidden.CycledOff)]
        [TestCase(0, 2, HotbarHidden.ClosedByX)]
        [TestCase(1, 3, HotbarHidden.Shown)]
        public void SavedValues_ComeBackInANewInstance(int tab, int rows, HotbarHidden hidden)
        {
            new PlayerPrefsHotbarPrefs { Tab = tab, Rows = rows, Hidden = hidden };

            var loaded = new PlayerPrefsHotbarPrefs();

            Assert.That(loaded.Tab, Is.EqualTo(tab));
            Assert.That(loaded.Rows, Is.EqualTo(rows));
            Assert.That(loaded.Hidden, Is.EqualTo(hidden));
        }

        [Test]
        public void ModelChanges_ComeBackInANewModel()
        {
            var model = new HotbarModel(new PlayerPrefsHotbarPrefs());
            model.SelectTab(1);
            model.More();
            model.Close();

            var loaded = new HotbarModel(new PlayerPrefsHotbarPrefs());

            Assert.That(loaded.Tab, Is.EqualTo(1));
            Assert.That(loaded.Rows, Is.EqualTo(2));
            Assert.That(loaded.Shown, Is.False);
        }

        [Test]
        public void UnreadableValue_IsTheDefaultWithAWarning()
        {
            PlayerPrefs.SetString(PlayerPrefsHotbarPrefs.TabKey, "1");
            PlayerPrefs.SetFloat(PlayerPrefsHotbarPrefs.RowsKey, 3f);
            PlayerPrefs.SetString(PlayerPrefsHotbarPrefs.HiddenKey, "abc");
            var prefs = new PlayerPrefsHotbarPrefs();

            ExpectWarning("ilegível em " + PlayerPrefsHotbarPrefs.TabKey);
            Assert.That(prefs.Tab, Is.EqualTo(0));
            ExpectWarning("ilegível em " + PlayerPrefsHotbarPrefs.RowsKey);
            Assert.That(prefs.Rows, Is.EqualTo(1));
            ExpectWarning("ilegível em " + PlayerPrefsHotbarPrefs.HiddenKey);
            Assert.That(prefs.Hidden, Is.EqualTo(HotbarHidden.Shown));
        }

        // 256 e -256 cortados para um byte dariam Shown.
        [TestCase(7)]
        [TestCase(256)]
        [TestCase(-256)]
        public void OutOfRangeValues_AreTheDefaultsInTheModelWithAWarning(int value)
        {
            foreach (var key in Keys) PlayerPrefs.SetInt(key, value);
            for (int i = 0; i < Keys.Length; i++) ExpectWarning("lembrado inválido");

            var model = new HotbarModel(new PlayerPrefsHotbarPrefs());

            Assert.That(model.Tab, Is.EqualTo(0));
            Assert.That(model.Rows, Is.EqualTo(1));
            Assert.That(model.Shown, Is.True);
        }

        static void ExpectWarning(string text) => LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(text)));
    }
}
