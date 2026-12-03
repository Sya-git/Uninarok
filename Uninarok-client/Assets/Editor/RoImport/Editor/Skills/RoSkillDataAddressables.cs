using System;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using Uninarok.RoImport.Core.Output;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Editor.Skills
{
    /// <summary>
    /// The Addressables layout of the generated skill data (PLAN-0014 3, 4.6): the group <see cref="SkillDataKeys.Group"/> with one
    /// <b>folder entry</b>, <c>&lt;Data root&gt;/Skills</c>, addressed by its project path, so each asset is addressable by its own
    /// path (<see cref="SkillDataKeys"/>). Only what is missing is created, as for the audio data: a second run changes nothing.
    /// </summary>
    public static class RoSkillDataAddressables
    {
        /// <summary>The project path of the folder that holds the six assets for these roots.</summary>
        public static string Folder(RoOutputRoots roots) => roots.Data.TrimEnd('/') + "/" + RoSkillDataImporter.OutputFolder;

        /// <summary>Returns the number of changes: 0 on a second run. The folder must exist (the importer writes its assets first).</summary>
        public static int Ensure(AddressableAssetSettings settings, RoOutputRoots roots)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            int changes = 0;

            var group = settings.FindGroup(SkillDataKeys.Group);
            if (group == null)
            {
                group = settings.CreateGroup(SkillDataKeys.Group, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                changes++;
            }

            string folder = Folder(roots);
            string guid = AssetDatabase.AssetPathToGUID(folder);
            if (!string.IsNullOrEmpty(guid) && AssetDatabase.IsValidFolder(folder))
            {
                var entry = settings.FindAssetEntry(guid);
                if (entry == null || entry.parentGroup != group)
                {
                    entry = settings.CreateOrMoveEntry(guid, group, false, false);
                    changes++;
                }
                if (entry != null && entry.address != folder)
                {
                    entry.SetAddress(folder, false);
                    changes++;
                }
            }

            if (changes > 0)
            {
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
                AssetDatabase.SaveAssets();
            }
            return changes;
        }
    }
}
