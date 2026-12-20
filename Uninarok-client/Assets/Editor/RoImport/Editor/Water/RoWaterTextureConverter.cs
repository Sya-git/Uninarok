using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Imaging;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Ledger;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Editor.Water
{
    /// <summary>
    /// Os 32 quadros de um tipo de água (<c>texture/워터/water{tipo}{NN}.jpg</c>, NN de 00 a 31) viram um
    /// <c>Texture2DArray</c> por tipo (PLAN-0006 4.10; SPEC-0006 FR-32). A leitura é do <see cref="RoImageReader"/> (GRF e
    /// codec do PLAN-0002), sem parsing próprio. Alcançado por <see cref="RoImportContext.WaterTexture"/>, que o memoiza.
    /// O ledger guarda, por tipo, o hash dos 32 arquivos como dependências.
    /// </summary>
    public static class RoWaterTextureConverter
    {
        public const string Category = "watertexture";

        /// <summary>Versão das regras: sobe quando leitura, formato ou configuração do array mudam.</summary>
        public const int Rules = 1;

        public const int FrameCount = 32;
        public const int TypeCount = 10;

        /// <summary>A pasta dos quadros (<c>texture/워터</c>).</summary>
        public const string Folder = "texture/워터";

        /// <summary>O quadro <paramref name="frame"/> (0 a 31) do tipo: <c>texture/워터/water{tipo}{NN}.jpg</c>.</summary>
        public static RoPath Frame(int type, int frame) =>
            RoPath.Parse($"{Folder}/water{type}{frame:00}.jpg");

        /// <summary>Os 32 quadros do tipo, em ordem.</summary>
        public static IEnumerable<RoPath> Frames(int type)
        {
            for (int i = 0; i < FrameCount; i++) yield return Frame(type, i);
        }

        /// <summary>A fonte do ledger de um tipo: o prefixo comum dos quadros, sem número de quadro nem extensão.</summary>
        static RoPath LedgerSource(int type) => RoPath.Parse($"{Folder}/water{type}");

        internal static RoResult<Texture2DArray> ConvertType(RoImportContext ctx, int type, string referrer)
        {
            string item = LedgerSource(type).Canonical;
            if (type < 0 || type >= TypeCount)
                return Missing(ctx, item, referrer, $"water type {type} is outside 0 to {TypeCount - 1}");

            var files = new List<RoSourceFile>(FrameCount);
            var dependencies = new RoLedgerDependency[FrameCount];
            var combined = new StringBuilder();
            for (int i = 0; i < FrameCount; i++)
            {
                var path = Frame(type, i);
                if (!ctx.Source.TryGetFile(path, out var file))
                    return Missing(ctx, item, referrer, $"frame '{path.Canonical}' is missing; the type has no water texture");
                string hash = file.ContentHash();
                dependencies[i] = new RoLedgerDependency(path.Canonical, hash);
                combined.Append(hash).Append(';');
                files.Add(file);
            }

            string sourceHash = Sha256(combined.ToString());
            string output = RoOutputPaths.WaterTexture(ctx.Roots, type);
            var ledger = ctx.Ledger(Category);
            var source = LedgerSource(type);

            if (!ctx.Force && ledger.IsCurrent(source, sourceHash, Rules, ctx.Source, ctx.Writer))
            {
                var current = ctx.Writer.Load<Texture2DArray>(output);
                if (current != null) return RoResult<Texture2DArray>.Skipped(current);
            }

            var images = new RoImage[FrameCount];
            for (int i = 0; i < FrameCount; i++)
            {
                var path = Frame(type, i);
                if (!RoImageReader.TryRead(path, files[i].ReadAllBytes(), ctx.Png, out images[i], out string reason))
                    return Missing(ctx, item, referrer, $"frame '{path.Canonical}' is unreadable: {reason}");
                if (images[i].Width != images[0].Width || images[i].Height != images[0].Height)
                    return Missing(ctx, item, referrer,
                        $"frame '{path.Canonical}' is {images[i].Width} x {images[i].Height}, not {images[0].Width} x {images[0].Height}");
            }

            var fresh = Build(images, type);
            var status = Write(ctx, output, fresh);
            ledger.Record(new RoLedgerEntry
            {
                Source = item, SourceHash = sourceHash, Rules = Rules, Outputs = new[] { output }, Dependencies = dependencies,
            }, ctx.Report);
            return new RoResult<Texture2DArray>(status, ctx.Writer.Load<Texture2DArray>(output));
        }

        /// <summary>Um array RGBA32, sRGB, Repeat, bilinear, com mipmaps, um quadro por fatia na ordem NN. As linhas sobem (o Unity é de baixo para cima).</summary>
        static Texture2DArray Build(RoImage[] images, int type)
        {
            int w = images[0].Width, h = images[0].Height;
            var array = new Texture2DArray(w, h, FrameCount, TextureFormat.RGBA32, mipChain: true, linear: false)
            {
                name = "water" + type,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
            };
            var flipped = new byte[w * h * 4];
            for (int slice = 0; slice < FrameCount; slice++)
            {
                byte[] top = images[slice].Rgba32;
                for (int y = 0; y < h; y++)
                    Buffer.BlockCopy(top, (h - 1 - y) * w * 4, flipped, y * w * 4, w * 4);
                array.SetPixelData(flipped, 0, slice);
            }
            array.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return array;
        }

        /// <summary>Cria o asset ou, existindo, copia o conteúdo nele (o GUID fica: materiais por mapa o referenciam).</summary>
        static RoStatus Write(RoImportContext ctx, string output, Texture2DArray fresh)
        {
            var existing = ctx.Writer.Load<Texture2DArray>(output);
            if (existing == null) return ctx.Writer.UpsertObject(output, fresh);

            fresh.name = existing.name;
            EditorUtility.CopySerialized(fresh, existing);
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            if (!ctx.Writer.InBatch) AssetDatabase.SaveAssetIfDirty(existing);
            return RoStatus.Updated;
        }

        static RoResult<Texture2DArray> Missing(RoImportContext ctx, string item, string referrer, string message)
        {
            ctx.Report.Warn(RoIssueCode.WaterTextureMissing, item, referrer, message);
            return RoResult<Texture2DArray>.Failed(new RoIssue(RoIssueCode.WaterTextureMissing, item, referrer, message));
        }

        static string Sha256(string text)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
