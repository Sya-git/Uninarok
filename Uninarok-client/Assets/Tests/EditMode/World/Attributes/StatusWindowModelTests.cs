using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.World.UI;

namespace Uninarok.World.Tests
{
    // SPEC-0027 FR-11, FR-20 (PLAN-0027 4.9, 6): o modelo da janela Atributos com prefs em memória, e o que o
    // PlayerPrefsStatusPrefs lê de volta. As chaves de quem desenvolve são guardadas e devolvidas. Escritos antes do código (T5.1).
    [Ignore("pending T5.2")]
    public class StatusWindowModelTests
    {
        static readonly string[] Keys = { PlayerPrefsStatusPrefs.CollapsedKey, PlayerPrefsStatusPrefs.TalentsExpandedKey };

        // Começa com o que uma instalação nova devolve e conta os acessos à seção Talentos.
        sealed class MemoryPrefs : IStatusPrefs
        {
            bool _expanded;
            public int TalentsReads, TalentsWrites;

            public bool Collapsed { get; set; }

            public bool TalentsExpanded
            {
                get { TalentsReads++; return _expanded; }
                set { TalentsWrites++; _expanded = value; }
            }

            // O valor guardado, sem contar como acesso.
            public bool StoredExpanded { get => _expanded; set => _expanded = value; }
        }

        MemoryPrefs _prefs;
        int?[] _saved;

        [SetUp]
        public void SetUp()
        {
            _prefs = new MemoryPrefs();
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

        // ---- padrões e o que se lembra ----

        [TestCase(false)]
        [TestCase(true)]
        public void Defaults_AreOpen_WithTalentsCollapsed(bool talentsEnabled)
        {
            var model = new StatusWindowModel(_prefs, talentsEnabled);

            Assert.AreEqual(talentsEnabled, model.TalentsEnabled);
            Assert.IsFalse(model.Collapsed);
            Assert.IsFalse(model.TalentsExpanded);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ToggleCollapsed_IsWrittenToThePrefs(bool talentsEnabled)
        {
            var model = new StatusWindowModel(_prefs, talentsEnabled);

            model.ToggleCollapsed();
            Assert.IsTrue(model.Collapsed);
            Assert.IsTrue(_prefs.Collapsed);
            Assert.IsTrue(new StatusWindowModel(_prefs, talentsEnabled).Collapsed);

            model.ToggleCollapsed();
            Assert.IsFalse(model.Collapsed);
            Assert.IsFalse(_prefs.Collapsed);
        }

        [Test]
        public void TalentsEnabled_ToggleIsWrittenToThePrefs_AndRemembered()
        {
            var model = new StatusWindowModel(_prefs, true);

            model.ToggleTalents();
            Assert.IsTrue(model.TalentsExpanded);
            Assert.IsTrue(_prefs.StoredExpanded);
            Assert.IsTrue(new StatusWindowModel(_prefs, true).TalentsExpanded);

            model.ToggleTalents();
            Assert.IsFalse(model.TalentsExpanded);
            Assert.IsFalse(_prefs.StoredExpanded);
            Assert.IsFalse(new StatusWindowModel(_prefs, true).TalentsExpanded);
        }

        // FR-11, FR-20: com a opção desligada o valor lembrado nem é lido nem gravado.
        [Test]
        public void TalentsDisabled_IgnoresTheRememberedValue_AndWritesNothing()
        {
            _prefs.StoredExpanded = true;
            var model = new StatusWindowModel(_prefs, false);
            Assert.IsFalse(model.TalentsExpanded);

            model.ToggleTalents();
            model.ToggleCollapsed();

            Assert.IsFalse(model.TalentsExpanded);
            Assert.IsTrue(_prefs.StoredExpanded);
            Assert.AreEqual((0, 0), (_prefs.TalentsReads, _prefs.TalentsWrites));
        }

        // ---- PlayerPrefs ----

        [Test]
        public void PlayerPrefs_KeysFollowThePlan()
        {
            Assert.AreEqual("Uninarok.Status.Collapsed", PlayerPrefsStatusPrefs.CollapsedKey);
            Assert.AreEqual("Uninarok.Status.TalentsExpanded", PlayerPrefsStatusPrefs.TalentsExpandedKey);
        }

        [Test]
        public void PlayerPrefs_NothingSaved_ReturnsTheDefaults()
        {
            var prefs = new PlayerPrefsStatusPrefs();

            Assert.IsFalse(prefs.Collapsed);
            Assert.IsFalse(prefs.TalentsExpanded);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void PlayerPrefs_SavedValues_ComeBackInANewInstance(bool collapsed, bool expanded)
        {
            new PlayerPrefsStatusPrefs { Collapsed = collapsed, TalentsExpanded = expanded };

            var loaded = new PlayerPrefsStatusPrefs();

            Assert.AreEqual((collapsed, expanded), (loaded.Collapsed, loaded.TalentsExpanded));
        }

        [Test]
        public void PlayerPrefs_UnreadableValue_IsTheDefaultWithAWarning()
        {
            PlayerPrefs.SetString(PlayerPrefsStatusPrefs.CollapsedKey, "1");
            PlayerPrefs.SetFloat(PlayerPrefsStatusPrefs.TalentsExpandedKey, 1f);
            var prefs = new PlayerPrefsStatusPrefs();

            ExpectWarning("ilegível em " + PlayerPrefsStatusPrefs.CollapsedKey);
            Assert.IsFalse(prefs.Collapsed);
            ExpectWarning("ilegível em " + PlayerPrefsStatusPrefs.TalentsExpandedKey);
            Assert.IsFalse(prefs.TalentsExpanded);
            LogAssert.NoUnexpectedReceived();
        }

        static void ExpectWarning(string text) => LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(text)));
    }
}
