using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.RoImport.Core.MapLife;

namespace Uninarok.RoImport.Tests.MapLife
{
    // TASKS-0006 T15.2 (FR-30, FR-34): o texto Lua de amostra do `mapskydata` vira os dados esperados, com `BG_Color`. Ignorados até a T15.4.
    public class RoSkyTableTests
    {
        const string Pending = "pending T15.4";

        [Test, Ignore(Pending)]
        public void TryParse_ReadsFlagsBackgroundColorAndCloudLayers()
        {
            Assert.IsTrue(RoSkyTable.TryParse(RoLuaSamples.Read(RoLuaSamples.SkyData), "mapa_a", out var entry, out string reason), reason);
            Assert.IsNotNull(entry);
            Assert.IsTrue(entry.StarEffect);
            Assert.IsTrue(entry.BackgroundFog);
            Assert.AreEqual(2, entry.Clouds.Length);
            Assert.AreEqual(3f, entry.Clouds[0].Num);
            Assert.AreEqual(500f, entry.Clouds[0].CullDist);
            Assert.AreEqual(50f, entry.Clouds[0].HeightExtra);
            Assert.AreEqual(new Vector3(255f, 200f, 100f), entry.Clouds[0].Color);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), entry.Clouds[1].Color);
        }

        [Test, Ignore(Pending)]
        public void TryParse_BgColor_IsReadAs0To255()
        {
            Assert.IsTrue(RoSkyTable.TryParse(RoLuaSamples.Read(RoLuaSamples.SkyData), "mapa_a", out var a, out _));
            Assert.IsTrue(a.HasBackgroundColor);
            Assert.AreEqual(new Vector3(10f, 20f, 30f), a.BackgroundColor);
        }

        [Test, Ignore(Pending)]
        public void TryParse_EntryWithOnlyBgColor_HasNoStarsFogOrClouds_AndIgnoresOldCloudEffect()
        {
            Assert.IsTrue(RoSkyTable.TryParse(RoLuaSamples.Read(RoLuaSamples.SkyData), "mapa_b", out var b, out _));
            Assert.IsTrue(b.HasBackgroundColor);
            Assert.AreEqual(new Vector3(0f, 0f, 255f), b.BackgroundColor);
            Assert.IsFalse(b.StarEffect);
            Assert.IsFalse(b.BackgroundFog);
            Assert.IsEmpty(b.Clouds);
        }

        [Test, Ignore(Pending)]
        public void TryParse_MapWithoutAnEntry_IsOkWithANullEntryAndNoWarning()
        {
            var warnings = new List<string>();
            Assert.IsTrue(RoSkyTable.TryParse(RoLuaSamples.Read(RoLuaSamples.SkyData), "prontera", out var entry, out _, warnings));
            Assert.IsNull(entry);
            Assert.IsEmpty(warnings);
        }

        [Test, Ignore(Pending)]
        public void TryParse_CloudLayerMissingAField_UsesTheDefaultAndWarns()
        {
            const string lua = "MapSkyData = { [\"x.rsw\"] = { Cloud_Effect = { [1] = { Num = 2 } } } }";
            var warnings = new List<string>();
            Assert.IsTrue(RoSkyTable.TryParse(RoLuaSamples.Read(lua), "x", out var entry, out _, warnings));
            Assert.AreEqual(1, entry.Clouds.Length);
            Assert.AreEqual(0f, entry.Clouds[0].Size);
            Assert.That(warnings, Is.Not.Empty);
        }
    }
}
