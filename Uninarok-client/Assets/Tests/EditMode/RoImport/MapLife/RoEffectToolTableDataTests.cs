using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Uninarok.RoImport.Core.Catalog.Lua;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.MapLife;
using Uninarok.RoImport.Core.Paths;
using GrfHolder = GRF.Core.GrfHolder;

namespace Uninarok.RoImport.Tests.MapLife
{
    // TASKS-0006 T15.2 (FR-29): o `effecttool` do cliente completo (data.grf). Ignorados até a T15.6 (e a T15.3a para 1@def03.lub).
    [Category("NeedsData")]
    public class RoEffectToolTableDataTests
    {
        const string GrfPath = @"D:\Games\Ragnarok\data.grf";
        const string Folder = @"data\luafiles514\lua files\effecttool\";

        // Pares (caminho em minúsculas, bytes) das entradas de `effecttool` que terminam em .lub.
        static List<KeyValuePair<string, byte[]>> LubFiles()
        {
            if (!File.Exists(GrfPath)) Assert.Ignore($"GRF not found: {GrfPath}");
            var grf = new GrfHolder();
            var list = new List<KeyValuePair<string, byte[]>>();
            try
            {
                grf.Open(GrfPath);
                foreach (var entry in grf.FileTable.Entries)
                {
                    string p = entry.RelativePath.Replace('/', '\\').ToLowerInvariant();
                    if (p.StartsWith(Folder) && p.EndsWith(".lub")) list.Add(new KeyValuePair<string, byte[]>(p, entry.GetDecompressedData()));
                }
            }
            finally { grf.Close(); }
            return list;
        }

        static RoLuaChunk Chunk(string path, byte[] bytes, out string reason)
        {
            if (!RoLubReader.TryRead(RoPath.Parse(path), bytes, RoLubEncoding.Cp949, out string lua, out reason)) return null;
            return RoLuaReader.TryRead(lua, null, new Dictionary<string, RoLuaValue>(), out var chunk, out reason) ? chunk : null;
        }

        [Test, Ignore("pending T15.6")]
        public void Prontera_HasThreeSmokeEmitters()
        {
            var file = LubFiles().First(f => f.Key == Folder + "prontera.lub");
            var chunk = Chunk(file.Key, file.Value, out string reason);
            Assert.IsNotNull(chunk, reason);
            Assert.IsTrue(RoEffectToolTable.TryParse(chunk, "prontera", out var emitters, out reason), reason);
            Assert.AreEqual(3, emitters.Length);
            Assert.That(emitters.Select(e => e.Texture), Is.All.EqualTo(@"effect\smoke1.bmp"));
            CollectionAssert.AreEquivalent(new[] { new Vector3(12f, -7f, 31.5f), new Vector3(-0.6f, -3f, 53.9f), new Vector3(-3.9f, -3f, 26.9f) },
                                           emitters.Select(e => e.Pos).ToArray());
        }

        // A contagem do plano 4.15 (T15.1): 184 .lub; os "189" da pasta incluem 5 .wav. Vale depois da T15.3a (long strings de 1@def03.lub).
        [Test, Ignore("pending T15.3a")]
        public void All184LubFiles_AreFoundAndReadable()
        {
            var files = LubFiles();
            Assert.AreEqual(184, files.Count, ".lub encontrados");
            var failed = new List<string>();
            foreach (var f in files)
                if (Chunk(f.Key, f.Value, out string reason) == null) failed.Add($"{f.Key}: {reason}");
            Assert.IsEmpty(failed, string.Join("\n", failed));
        }
    }
}
