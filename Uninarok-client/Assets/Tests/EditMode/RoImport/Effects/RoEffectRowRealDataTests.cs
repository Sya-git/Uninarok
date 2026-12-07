using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Effects;
using UnityEngine;

namespace Uninarok.RoImport.Tests.Effects
{
    /// <summary>
    /// SPEC-0012 FR-12: o parser contra o <c>effects.txt</c> real da cópia local do rustnarok (fora do git).
    /// Sem o arquivo, o teste é ignorado.
    /// </summary>
    [Category("NeedsRefs")]
    public class RoEffectRowRealDataTests
    {
        const string RelativePath = "Tools/refs/rustnarok-client/src/fx/effects.txt";

        [Test]
        public void RealEffectsFile_EveryRowIsReadAndHandled()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../..", RelativePath));
            if (!File.Exists(path)) Assert.Ignore("reference file not found: " + RelativePath);

            var rows = new List<RoEffectRow>();
            var errors = new List<string>();
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                if (RoEffectRowParser.TryParseLine(lines[i], i + 1, out var row, out var error)) rows.Add(row);
                else if (error != null) errors.Add(error);
            }

            var counts = rows.GroupBy(r => r.Kind).ToDictionary(g => g.Key, g => g.Count());
            var kinds = new[] { RoEffectRowKind.Part, RoEffectRowKind.Ring, RoEffectRowKind.Spr, RoEffectRowKind.Quake };
            Debug.Log("effects.txt: " + string.Join(", ", kinds.Select(k => $"{k}={(counts.TryGetValue(k, out int n) ? n : 0)}")));

            var known = new HashSet<string>(RoEffectRowParser.KnownParameters);
            var unknown = new List<string>();
            var unhandled = new List<string>();
            foreach (var row in rows)
            {
                unknown.AddRange(row.Parameters.Where(p => !known.Contains(p.Key)).Select(p => $"linha {row.Line}: {p.Key}"));
                var data = RoEffectRowParser.ToData(row, new List<string>(), new List<string>());
                // wav é do som (SPEC-0013), não do player; shadowTexture ligado é a exceção do FR-12.
                unhandled.AddRange(data.Unhandled.Where(u => !u.StartsWith("wav=") && u != "shadowTexture=true")
                    .Select(u => $"linha {row.Line}: {u}"));
            }

            Assert.That(errors, Is.Empty, "linhas com erro");
            Assert.That(counts.Keys, Is.EquivalentTo(kinds), "tipos presentes no arquivo");
            Assert.That(unknown, Is.Empty, "nomes fora da referência");
            Assert.That(unhandled, Is.Empty, "parâmetros ou valores não tratados");
            foreach (int id in new[] { 1, 15, 93 })
                Assert.That(rows.Any(r => r.EffectId == id), Is.True, "sem linhas do id " + id);
        }
    }
}
