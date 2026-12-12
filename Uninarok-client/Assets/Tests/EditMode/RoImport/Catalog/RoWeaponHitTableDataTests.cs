using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.Audio;
using Uninarok.RoImport.Core.Catalog.Tables;
using UnityEditor;

namespace Uninarok.RoImport.Tests.Catalog
{
    // TASKS-0017 T2.2 (FR-4, FR-6; PLAN-0017 §6): a tabela do cliente e os wavs dela no catálogo de SoundSettings.
    [Category(CatalogTestFiles.Category)]
    public class RoWeaponHitTableDataTests
    {
        const string SettingsPath = "Assets/Settings/Audio/SoundSettings.asset";
        const int Bow = 11;

        static IReadOnlyList<(int Type, string Name, string Wav)> ClientRows()
        {
            string lua = CatalogTestFiles.TableLua("datainfo/" + RoViewIdTables.WeaponTableFile);
            Assert.That(RoWeaponHitTable.TryRead(lua, out var rows, out string reason), Is.True, reason);
            return rows;
        }

        static SoundCatalog Catalog()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            Assert.That(settings, Is.Not.Null, "shipped SoundSettings at " + SettingsPath);
            var catalog = settings.Catalog;
            if (catalog == null || catalog.Keys == null || catalog.Keys.Length == 0)
                Assert.Ignore("the sound catalog of SoundSettings is empty: the sounds were not synced");
            return catalog;
        }

        [Test]
        public void TheBowHitsWithTheArrowSound()
        {
            var bow = ClientRows().Single(r => r.Type == Bow);

            Assert.That(bow.Name, Is.EqualTo("WEAPONTYPE_BOW"));
            Assert.That(bow.Wav, Is.EqualTo("_hit_arrow.wav"));
        }

        [Test]
        public void TheSoundCatalogResolvesEveryHitAndFistSound()
        {
            var catalog = Catalog();
            var wavs = ClientRows().Select(r => r.Wav)
                .Concat(new[] { "_hit_fist1.wav", "_hit_fist2.wav", "_hit_fist3.wav", "_hit_fist4.wav", "attack_fist.wav" })
                .Distinct();

            var missing = wavs.Where(w => !catalog.TryResolve(w, out _)).ToArray();

            Assert.That(missing, Is.Empty, "unresolved: " + string.Join(", ", missing));
        }
    }
}
