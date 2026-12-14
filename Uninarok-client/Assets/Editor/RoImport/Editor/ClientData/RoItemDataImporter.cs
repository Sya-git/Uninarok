using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Uninarok.ClientData;
using Uninarok.RoImport.Core;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Imaging;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Editor.Writing;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.ClientData
{
    /// <summary>
    /// SPEC-0021 FR-9, FR-13, plano §4.2: gera o <see cref="ItemTableAsset"/> a partir do <c>iteminfo_new.lub</c> da pasta
    /// <c>System</c> do cliente, no idioma das configurações de importação (português por padrão). Os registros saem ordenados
    /// por id, como o <see cref="ItemDatabase"/> exige. Os ícones (<c>texture/유저인터페이스/item/&lt;recurso&gt;.bmp</c>) são
    /// convertidos em lotes como sprites de interface, numa pasta que é entrada do grupo Addressables de ícones. As
    /// ilustrações (<c>texture/유저인터페이스/collection/&lt;recurso&gt;.bmp</c>, SPEC-0026 FR-9) seguem o mesmo caminho, no grupo
    /// delas, e as linhas de descrição saem com as cores <c>^RRGGBB</c> já em rich text. Uma segunda execução não muda o asset.
    /// </summary>
    public static class RoItemDataImporter
    {
        const string Tag = "[RoItemData] ";
        const string IconSource = RoTextureUsageRules.UiFolder + "item/";
        const string IllustrationSource = RoTextureUsageRules.UiFolder + "collection/";

        [MenuItem("Uninarok/RO Import/Item data")]
        static void ImportItemData() => Run();

        /// <summary>Cria ou atualiza o asset e o layout Addressables. Sem a tabela de itens ou com o lote cancelado, não grava a tabela e devolve null.</summary>
        public static ItemTableAsset Run(RoImportOptions options = null)
        {
            options = options ?? new RoImportOptions();
            var report = new RoReport();
            using (var session = new RoImportApi.Session(options, report))
            {
                var roots = session.Context.Roots;
                var system = options.SystemSource;
                if (system == null)
                {
                    string folder = RoSourceLocation.ResolveSystem();
                    if (Directory.Exists(folder)) system = new RoFolderSource(folder);
                }
                var language = RoImportSettings.LanguageFor(options);

                var items = RoCatalogTables.Load(session.Context.Source, system, RoCatalogNeeds.Items, language, new RoReport()).Items;
                if (items == null || items.Count == 0)
                {
                    Debug.LogWarning(Tag + RoItemTable.FileName(language) + " sem itens para importar; o asset é mantido como está.");
                    return null;
                }

                var records = new ItemTableAsset.Record[items.Count];
                var icons = new ImageSet(IconSource, "ícones");
                var illustrations = new ImageSet(IllustrationSource, "ilustrações");
                // As linhas se repetem muito entre itens: cada uma é convertida uma vez.
                var converted = new Dictionary<string, string>(StringComparer.Ordinal);
                int unnamed = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    // ItemIds é crescente, então os registros já saem ordenados.
                    int id = items.ItemIds[i];
                    items.TryGet(id, out var info);
                    if (info.IdentifiedName == null) unnamed++;
                    records[i] = new ItemTableAsset.Record
                    {
                        Id = (uint)id,
                        Name = info.IdentifiedName ?? string.Empty,
                        UnidentifiedName = info.UnidentifiedName ?? string.Empty,
                        Slots = info.SlotCount,
                        // Por ora índices nos Paths de cada conjunto; viram índices em Icons e Illustrations depois da conversão.
                        Icon = icons.Add(info.IdentifiedResource),
                        UnidentifiedIcon = icons.Add(info.UnidentifiedResource),
                        Illustration = illustrations.Add(info.IdentifiedResource),
                        UnidentifiedIllustration = illustrations.Add(info.UnidentifiedResource),
                        Description = RichText(info.IdentifiedDescription, converted),
                        UnidentifiedDescription = RichText(info.UnidentifiedDescription, converted),
                    };
                }
                if (unnamed > 0) Debug.LogWarning($"{Tag}{unnamed} itens sem identifiedDisplayName.");

                // As pastas precisam existir no AssetDatabase antes do primeiro lote.
                RoClientDataAddressables.CreateFolder(RoClientDataAddressables.ItemIconFolder(roots));
                RoClientDataAddressables.CreateFolder(RoClientDataAddressables.ItemIllustrationFolder(roots));
                if (!ConvertImages(session, options.ShowProgress, icons) || !ConvertImages(session, options.ShowProgress, illustrations))
                {
                    Debug.LogWarning(Tag + "importação cancelada; a tabela é mantida como está. Rodar de novo continua de onde parou.");
                    return null;
                }

                // O asset só é criado aqui: a descarga de assets não usados entre os lotes destruiria um ainda não salvo.
                var table = ScriptableObject.CreateInstance<ItemTableAsset>();
                table.Records = records;
                table.Icons = Reference(icons, roots, out int[] icon);
                table.Illustrations = Reference(illustrations, roots, out int[] illustration);
                for (int i = 0; i < records.Length; i++)
                {
                    ref var record = ref records[i];
                    if (record.Icon >= 0) record.Icon = icon[record.Icon];
                    if (record.UnidentifiedIcon >= 0) record.UnidentifiedIcon = icon[record.UnidentifiedIcon];
                    if (record.Illustration >= 0) record.Illustration = illustration[record.Illustration];
                    if (record.UnidentifiedIllustration >= 0) record.UnidentifiedIllustration = illustration[record.UnidentifiedIllustration];
                }
                int iconCount = table.Icons.Length;
                int illustrationCount = table.Illustrations.Length;

                string path = RoClientDataAddressables.Folder(roots) + "/" + Path.GetFileName(ClientDataKeys.ItemTable);
                var status = session.Context.Writer.UpsertObject(path, table);

                // Só o layout do projeto; outra pasta de saída não é a do jogo (como nas mensagens do cliente).
                if (options.Roots == null || options.CatalogAddressables != null)
                    RoClientDataAddressables.Ensure(options.CatalogAddressables ?? RoCatalogAddressables.ProjectSettings(), roots);
                AssetDatabase.SaveAssets();

                Summarize(report, icons, illustrations);
                Debug.Log($"{Tag}{items.Count} itens, {iconCount} ícones ({icons.Missing.Count} ausentes), " +
                    $"{illustrationCount} ilustrações ({illustrations.Missing.Count} ausentes); {path}: {status}.");
                return AssetDatabase.LoadAssetAtPath<ItemTableAsset>(path);
            }
        }

        static string[] RichText(IReadOnlyList<string> lines, Dictionary<string, string> converted)
        {
            var result = new string[lines.Count];
            for (int i = 0; i < result.Length; i++)
            {
                if (!converted.TryGetValue(lines[i], out result[i]))
                    converted.Add(lines[i], result[i] = RoColorCodes.ToRichText(lines[i]));
            }
            return result;
        }

        /// <summary>Os recursos de imagem distintos de uma pasta de origem, na ordem em que aparecem na tabela.</summary>
        sealed class ImageSet
        {
            readonly Dictionary<string, int> _indices = new Dictionary<string, int>(StringComparer.Ordinal);

            public ImageSet(string source, string label)
            {
                Source = source;
                Label = label;
            }

            public readonly string Source;
            // Nome no plural, para as mensagens.
            public readonly string Label;

            public readonly List<string> Names = new List<string>();
            public readonly List<RoPath> Paths = new List<RoPath>();
            public readonly List<string> Missing = new List<string>();

            /// <summary>O índice do recurso; -1 sem recurso. Nomes que só diferem em caixa são o mesmo arquivo.</summary>
            public int Add(string resource)
            {
                if (string.IsNullOrEmpty(resource)) return -1;
                bool valid = RoPath.TryParse(Source + resource + ".bmp", out var path);
                string key = valid ? path.Canonical : resource;
                if (_indices.TryGetValue(key, out int index)) return index;
                index = Paths.Count;
                _indices.Add(key, index);
                Names.Add(resource);
                Paths.Add(valid ? path : default);
                return index;
            }
        }

        // Converte as imagens de um conjunto em lotes; cada lote é importado e salvo (ledger incluído) antes do próximo, então uma execução
        // interrompida continua de onde parou. Os ausentes e os que falham ficam com o caminho vazio. False: cancelado.
        static bool ConvertImages(RoImportApi.Session session, bool showProgress, ImageSet images)
        {
            var ctx = session.Context;
            int count = images.Paths.Count;
            EditorApplication.LockReloadAssemblies();
            try
            {
                for (int start = 0; start < count; start += RoBatch.ChunkSize)
                {
                    if (showProgress && EditorUtility.DisplayCancelableProgressBar(
                            "Imagens de item", $"{images.Label}: {start} / {count}", (float)start / count))
                        return false;

                    ctx.Writer.BeginBatch();
                    try
                    {
                        int end = Math.Min(start + RoBatch.ChunkSize, count);
                        for (int i = start; i < end; i++)
                        {
                            var path = images.Paths[i];
                            if (path.IsEmpty || !ctx.Source.TryGetFile(path, out _))
                            {
                                images.Missing.Add(images.Names[i]);
                                images.Paths[i] = default;
                            }
                            else if (ctx.Texture(path).Status == RoStatus.Failed)
                            {
                                images.Paths[i] = default;
                            }
                        }
                    }
                    finally
                    {
                        ctx.Writer.EndBatch();
                    }
                    session.Save();
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    Debug.Log($"{Tag}{images.Label}: {Math.Min(start + RoBatch.ChunkSize, count)} / {count}.");
                }
                return true;
            }
            finally
            {
                if (showProgress) EditorUtility.ClearProgressBar();
                EditorApplication.UnlockReloadAssemblies();
            }
        }

        // Devolve as referências e, em final, o índice da referência de cada recurso (-1: sem imagem).
        static AssetReferenceSprite[] Reference(ImageSet images, RoOutputRoots roots, out int[] final)
        {
            var references = new List<AssetReferenceSprite>();
            final = new int[images.Paths.Count];
            for (int i = 0; i < final.Length; i++)
            {
                final[i] = -1;
                if (images.Paths[i].IsEmpty) continue;
                string output = RoOutputPaths.Texture(roots, images.Paths[i]);
                if (!(AssetImporter.GetAtPath(output) is TextureImporter importer) || importer.textureType != TextureImporterType.Sprite)
                {
                    Debug.LogWarning($"{Tag}{output} não foi importado como sprite; fica sem referência.");
                    continue;
                }
                final[i] = references.Count;
                references.Add(new AssetReferenceSprite(AssetDatabase.AssetPathToGUID(output)));
            }
            return references.ToArray();
        }

        // Um resumo só: os recursos ausentes por nome, e os problemas de conversão do relatório.
        static void Summarize(RoReport report, params ImageSet[] sets)
        {
            foreach (var images in sets)
                if (images.Missing.Count > 0)
                    Debug.LogWarning($"{Tag}{images.Missing.Count} {images.Label} ausentes em {images.Source}:\n{string.Join("\n", images.Missing)}");
            if (report.Issues.Count > 0) Debug.LogWarning(Tag + report.Summarize());
        }
    }
}
