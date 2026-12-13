using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Output;

namespace Uninarok.RoImport.Editor.ClientData
{
    /// <summary>
    /// Layout Addressables dos dados do cliente (SPEC-0021 FR-9, plano §4.1): o grupo <see cref="ClientDataKeys.Group"/> com uma
    /// <b>entrada de pasta</b>, <c>&lt;Data root&gt;/Client</c>, endereçada pelo caminho no projeto, de modo que cada asset é
    /// endereçável pelo próprio caminho (<see cref="ClientDataKeys"/>). Só cria o que falta: uma segunda execução não muda nada.
    /// </summary>
    public static class RoClientDataAddressables
    {
        const string FolderName = "Client";

        /// <summary>Caminho no projeto da pasta dos dados do cliente para estas raízes.</summary>
        public static string Folder(RoOutputRoots roots) => roots.Data.TrimEnd('/') + "/" + FolderName;

        /// <summary>Cria o grupo, a pasta e a entrada que faltarem. Devolve o número de mudanças no Addressables: 0 na segunda execução.</summary>
        public static int Ensure(AddressableAssetSettings settings, RoOutputRoots roots)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            int changes = 0;

            var group = settings.FindGroup(ClientDataKeys.Group);
            if (group == null)
            {
                group = settings.CreateGroup(ClientDataKeys.Group, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                changes++;
            }

            string folder = Folder(roots);
            CreateFolder(folder);
            string guid = AssetDatabase.AssetPathToGUID(folder);
            var entry = settings.FindAssetEntry(guid);
            if (entry == null || entry.parentGroup != group)
            {
                entry = settings.CreateOrMoveEntry(guid, group, false, false);
                changes++;
            }
            if (entry.address != folder)
            {
                entry.SetAddress(folder, false);
                changes++;
            }

            if (changes > 0)
            {
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
                AssetDatabase.SaveAssets();
            }
            return changes;
        }

        static void CreateFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) CreateFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
