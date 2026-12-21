using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Catalog.Lua;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.MapLife;
using Uninarok.RoImport.Core.Paths;
using GrfHolder = GRF.Core.GrfHolder;

namespace Uninarok.RoImport.Tests.MapLife
{
    // TASKS-0006 T15.2 (FR-30, FR-34): o `mapskydata` do cliente completo (data.grf), contagens do resultado T15.1 do plano 4.15.
    // Ignorados até a T15.6.
    [Category("NeedsData")]
    public class RoSkyTableDataTests
    {
        const string GrfPath = @"D:\Games\Ragnarok\data.grf";
        const string File_ = @"data\luafiles514\lua files\mapskydata\mapskydata.lub";

        static RoLuaChunk Chunk()
        {
            if (!File.Exists(GrfPath)) Assert.Ignore($"GRF not found: {GrfPath}");
            byte[] bytes = null;
            var grf = new GrfHolder();
            try
            {
                grf.Open(GrfPath);
                foreach (var entry in grf.FileTable.Entries)
                    if (entry.RelativePath.Replace('/', '\\').ToLowerInvariant() == File_) { bytes = entry.GetDecompressedData(); break; }
            }
            finally { grf.Close(); }
            if (bytes == null) Assert.Ignore("mapskydata.lub not found in data.grf");
            Assert.IsTrue(RoLubReader.TryRead(RoPath.Parse(File_), bytes, RoLubEncoding.Cp949, out string lua, out string reason), reason);
            Assert.IsTrue(RoLuaReader.TryRead(lua, null, new Dictionary<string, RoLuaValue>(), out var chunk, out reason), reason);
            return chunk;
        }

        // Os mapas de MapSkyData["<mapa>.rsw"], pelas chaves do chunk.
        static List<RoSkyEntry> Entries()
        {
            var chunk = Chunk();
            Assert.IsTrue(chunk.TryGetTable("MapSkyData", out var table));
            var list = new List<RoSkyEntry>();
            foreach (var key in table.Fields.Keys)
            {
                Assert.IsTrue(RoSkyTable.TryParse(chunk, key.Replace(".rsw", ""), out var entry, out string reason), reason);
                list.Add(entry);
            }
            return list;
        }

        [Test, Ignore("pending T15.6")]
        public void MapSkyData_Has80Entries_72WithBgColor()
        {
            var entries = Entries();
            Assert.AreEqual(80, entries.Count);
            Assert.AreEqual(72, entries.Count(e => e.HasBackgroundColor));
        }

        [Test, Ignore("pending T15.6")]
        public void MapSkyData_Has16WithStars_16WithBackgroundFog_26CloudLayersIn16Maps()
        {
            var entries = Entries();
            Assert.AreEqual(16, entries.Count(e => e.StarEffect));
            Assert.AreEqual(16, entries.Count(e => e.BackgroundFog));
            Assert.AreEqual(26, entries.Sum(e => e.Clouds.Length));
            Assert.AreEqual(16, entries.Count(e => e.Clouds.Length > 0));
        }

        [Test, Ignore("pending T15.6")]
        public void Prontera_HasNoSkyEntry()
        {
            var chunk = Chunk();
            Assert.IsTrue(RoSkyTable.TryParse(chunk, "prontera", out var entry, out string reason), reason);
            Assert.IsNull(entry);
        }
    }
}
