using System.IO;
using UnityEditor;
using UnityEngine;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Editor.Writing;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Editor.ClientData
{
    /// <summary>
    /// SPEC-0021 FR-9, FR-13, FR-14, plano §4.1: gera o <see cref="ClientMessageTable"/> a partir do msgstringtable_ml.csv
    /// do cliente, lido com System.IO (mesma exceção do PLAN-0014 D8). O id de mensagem do servidor é o índice (base 0) da
    /// linha; o texto é o pt, ou o en quando o pt está vazio. Uma segunda execução não muda o asset.
    /// </summary>
    public static class RoClientMessageImporter
    {
        const string Tag = "[RoClientMessages] ";

        [MenuItem("Uninarok/RO Import/Client messages")]
        static void ImportClientMessages() => Run();

        /// <summary>Cria ou atualiza o asset e o layout Addressables. Sem o CSV, não grava nada e devolve null.</summary>
        public static ClientMessageTable Run(RoImportOptions options = null)
        {
            options = options ?? new RoImportOptions();
            var roots = options.Roots ?? new RoOutputRoots();
            string dataRoot = (options.Source as RoFolderSource)?.Root ?? RoSourceLocation.Resolve();

            var log = new RoSkillDecodeLog();
            bool read = RoMsgStringTable.TryReadAll(Path.Combine(dataRoot, RoMsgStringTable.FileName), log, out var rows);
            foreach (string file in log.MissingFiles) Debug.LogWarning(Tag + "ausente: " + file);
            foreach (string entry in log.UndecodableEntries) Debug.LogWarning(Tag + "não decodificável: " + entry);
            if (!read)
            {
                Debug.LogWarning(Tag + RoMsgStringTable.FileName + " sem linhas para importar; o asset é mantido como está.");
                return null;
            }

            var table = ScriptableObject.CreateInstance<ClientMessageTable>();
            table.Keys = new string[rows.Count];
            table.Texts = new string[rows.Count];
            int filled = 0;
            for (int id = 0; id < rows.Count; id++)
            {
                string[] texts = rows[id].Texts;
                string text = texts[(int)SkillLanguage.PtBr];
                if (text.Length == 0) text = texts[(int)SkillLanguage.EnUs];
                table.Keys[id] = rows[id].Key;
                table.Texts[id] = text;
                if (text.Length > 0) filled++;
            }

            string path = RoClientDataAddressables.Folder(roots) + "/" + Path.GetFileName(ClientDataKeys.ClientMessages);
            var status = new RoAssetWriter(roots).UpsertObject(path, table);

            // Só o layout do projeto; outra pasta de saída não é a do jogo (como nos dados de skill).
            if (options.Roots == null || options.CatalogAddressables != null)
                RoClientDataAddressables.Ensure(options.CatalogAddressables ?? RoCatalogAddressables.ProjectSettings(), roots);
            AssetDatabase.SaveAssets();

            Debug.Log($"{Tag}{filled} textos em {rows.Count} ids; {path}: {status}.");
            return AssetDatabase.LoadAssetAtPath<ClientMessageTable>(path);
        }
    }
}
