using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Catalog.Lua;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Editor.Writing;

namespace Uninarok.RoImport.Editor.ClientData
{
    /// <summary>
    /// SPEC-0021 FR-7, plano §4.2: gera o <see cref="ClientTitleTable"/> a partir da <c>datainfo/titletable_ptbr.lub</c> do
    /// cliente (global <c>title_tbl</c>, <c>[id] = "título"</c>, strings em Cp1252). Uma segunda execução não muda o asset.
    /// </summary>
    public static class RoClientTitleImporter
    {
        const string Tag = "[RoClientTitles] ";
        const string File = RoCatalogTables.TablesFolder + "datainfo/titletable_ptbr.lub";
        const string Global = "title_tbl";

        [MenuItem("Uninarok/RO Import/Client titles")]
        static void ImportClientTitles() => Run();

        /// <summary>Cria ou atualiza o asset e o layout Addressables. Sem a tabela, não grava nada e devolve null.</summary>
        public static ClientTitleTable Run(RoImportOptions options = null)
        {
            options = options ?? new RoImportOptions();
            var roots = options.Roots ?? new RoOutputRoots();
            var source = options.Source ?? new RoFolderSource(RoSourceLocation.Resolve());

            if (!TryRead(source, out var titles, out string reason))
            {
                Debug.LogWarning($"{Tag}{File}: {reason}; o asset é mantido como está.");
                return null;
            }

            var table = ScriptableObject.CreateInstance<ClientTitleTable>();
            table.Ids = new int[titles.Count];
            table.Titles = new string[titles.Count];
            int i = 0;
            foreach (var title in titles)
            {
                table.Ids[i] = title.Key;
                table.Titles[i] = title.Value;
                i++;
            }

            string path = RoClientDataAddressables.Folder(roots) + "/" + Path.GetFileName(ClientDataKeys.ClientTitles);
            var status = new RoAssetWriter(roots).UpsertObject(path, table);

            // Só o layout do projeto; outra pasta de saída não é a do jogo (como nas mensagens do cliente).
            if (options.Roots == null || options.CatalogAddressables != null)
                RoClientDataAddressables.Ensure(options.CatalogAddressables ?? RoCatalogAddressables.ProjectSettings(), roots);
            AssetDatabase.SaveAssets();

            Debug.Log($"{Tag}{titles.Count} títulos; {path}: {status}.");
            return AssetDatabase.LoadAssetAtPath<ClientTitleTable>(path);
        }

        // Os títulos saem ordenados por id, como o ClientTitleTable exige.
        static bool TryRead(IRoSource source, out SortedDictionary<int, string> titles, out string reason)
        {
            titles = null;
            var path = RoPath.Parse(File);
            if (!source.TryGetFile(path, out var file))
            {
                reason = "arquivo ausente";
                return false;
            }
            if (!RoLubReader.TryRead(path, file.ReadAllBytes(), RoLubEncoding.Cp1252, out string lua, out reason)) return false;
            if (!RoLuaReader.TryRead(lua, null, null, out var chunk, out reason)) return false;
            if (!chunk.TryGetTable(Global, out var tbl))
            {
                reason = $"sem a tabela '{Global}'";
                return false;
            }

            titles = new SortedDictionary<int, string>();
            foreach (var entry in tbl.Indexed)
                if (entry.Key >= 0 && entry.Key <= int.MaxValue && entry.Value.TryGetString(out string title) && title.Length > 0)
                    titles[(int)entry.Key] = title;
            if (titles.Count > 0) return true;
            reason = $"nenhum título em '{Global}'";
            return false;
        }
    }
}
