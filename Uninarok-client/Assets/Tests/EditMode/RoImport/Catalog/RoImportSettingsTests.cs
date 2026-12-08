using NUnit.Framework;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Tests.Catalog
{
    // TASKS-0008 T5.1 (FR-12; PLAN-0008 4.8, D8): the item table language setting and its per-run override.
    public class RoImportSettingsTests
    {
        [Test]
        public void TheDefaultIsPortuguese()
        {
            Assert.That(RoImportSettings.DefaultLanguage, Is.EqualTo(RoItemTableLanguage.Portuguese));
            Assert.That(new RoImportOptions().ItemTableLanguage, Is.Null, "no override unless a run asks for one");
        }

        [TestCase(RoItemTableLanguage.Portuguese, "iteminfo_new.lub")]
        [TestCase(RoItemTableLanguage.English, "english/iteminfo_new.lub")]
        [TestCase(RoItemTableLanguage.Spanish, "spanish/iteminfo_new.lub")]
        public void EachLanguageMapsToItsFile(RoItemTableLanguage language, string file)
        {
            Assert.That(RoImportSettings.ItemTableFile(language), Is.EqualTo(file));
        }

        [Test]
        public void TheOverrideBeatsTheSetting()
        {
            Assert.That(RoImportSettings.Effective(RoItemTableLanguage.Spanish, RoItemTableLanguage.Portuguese), Is.EqualTo(RoItemTableLanguage.Spanish));
            Assert.That(RoImportSettings.Effective(null, RoItemTableLanguage.English), Is.EqualTo(RoItemTableLanguage.English));
            Assert.That(RoImportSettings.LanguageFor(new RoImportOptions { ItemTableLanguage = RoItemTableLanguage.English }), Is.EqualTo(RoItemTableLanguage.English));
            Assert.That(RoImportSettings.LanguageFor(null), Is.EqualTo(RoImportSettings.instance.ItemTableLanguage));
        }

        // SPEC-0014 T0.2 (FR-2, FR-9; PLAN-0014 D9): the skill database path defaults to the server's skill_db.conf.
        [Test]
        public void TheSkillDbPathDefaultsToTheServerFile()
        {
            Assert.That(RoImportSettings.DefaultSkillDbPath, Is.EqualTo("../Hercules-2026.09/db/re/skill_db.conf"));
            Assert.That(RoImportSettings.instance.SkillDbPath, Is.Not.Null.And.Not.Empty, "the setting always yields a path");
            Assert.That(new RoImportOptions().SkillDbPath, Is.Null, "no override unless a run asks for one");
        }

        // SPEC-0014 T9.2 (FR-11; PLAN-0014 §3, §4.6): the effects.txt path defaults to the local rustnarok copy and a run can override it.
        [Test]
        public void TheEffectsTxtPathDefaultsToTheRustnarokCopy()
        {
            Assert.That(RoImportSettings.DefaultEffectsTxtPath, Is.EqualTo("../Tools/refs/rustnarok-client/src/fx/effects.txt"));
            Assert.That(RoImportSettings.instance.EffectsTxtPath, Is.Not.Null.And.Not.Empty, "the setting always yields a path");
            Assert.That(new RoImportOptions().EffectsTxtPath, Is.Null, "no override unless a run asks for one");
            Assert.That(new RoImportOptions().HerculesSkillHPath, Is.Null, "the skill.h is found beside the db unless a run asks for one");
            var options = new RoImportOptions { EffectsTxtPath = "copy/effects.txt", HerculesSkillHPath = "server/skill.h" };
            Assert.That(options.EffectsTxtPath, Is.EqualTo("copy/effects.txt"), "the run's override is kept");
            Assert.That(options.HerculesSkillHPath, Is.EqualTo("server/skill.h"), "the run's override is kept");
        }
    }
}
