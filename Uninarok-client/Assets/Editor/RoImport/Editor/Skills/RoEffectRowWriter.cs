using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Effects;
using Uninarok.RoImport.Editor.Ledger;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Editor.Skills
{
    /// <summary>Contagens de uma execução do <see cref="RoEffectRowWriter"/>; com <c>write=false</c>, o que ela faria.</summary>
    public sealed class RoEffectRowWriteResult
    {
        public int Rows;              // linhas part, ring, spr e quake da fonte
        public int Written;           // assets criados ou atualizados
        public int Unchanged;
        public int Removed;           // saídas do ledger cuja chave sumiu da fonte
        public int MissingTextures;   // texturas distintas citadas pelas linhas e ausentes dos dados
    }

    /// <summary>
    /// SPEC-0014 FR-11, FR-4 (PLAN-0014 4.8): um <see cref="EffectAsset"/> por linha do <c>effects.txt</c>, inclusive as de
    /// ids com linha autorada (D22). O ledger <see cref="LedgerCategory"/> pula a linha cujo texto, revisão e texturas não
    /// mudaram e limita o que pode ser removido. O ledger não é salvo aqui: quem chama usa
    /// <see cref="RoImportContext.SaveLedgers"/>; o índice de efeitos também é de quem chama.
    /// </summary>
    public static class RoEffectRowWriter
    {
        public const string LedgerCategory = "effectrow";

        const string SourcePrefix = "effects.txt#";
        const string ImportedFolder = "texture/effect/_imported";
        const string NoticeName = "NOTICE-rustnarok.txt";

        // Sobe quando o asset de uma linha passa a guardar outra coisa para a mesma entrada.
        const int Rules = 1;

        // <raiz>/src/fx/effects.txt: a pasta do arquivo e mais duas, como no RoEffectsTxtRevision.
        const int MaxFolders = 3;

        static readonly string[] LicenseFiles = { "LICENSE-MIT", "LICENSE-APACHE" };

        public static RoEffectRowWriteResult Write(RoImportContext ctx, RoEffectsTxt source, bool write)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (source == null) throw new ArgumentNullException(nameof(source));

            var result = new RoEffectRowWriteResult();
            var ledger = ctx.Ledger(LedgerCategory);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var missing = new HashSet<string>(StringComparer.Ordinal);

            foreach (var row in source.Rows.OrderBy(p => p.Key).SelectMany(p => p.Value))
            {
                result.Rows++;
                string key = RoEffectRowParser.KeyFor(row);
                var origin = RoPath.Parse(SourcePrefix + key);
                keys.Add(origin.Canonical);

                var textures = TexturesOf(ctx, row, out var absent);
                missing.UnionWith(absent);
                string hash = HashOf(row, source.Revision, textures);
                string output = RoEffectOutputPaths.Asset(ctx.Roots, RoPath.Parse(key));

                if (!ctx.Force && ledger.IsCurrent(origin, hash, Rules, ctx.Source, ctx.Writer) && IsWhole(ctx, output))
                {
                    result.Unchanged++;
                    // A linha não é montada de novo, mas a textura ausente continua no relatório da execução.
                    if (write)
                        foreach (string texture in absent)
                            ctx.Report.Warn(RoIssueCode.TextureMissing, texture, key, "no such file in the source folder");
                    continue;
                }

                if (!write)
                {
                    result.Written++;
                    continue;
                }

                var asset = RoEffectRowAssets.Build(ctx, row, source.Revision, ctx.Report);
                if (ctx.Writer.UpsertObject(output, asset) == RoStatus.Skipped) result.Unchanged++;
                else result.Written++;

                ledger.Record(new RoLedgerEntry
                {
                    Source = origin.Canonical, SourceHash = hash, Rules = Rules, Outputs = new[] { output },
                    Dependencies = textures.Where(t => RoPath.TryParse(t.Source, out _)).ToArray(),
                }, ctx.Report);
            }

            result.MissingTextures = missing.Count;
            RemoveOrphans(ctx, ledger, keys, write, result);

            if (write)
            {
                WriteNotice(ctx, source.Revision);
                ctx.EffectsConverted = true;
            }
            return result;
        }

        /// <summary>As texturas que a linha cita, com o hash atual (vazio quando ausente), sem converter nada.</summary>
        static RoLedgerDependency[] TexturesOf(RoImportContext ctx, RoEffectRow row, out List<string> absent)
        {
            var sources = new List<string>();
            if (row.Kind != RoEffectRowKind.Quake) RoEffectRowParser.ToData(row, sources, new List<string>());

            var textures = new List<RoLedgerDependency>();
            absent = new List<string>();
            foreach (string name in sources.Distinct(StringComparer.Ordinal))
            {
                bool valid = RoPath.TryParse(name, out var path);
                string canonical = valid ? path.Canonical : name;
                string hash = valid && ctx.Source.TryGetFile(path, out var file) ? file.ContentHash() : string.Empty;
                textures.Add(new RoLedgerDependency(canonical, hash));
                if (hash.Length == 0) absent.Add(canonical);
            }
            return textures.ToArray();
        }

        // RoEffectRow não guarda o texto cru: o hash cobre todos os campos lidos da linha, com o número dela.
        static string HashOf(RoEffectRow row, string revision, RoLedgerDependency[] textures)
        {
            var text = new StringBuilder();
            text.AppendFormat(CultureInfo.InvariantCulture, "{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\n",
                row.Kind, row.EffectId, row.Index, row.Space, row.Sprite, row.Follows, row.DelayMs, row.DurationMs, row.Line);
            if (row.Parameters != null)
                foreach (var parameter in row.Parameters)
                    text.Append(parameter.Key).Append('=').Append(parameter.Value).Append('\n');
            text.Append(revision).Append('\n');
            foreach (var texture in textures)
                text.Append(texture.Source).Append('\t').Append(texture.Hash).Append('\n');

            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())).Select(b => b.ToString("x2")));
        }

        // Um PNG apagado deixa a referência nula: a linha é montada de novo.
        static bool IsWhole(RoImportContext ctx, string output)
        {
            var asset = ctx.Writer.Load<EffectAsset>(output);
            return asset != null && (asset.Textures == null || asset.Textures.All(t => t != null));
        }

        static void RemoveOrphans(RoImportContext ctx, RoLedger ledger, HashSet<string> keys, bool write, RoEffectRowWriteResult result)
        {
            foreach (var entry in ledger.Entries.Where(e => !keys.Contains(e.Source)).ToList())
            {
                result.Removed++;
                if (!write) continue;
                foreach (string output in entry.Outputs) ctx.Writer.Delete(output);
                ledger.Forget(RoPath.Parse(entry.Source));
            }
        }

        static void WriteNotice(RoImportContext ctx, string revision)
        {
            var text = new StringBuilder();
            text.Append("Os assets desta pasta são gerados a partir do effects.txt do rustnarok-client (MIT / Apache-2.0).\n")
                .Append("Revisão: ").Append(revision).Append('\n');

            string configured = ctx.EffectsTxtPath ?? RoImportSettings.instance.EffectsTxtPath;
            string folder = LicenseFolder(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", configured)));
            foreach (string name in LicenseFiles)
            {
                string file = folder == null ? null : Path.Combine(folder, name);
                if (file == null || !File.Exists(file))
                {
                    ctx.Report.Warn(RoIssueCode.SourceMissing, name, NoticeName, "the license file is not in the local copy");
                    continue;
                }
                text.Append("\n----- ").Append(name).Append(" -----\n\n")
                    .Append(File.ReadAllText(file).Replace("\r\n", "\n").TrimEnd()).Append('\n');
            }

            string output = RoEffectOutputPaths.Root(ctx.Roots) + "/" + ImportedFolder + "/" + NoticeName;
            ctx.Writer.WriteBytes(output, new UTF8Encoding(false).GetBytes(text.ToString()));
        }

        static string LicenseFolder(string effectsTxtPath)
        {
            var folder = new FileInfo(effectsTxtPath).Directory;
            for (int i = 0; i < MaxFolders && folder != null; i++, folder = folder.Parent)
                if (LicenseFiles.Any(name => File.Exists(Path.Combine(folder.FullName, name))))
                    return folder.FullName;
            return null;
        }
    }
}
