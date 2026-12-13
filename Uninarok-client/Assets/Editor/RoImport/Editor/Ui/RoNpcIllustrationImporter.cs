using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0028 FR-7; PLAN-0028 4.7, D11, D16. Converte as ilustrações dos NPCs (com a chave de cor do Context.Texture) e as
    // registra no Addressables com o endereço pelo nome sem extensão. Uma imagem que falha fica fora do grupo, com aviso.
    public static class RoNpcIllustrationImporter
    {
        public const string IllustrationFolder = "texture/유저인터페이스/illust/";
        public const string Group = "NpcIllustrations";
        public const string AddressPrefix = "npc-illust/";

        const string Tag = "[NpcIllustrations] ";

        [MenuItem("Uninarok/RO Import/NPC illustrations")]
        static void ImportNpcIllustrations() => Run(showProgress: true);

        // Os arquivos a converter: os .bmp e .png direto na pasta, um por nome; o .bmp vence o .png de mesmo nome (D16).
        public static List<RoPath> SourceFiles(IRoSource source)
        {
            var byName = new SortedDictionary<string, RoPath>(StringComparer.Ordinal);
            foreach (var path in source.Enumerate(IllustrationFolder.TrimEnd('/')))
            {
                bool isBmp = path.Extension == RoImageReader.Bmp;
                if (!isBmp && path.Extension != RoImageReader.Png) continue;
                if (path.Canonical.IndexOf('/', IllustrationFolder.Length) >= 0) continue;   // subpasta: o nome não a distingue

                string name = path.FileNameWithoutExtension;
                if (isBmp || !byName.ContainsKey(name)) byName[name] = path;
            }

            return new List<RoPath>(byName.Values);
        }

        // Converte e registra; devolve o número de ilustrações registradas (ou convertidas, quando a saída não é a do projeto).
        // Cancelar na barra de progresso não registra nada; rodar de novo continua de onde parou.
        public static int Run(RoImportOptions options = null, bool showProgress = false)
        {
            options = options ?? new RoImportOptions();
            var report = new RoReport();
            var converted = new List<RoPath>();
            var roots = options.Roots ?? new RoOutputRoots();
            using (var session = new RoImportApi.Session(options, report))
            {
                var files = SourceFiles(session.Context.Source);
                if (files.Count == 0)
                {
                    Debug.LogWarning($"{Tag}nenhuma imagem em {IllustrationFolder}; nada foi alterado.");
                    return 0;
                }

                if (!Convert(session, files, converted, showProgress))
                {
                    Debug.LogWarning($"{Tag}importação cancelada; o grupo {Group} não foi alterado.");
                    return 0;
                }
            }

            // Outra pasta de saída (testes) só entra no Addressables quando as configurações são informadas.
            if (converted.Count > 0 && (options.Roots == null || options.CatalogAddressables != null))
                EnsureEntries(options.CatalogAddressables ?? AddressableAssetSettingsDefaultObject.GetSettings(true), roots, converted);

            Debug.Log($"{Tag}{converted.Count} ilustrações convertidas.");
            return converted.Count;
        }

        // Em lotes, como os ícones de item: são muitas imagens, e cada lote é importado e salvo (ledger incluído).
        static bool Convert(RoImportApi.Session session, List<RoPath> files, List<RoPath> converted, bool showProgress)
        {
            var context = session.Context;
            EditorApplication.LockReloadAssemblies();
            try
            {
                for (int start = 0; start < files.Count; start += RoBatch.ChunkSize)
                {
                    if (showProgress && EditorUtility.DisplayCancelableProgressBar(
                            "Ilustrações de NPC", $"{start} / {files.Count}", (float)start / files.Count))
                        return false;

                    context.Writer.BeginBatch();
                    try
                    {
                        int end = Math.Min(start + RoBatch.ChunkSize, files.Count);
                        for (int i = start; i < end; i++)
                        {
                            if (context.Texture(files[i]).Status == RoStatus.Failed)
                                Debug.LogWarning($"{Tag}imagem sem conversão: {files[i].Canonical}; fica fora do grupo.");
                            else
                                converted.Add(files[i]);
                        }
                    }
                    finally
                    {
                        context.Writer.EndBatch();
                    }

                    session.Save();
                    EditorUtility.UnloadUnusedAssetsImmediate();
                }

                return true;
            }
            finally
            {
                if (showProgress) EditorUtility.ClearProgressBar();
                EditorApplication.UnlockReloadAssemblies();
            }
        }

        // Um bundle por imagem, para liberar a ilustração descarregar a textura (D11). Só muda o que falta.
        static void EnsureEntries(AddressableAssetSettings settings, RoOutputRoots roots, List<RoPath> files)
        {
            bool changed = false;
            var group = settings.FindGroup(Group);
            if (group == null)
            {
                group = settings.CreateGroup(Group, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                var schema = group.GetSchema<BundledAssetGroupSchema>();
                schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
                schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
                changed = true;
            }

            foreach (var file in files)
            {
                string guid = AssetDatabase.AssetPathToGUID(RoOutputPaths.Texture(roots, file));
                string address = AddressPrefix + file.FileNameWithoutExtension;   // o caminho canônico já é minúsculo
                var entry = settings.FindAssetEntry(guid);
                if (entry == null || entry.parentGroup != group)
                {
                    entry = settings.CreateOrMoveEntry(guid, group, false, false);
                    changed = true;
                }
                if (entry.address != address)
                {
                    entry.SetAddress(address, false);
                    changed = true;
                }
            }

            if (!changed) return;
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
        }
    }
}
