using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Imaging;
using Uninarok.RoImport.Core.Output;

namespace Uninarok.RoImport.Editor.ClientData
{
    /// <summary>
    /// Layout Addressables dos dados do cliente (SPEC-0021 FR-9, plano §4.1): o grupo <see cref="ClientDataKeys.Group"/> com uma
    /// <b>entrada de pasta</b>, <c>&lt;Data root&gt;/Client</c>, endereçada pelo caminho no projeto, de modo que cada asset é
    /// endereçável pelo próprio caminho (<see cref="ClientDataKeys"/>). Os ícones de item (plano §4.2, D8) têm o grupo
    /// <c>client-item-icons</c>, com a pasta deles como entrada, quando ela já existe; as ilustrações (SPEC-0026 FR-9) seguem o
    /// mesmo desenho no grupo <c>client-item-illustrations</c>.
    /// Só cria o que falta: uma segunda execução não muda nada.
    /// </summary>
    public static class RoClientDataAddressables
    {
        const string FolderName = "Client";
        const string IconGroup = "client-item-icons";
        const string IllustrationGroup = "client-item-illustrations";

        /// <summary>Caminho no projeto da pasta dos dados do cliente para estas raízes.</summary>
        public static string Folder(RoOutputRoots roots) => roots.Data.TrimEnd('/') + "/" + FolderName;

        /// <summary>Caminho no projeto da pasta dos ícones de item para estas raízes (espelho de <c>texture/유저인터페이스/item</c>).</summary>
        internal static string ItemIconFolder(RoOutputRoots roots) => roots.Art.TrimEnd('/') + "/" + RoTextureUsageRules.UiFolder + "item";

        /// <summary>Caminho no projeto da pasta das ilustrações de item (espelho de <c>texture/유저인터페이스/collection</c>).</summary>
        internal static string ItemIllustrationFolder(RoOutputRoots roots) =>
            roots.Art.TrimEnd('/') + "/" + RoTextureUsageRules.UiFolder + "collection";

        /// <summary>Cria os grupos, a pasta e as entradas que faltarem. Devolve o número de mudanças no Addressables: 0 na segunda execução.</summary>
        public static int Ensure(AddressableAssetSettings settings, RoOutputRoots roots)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            int changes = 0;

            string folder = Folder(roots);
            CreateFolder(folder);
            changes += EnsureEntry(settings, ClientDataKeys.Group, folder);
            // A pasta dos ícones é escrita pelo importador de itens; sem ela só o grupo é criado.
            changes += EnsureEntry(settings, IconGroup, ItemIconFolder(roots));
            changes += EnsureEntry(settings, IllustrationGroup, ItemIllustrationFolder(roots));

            if (changes > 0)
            {
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
                AssetDatabase.SaveAssets();
            }
            return changes;
        }

        static int EnsureEntry(AddressableAssetSettings settings, string groupName, string folder)
        {
            int changes = 0;
            var group = settings.FindGroup(groupName);
            if (group == null)
            {
                group = settings.CreateGroup(groupName, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                changes++;
            }

            if (!AssetDatabase.IsValidFolder(folder)) return changes;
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
            return changes;
        }

        internal static void CreateFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) CreateFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
