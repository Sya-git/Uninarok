using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Editor.Effects
{
    /// <summary>
    /// SPEC-0012 FR-12, FR-14 (PLAN-0012 4.13, 4.15): monta em memória o <see cref="EffectAsset"/> de uma linha do
    /// <c>effects.txt</c>. O asset não é escrito aqui: quem chama grava, registra no próprio ledger e atualiza o índice.
    /// As texturas citadas são convertidas por <see cref="RoImportContext.EffectTexture"/>, como em qualquer efeito.
    /// </summary>
    public static class RoEffectRowAssets
    {
        const int ShortRevisionLength = 7;

        /// <summary>Uma textura ausente ou ilegível vira o placeholder e um <see cref="RoIssueCode.TextureMissing"/> (ou o código da falha).</summary>
        public static EffectAsset Build(RoImportContext ctx, RoEffectRow row, string sourceRevision, RoReport report)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (row == null) throw new ArgumentNullException(nameof(row));
            if (report == null) throw new ArgumentNullException(nameof(report));

            var asset = ScriptableObject.CreateInstance<EffectAsset>();
            asset.Path = RoEffectRowParser.KeyFor(row);
            asset.Kind = KindOf(row.Kind);

            var sources = new List<string>();
            var doubtful = new List<string> { $"valor: rustnarok {Short(sourceRevision)}, a verificar" };

            if (row.Kind == RoEffectRowKind.Quake)
            {
                asset.Shake = new EffectShakeData { DelayMs = row.DelayMs, DurationMs = row.DurationMs };
                asset.Length = (row.DelayMs + row.DurationMs) / 1000f;
            }
            else
            {
                // O comprimento das partes depende dos golpes e da semente: quem toca o calcula.
                asset.Row = RoEffectRowParser.ToData(row, sources, doubtful);
                asset.Row.SourceRevision = sourceRevision;
            }

            asset.TextureNames = sources.ToArray();
            asset.Textures = new Texture2D[sources.Count];
            for (int i = 0; i < sources.Count; i++)
                asset.Textures[i] = TextureOf(ctx, sources[i], asset.Path, report);
            asset.Doubtful = doubtful.ToArray();
            return asset;
        }

        static EffectKind KindOf(RoEffectRowKind kind) => kind switch
        {
            RoEffectRowKind.Part => EffectKind.Part,
            RoEffectRowKind.Ring => EffectKind.Ring,
            RoEffectRowKind.Spr => EffectKind.Spr,
            _ => EffectKind.Shake,
        };

        static string Short(string revision)
        {
            if (string.IsNullOrEmpty(revision)) return "unknown";
            return revision.Length > ShortRevisionLength ? revision.Substring(0, ShortRevisionLength) : revision;
        }

        static Texture2D TextureOf(RoImportContext ctx, string source, string referrer, RoReport report)
        {
            if (!RoPath.TryParse(source, out var path))
            {
                report.Warn(RoIssueCode.TextureMissing, source, referrer, "not a valid texture path");
                return RoPlaceholders.MissingTexture(ctx).Value;
            }

            var result = ctx.EffectTexture(path, referrer);
            // O aviso nasce no relatório do contexto; um relatório diferente também precisa dele (repetido é ignorado).
            if (result.Status == RoStatus.Failed)
                report.Warn(result.Failure.Code, result.Failure.Item, referrer, result.Failure.Message);
            return result.Value;
        }
    }
}
