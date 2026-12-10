using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Ledger;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Editor.Effects
{
    /// <summary>
    /// The catalog index of the effect assets (PLAN-0012 4.4; SPEC-0012 FR-5, FR-10): job path <see cref="JobPath"/>, output
    /// <c>Art/Imported/effect/_index.asset</c>. It scans the generated effect folder and <c>Data/Effects/Authored</c> for
    /// <see cref="EffectAsset"/>s and writes one key per asset, sorted ordinally, with the asset's GUID: keys and references
    /// only, no effect content. Two assets with one key give one <see cref="RoIssueCode.EffectKeyDuplicate"/> warning and the
    /// ordinal-first asset path wins. An authored asset whose <c>Path</c> disagrees with its file location gives
    /// <see cref="RoIssueCode.EffectKeyPathMismatch"/> (it is still listed under its own key). <c>SourceMissing[i]</c> is true
    /// when a generated asset's source file (derived from its <c>Path</c>) is gone from the working data; authored assets have
    /// no source. Written in place, so an unchanged index is not touched; ledger <c>effect/_index</c>.
    /// <para>As chaves sob <c>texture/effect/_imported/</c> (linhas importadas, SPEC-0014 FR-11) também não têm arquivo de
    /// origem, como as autoradas: <c>SourceMissing</c> é sempre falso; os órfãos são removidos pelo ledger <c>effectrow</c>.</para>
    /// <para><c>UsesHits[i]</c> é derivado do asset (SPEC-0012 FR-13, plano 4.14, D47).</para>
    /// </summary>
    public sealed class RoEffectCatalogIndexConverter : IRoConverter
    {
        /// <summary>Raised when what the index holds changes.</summary>
        public const int RulesVersion = 3;   // 3: UsesHits por asset (PLAN-0012 D59)

        const string ImportedKeyPrefix = "texture/effect/_imported/";

        /// <summary>The job path of the index.</summary>
        public static RoPath JobPath => RoPath.Parse(RoEffectSpriteEntryConverter.LedgerCategory + "/_index");

        public RoJobKind Kind => RoJobKind.EffectIndex;

        public bool Handles(RoPath path) => path.Canonical == JobPath.Canonical;

        public RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath path)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (!Handles(path))
                return RoResult<UnityEngine.Object>.Failed(new RoIssue(RoIssueCode.SourceMissing, path.Canonical, null, $"not the effect index job ({JobPath.Canonical})"));

            string generated = RoEffectOutputPaths.Root(ctx.Roots);
            string authored = RoEffectOutputPaths.AuthoredRoot(ctx.Roots);
            string indexPath = RoEffectOutputPaths.Index(ctx.Roots);

            var assetPaths = EffectAssetPaths(generated, authored);

            // key -> (asset path, source missing, uses hits); the ordinal-first asset path wins.
            var byKey = new SortedDictionary<string, (string asset, bool missing, bool usesHits)>(StringComparer.Ordinal);
            var losers = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string assetPath in assetPaths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<EffectAsset>(assetPath);
                if (asset == null) continue;
                bool isAuthored = assetPath.StartsWith(authored + "/", StringComparison.Ordinal);
                string key = asset.Path;
                if (string.IsNullOrEmpty(key))
                {
                    ctx.Report.Warn(RoIssueCode.EffectKeyPathMismatch, assetPath, null, "the effect asset has no Path (its catalog key); it is not listed");
                    continue;
                }
                if (isAuthored && assetPath != authored + "/" + key + ".asset")
                    ctx.Report.Warn(RoIssueCode.EffectKeyPathMismatch, assetPath, null, $"the asset's Path '{key}' disagrees with its location; expected {authored}/{key}.asset");

                if (byKey.ContainsKey(key))
                {
                    if (!losers.TryGetValue(key, out var list)) losers[key] = list = new List<string>();
                    list.Add(assetPath);
                    continue;
                }
                byKey.Add(key, (assetPath, !isAuthored && SourceGone(ctx, key), UsesHits(asset)));
            }
            foreach (var pair in losers.OrderBy(p => p.Key, StringComparer.Ordinal))
                ctx.Report.Warn(RoIssueCode.EffectKeyDuplicate, pair.Key, null,
                    $"the key is held by {byKey[pair.Key].asset} (kept) and {string.Join(", ", pair.Value)} (ignored)");

            var index = ScriptableObject.CreateInstance<EffectCatalogIndex>();
            index.name = "_index";
            index.Keys = byKey.Keys.ToArray();
            index.Assets = byKey.Values.Select(v => new EffectAssetRef { Guid = AssetDatabase.AssetPathToGUID(v.asset) }).ToArray();
            index.SourceMissing = byKey.Values.Select(v => v.missing).ToArray();
            index.UsesHits = byKey.Values.Select(v => v.usesHits).ToArray();

            var status = ctx.Writer.UpsertObject(indexPath, index);
            var written = ctx.Writer.Load<EffectCatalogIndex>(indexPath);
            ctx.EffectsConverted = true;

            var ledger = ctx.Ledger(RoEffectSpriteEntryConverter.LedgerCategory);
            ledger.Record(new RoLedgerEntry { Source = path.Canonical, SourceHash = Fingerprint(written), Rules = RulesVersion, Outputs = new[] { indexPath } }, ctx.Report);
            return new RoResult<UnityEngine.Object>(status, written);
        }

        /// <summary>
        /// Os assets de efeito das pastas, achados pelos arquivos no disco e ordenados. Não usa <c>FindAssets("t:EffectAsset")</c>:
        /// o índice de busca do Unity pode estar incompleto e fazia o rebuild perder mais de mil entradas existentes.
        /// </summary>
        public static List<string> EffectAssetPaths(params string[] folders)
        {
            var paths = folders.Where(AssetDatabase.IsValidFolder)
                .SelectMany(f => System.IO.Directory.GetFiles(f, "*.asset", System.IO.SearchOption.AllDirectories))
                .Select(f => f.Replace('\\', '/'))
                .Where(p => AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(EffectAsset))
                .Distinct()
                .ToList();
            paths.Sort(StringComparer.Ordinal);
            return paths;
        }

        // Procedural cuja família tem um objeto por golpe, ou parte por dados com uma cópia por golpe (D46, D47).
        static bool UsesHits(EffectAsset asset)
        {
            switch (asset.Kind)
            {
                case EffectKind.Procedural:
                    return asset.Authored != null && EffectProcedures.TryGet(asset.Authored.Procedure, out var procedure) && procedure.UsesHitsOf(asset);
                case EffectKind.Part:
                case EffectKind.Ring:
                case EffectKind.Spr:
                    return asset.Row != null && asset.Row.Duplicate == -1;
                default:
                    return false;
            }
        }

        // Existence only, through the importer's source; a key that is no source path (an authored or odd key) counts as present.
        // As chaves de linhas importadas parecem caminhos, mas não são arquivos dos dados do client.
        static bool SourceGone(RoImportContext ctx, string key) =>
            !key.StartsWith(ImportedKeyPrefix, StringComparison.Ordinal)
            && RoPath.TryParse(key, out var source) && !ctx.Source.TryGetFile(source, out _);

        static string Fingerprint(EffectCatalogIndex index)
        {
            var text = string.Join("\n", index.Keys.Select((k, i) => k + "\t" + index.Assets[i].Guid + "\t" + (index.SourceMissing[i] ? "1" : "0") + "\t" + (index.UsesHits[i] ? "1" : "0")));
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return string.Concat(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }
    }
}
