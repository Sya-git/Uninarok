using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.World.UI;

namespace Uninarok.World.Tests
{
    // SPEC-0027 FR-11; PLAN-0027 4.4 e 6. A aba e o minimizado voltam de uma instância nova. As chaves de quem desenvolve
    // são guardadas antes de cada teste e devolvidas depois.
    public class PlayerPrefsEquipmentPrefsTests
    {
        static readonly string[] Keys = { PlayerPrefsEquipmentPrefs.TabKey, PlayerPrefsEquipmentPrefs.CollapsedKey };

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
            Assert.That(PlayerPrefsEquipmentPrefs.TabKey, Is.EqualTo("Uninarok.Equipment.Tab"));
            Assert.That(PlayerPrefsEquipmentPrefs.CollapsedKey, Is.EqualTo("Uninarok.Equipment.Collapsed"));
        }

        [Test]
        public void NothingSaved_ReturnsTheDefaults()
        {
            var prefs = new PlayerPrefsEquipmentPrefs();

            Assert.That(prefs.Tab, Is.EqualTo(0));
            Assert.That(prefs.Collapsed, Is.False);
        }

        [TestCase(1, true)]
        [TestCase(0, true)]
        [TestCase(1, false)]
        public void SavedValues_ComeBackInANewInstance(int tab, bool collapsed)
        {
            new PlayerPrefsEquipmentPrefs { Tab = tab, Collapsed = collapsed };

            var loaded = new PlayerPrefsEquipmentPrefs();

            Assert.That(loaded.Tab, Is.EqualTo(tab));
            Assert.That(loaded.Collapsed, Is.EqualTo(collapsed));
        }

        [Test]
        public void ModelChanges_ComeBackInANewModel()
        {
            var model = new EquipmentWindowModel(new PlayerPrefsEquipmentPrefs());
            model.SelectTab(1);
            model.ToggleCollapsed();

            var loaded = new EquipmentWindowModel(new PlayerPrefsEquipmentPrefs());

            Assert.That(loaded.Tab, Is.EqualTo(1));
            Assert.That(loaded.Collapsed, Is.True);
        }

        [TestCase(2)]
        [TestCase(-1)]
        public void OutOfRangeTab_ReadsAsTheDefaultWithOneWarning(int tab)
        {
            PlayerPrefs.SetInt(PlayerPrefsEquipmentPrefs.TabKey, tab);
            ExpectWarning("inválida em " + PlayerPrefsEquipmentPrefs.TabKey);

            Assert.That(new PlayerPrefsEquipmentPrefs().Tab, Is.EqualTo(0));
            LogAssert.NoUnexpectedReceived();
        }

        // O modelo recebe o padrão já tratado: o fluxo inteiro avisa uma vez só.
        [Test]
        public void OutOfRangeTab_WarnsOnlyOnceThroughTheModel()
        {
            PlayerPrefs.SetInt(PlayerPrefsEquipmentPrefs.TabKey, 2);
            ExpectWarning("inválida em " + PlayerPrefsEquipmentPrefs.TabKey);

            var model = new EquipmentWindowModel(new PlayerPrefsEquipmentPrefs());

            Assert.That(model.Tab, Is.EqualTo(0));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void UnreadableValue_IsTheDefaultWithAWarning()
        {
            PlayerPrefs.SetString(PlayerPrefsEquipmentPrefs.TabKey, "1");
            PlayerPrefs.SetFloat(PlayerPrefsEquipmentPrefs.CollapsedKey, 1f);
            var prefs = new PlayerPrefsEquipmentPrefs();

            ExpectWarning("ilegível em " + PlayerPrefsEquipmentPrefs.TabKey);
            Assert.That(prefs.Tab, Is.EqualTo(0));
            ExpectWarning("ilegível em " + PlayerPrefsEquipmentPrefs.CollapsedKey);
            Assert.That(prefs.Collapsed, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        static void ExpectWarning(string text) => LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(text)));
    }
}
