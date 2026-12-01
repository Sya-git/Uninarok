using NUnit.Framework;
using UnityEditor;
using Uninarok.Audio;
using Uninarok.Map;

namespace Uninarok.World.Tests
{
    // SPEC-0013 FR-7 (plan 6): the cell size of the sound settings is the cell size of a real map.
    // NeedsData: the imported prt_fild08 MapData must exist; ignored with a message otherwise.
    [Category("NeedsData")]
    public class SoundCellSizeTests
    {
        const string SettingsPath = "Assets/Settings/Audio/SoundSettings.asset";
        const string MapPath = "Assets/Data/map/prt_fild08.asset";

        [Test]
        public void SoundSettingsCellSize_EqualsPrtFild08MapDataCellSize_FR7()
        {
            var map = AssetDatabase.LoadAssetAtPath<MapData>(MapPath);
            if (map == null) Assert.Ignore("NeedsData: prt_fild08 MapData is not imported at " + MapPath);
            var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            Assert.IsNotNull(settings, "shipped SoundSettings at " + SettingsPath);

            Assert.AreEqual(map.CellSize, settings.Spatial.CellSize, 1e-6f);
        }
    }
}
