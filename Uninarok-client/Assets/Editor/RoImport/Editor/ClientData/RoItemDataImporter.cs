using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Editor.Writing;

namespace Uninarok.RoImport.Editor.ClientData
{
    /// <summary>
    /// SPEC-0021 FR-9, FR-13, plano §4.2: gera o <see cref="ItemTableAsset"/> a partir do <c>iteminfo_new.lub</c> da pasta
    /// <c>System</c> do cliente, no idioma das configurações de importação (português por padrão). Os registros saem ordenados
    /// por id, como o <see cref="ItemDatabase"/> exige. Uma segunda execução não muda o asset.
    /// </summary>
    public static class RoItemDataImporter
    {
        const string Tag = "[RoItemData] ";

        [MenuItem("Uninarok/RO Import/Item data")]
        static void ImportItemData() => Run();

        /// <summary>Cria ou atualiza o asset e o layout Addressables. Sem a tabela de itens, não grava nada e devolve null.</summary>
        public static ItemTableAsset Run(RoImportOptions options = null)
        {
            options = options ?? new RoImportOptions();
            var roots = options.Roots ?? new RoOutputRoots();
            var data = options.Source ?? new RoFolderSource(RoSourceLocation.Resolve());
            var system = options.SystemSource;
            if (system == null)
            {
                string folder = RoSourceLocation.ResolveSystem();
                if (Directory.Exists(folder)) system = new RoFolderSource(folder);
            }
            var language = RoImportSettings.LanguageFor(options);

            var items = RoCatalogTables.Load(data, system, RoCatalogNeeds.Items, language, new RoReport()).Items;
            if (items == null || items.Count == 0)
            {
                Debug.LogWarning(Tag + RoItemTable.FileName(language) + " sem itens para importar; o asset é mantido como está.");
                return null;
            }

            var table = ScriptableObject.CreateInstance<ItemTableAsset>();
            table.Records = new ItemTableAsset.Record[items.Count];
            table.Icons = Array.Empty<AssetReferenceSprite>();
            int unnamed = 0;
            for (int i = 0; i < items.Count; i++)
            {
                // ItemIds é crescente, então os registros já saem ordenados.
                int id = items.ItemIds[i];
                items.TryGet(id, out var info);
                if (info.IdentifiedName == null) unnamed++;
                table.Records[i] = new ItemTableAsset.Record
                {
                    Id = (uint)id,
                    Name = info.IdentifiedName ?? string.Empty,
                    UnidentifiedName = info.UnidentifiedName ?? string.Empty,
                    Slots = info.SlotCount,
                    Icon = -1,
                    UnidentifiedIcon = -1,
                };
            }
            if (unnamed > 0) Debug.LogWarning($"{Tag}{unnamed} itens sem identifiedDisplayName.");

            string path = RoClientDataAddressables.Folder(roots) + "/" + Path.GetFileName(ClientDataKeys.ItemTable);
            var status = new RoAssetWriter(roots).UpsertObject(path, table);

            // Só o layout do projeto; outra pasta de saída não é a do jogo (como nas mensagens do cliente).
            if (options.Roots == null || options.CatalogAddressables != null)
                RoClientDataAddressables.Ensure(options.CatalogAddressables ?? RoCatalogAddressables.ProjectSettings(), roots);
            AssetDatabase.SaveAssets();

            Debug.Log($"{Tag}{items.Count} itens; {path}: {status}.");
            return AssetDatabase.LoadAssetAtPath<ItemTableAsset>(path);
        }
    }
}
