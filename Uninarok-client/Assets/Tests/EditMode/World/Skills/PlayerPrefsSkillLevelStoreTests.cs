using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.World.UI;

namespace Uninarok.World.Tests
{
    // SPEC-0019 FR-4, FR-9; PLAN-0019 4.5 e 6. Níveis escolhidos por personagem e o modo da janela voltam de uma instância
    // nova. Os ids de personagem são só de teste, e as chaves são apagadas do PlayerPrefs de quem desenvolve.
    public class PlayerPrefsSkillLevelStoreTests
    {
        const int CharA = 987654321;
        const int CharB = 987654322;

        string _savedMode;

        [SetUp]
        public void SetUp()
        {
            DeleteKeys();
            _savedMode = PlayerPrefs.HasKey(PlayerPrefsSkillWindowModeStore.Key)
                ? PlayerPrefs.GetInt(PlayerPrefsSkillWindowModeStore.Key).ToString()
                : null;
            PlayerPrefs.DeleteKey(PlayerPrefsSkillWindowModeStore.Key);
        }

        [TearDown]
        public void TearDown()
        {
            DeleteKeys();
            if (_savedMode != null) PlayerPrefs.SetInt(PlayerPrefsSkillWindowModeStore.Key, int.Parse(_savedMode));
            else PlayerPrefs.DeleteKey(PlayerPrefsSkillWindowModeStore.Key);
            PlayerPrefs.Save();
        }

        static void DeleteKeys()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsSkillLevelStore.KeyOf(CharA));
            PlayerPrefs.DeleteKey(PlayerPrefsSkillLevelStore.KeyOf(CharB));
        }

        [Test]
        public void Key_FollowsThePlan()
        {
            Assert.That(PlayerPrefsSkillLevelStore.KeyOf(42), Is.EqualTo("Uninarok.Skills.ChosenLevel.42"));
            Assert.That(PlayerPrefsSkillWindowModeStore.Key, Is.EqualTo("Uninarok.UI.SkillWindow.Mode"));
        }

        [Test]
        public void SaveThenLoad_NewInstance_ReturnsTheSameLevels()
        {
            new PlayerPrefsSkillLevelStore().Save(CharA, new Dictionary<int, int> { { 19, 3 }, { 28, 5 } });

            var loaded = new Dictionary<int, int> { { 1, 1 } };
            new PlayerPrefsSkillLevelStore().Load(CharA, loaded);

            Assert.That(loaded, Has.Count.EqualTo(2));
            Assert.That(loaded[19], Is.EqualTo(3));
            Assert.That(loaded[28], Is.EqualTo(5));
        }

        [Test]
        public void Save_WritesSkillLevelPairs()
        {
            new PlayerPrefsSkillLevelStore().Save(CharA, new Dictionary<int, int> { { 19, 3 }, { 28, 5 } });

            Assert.That(PlayerPrefs.GetString(PlayerPrefsSkillLevelStore.KeyOf(CharA)), Is.EqualTo("19:3;28:5"));
        }

        [Test]
        public void Load_NothingSaved_LeavesTheMapEmpty()
        {
            var loaded = new Dictionary<int, int> { { 1, 1 } };
            new PlayerPrefsSkillLevelStore().Load(CharA, loaded);

            Assert.That(loaded, Is.Empty);
        }

        [Test]
        public void SaveEmpty_ThenLoad_ReturnsEmpty()
        {
            var store = new PlayerPrefsSkillLevelStore();
            store.Save(CharA, new Dictionary<int, int> { { 19, 3 } });
            store.Save(CharA, new Dictionary<int, int>());

            var loaded = new Dictionary<int, int>();
            store.Load(CharA, loaded);

            Assert.That(loaded, Is.Empty);
        }

        [Test]
        public void SeparateCharacters_DoNotInterfere()
        {
            var store = new PlayerPrefsSkillLevelStore();
            store.Save(CharA, new Dictionary<int, int> { { 19, 3 } });
            store.Save(CharB, new Dictionary<int, int> { { 28, 5 } });

            var a = new Dictionary<int, int>();
            var b = new Dictionary<int, int>();
            store.Load(CharA, a);
            store.Load(CharB, b);

            Assert.That(a, Has.Count.EqualTo(1));
            Assert.That(a[19], Is.EqualTo(3));
            Assert.That(b, Has.Count.EqualTo(1));
            Assert.That(b[28], Is.EqualTo(5));
        }

        [TestCase("abc")]
        [TestCase("19")]
        [TestCase("19:x")]
        [TestCase("19:3;;28:5")]
        [TestCase("19:3;28")]
        public void Load_UnreadableValue_IsIgnoredWithAWarning(string value)
        {
            PlayerPrefs.SetString(PlayerPrefsSkillLevelStore.KeyOf(CharA), value);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[SkillLevelStore\] valor ilegível"));

            var loaded = new Dictionary<int, int> { { 1, 1 } };
            new PlayerPrefsSkillLevelStore().Load(CharA, loaded);

            Assert.That(loaded, Is.Empty);
        }

        [Test]
        public void ModeStore_NoValue_IsGrid()
        {
            Assert.That(new PlayerPrefsSkillWindowModeStore().Load(), Is.EqualTo(SkillWindowMode.Grid));
        }

        [Test]
        public void ModeStore_SavedList_ComesBackInANewInstance()
        {
            new PlayerPrefsSkillWindowModeStore().Save(SkillWindowMode.List);

            Assert.That(new PlayerPrefsSkillWindowModeStore().Load(), Is.EqualTo(SkillWindowMode.List));

            new PlayerPrefsSkillWindowModeStore().Save(SkillWindowMode.Grid);
            Assert.That(new PlayerPrefsSkillWindowModeStore().Load(), Is.EqualTo(SkillWindowMode.Grid));
        }

        [Test]
        public void ModeStore_UnknownValue_IsGrid()
        {
            PlayerPrefs.SetInt(PlayerPrefsSkillWindowModeStore.Key, 77);

            Assert.That(new PlayerPrefsSkillWindowModeStore().Load(), Is.EqualTo(SkillWindowMode.Grid));
        }
    }
}
