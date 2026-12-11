using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, FR-11, plan 4.4 and D4: the Addressables layout of the audio content. Wavs go to "audio" (one bundle each, so
    // a cue unloads its clips), cues, catalog and settings go to "audio-data". Only what is missing is created; existing
    // groups and entries are never changed. Os mp3 de música vão para "audio-bgm" (SPEC-0016 FR-1, plano 3 e 4.2).
    public static class SoundAddressables
    {
        public const string ClipGroup = "audio", DataGroup = "audio-data", MusicGroup = "audio-bgm";

        static readonly string[] DataFolders = { "Assets/Settings/Audio", "Assets/Data/Audio" };

        // Returns the number of changes: 0 on a second run.
        public static int Ensure(AddressableAssetSettings settings, IEnumerable<string> wavPaths, IEnumerable<string> cuePaths)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            int changes = 0;
            var clips = FindOrCreateGroup(settings, ClipGroup, true, ref changes);
            var data = FindOrCreateGroup(settings, DataGroup, false, ref changes);

            if (wavPaths != null)
                foreach (string path in wavPaths)
                    changes += AddMissing(settings, clips, path);
            if (cuePaths != null)
                foreach (string path in cuePaths)
                    changes += AddMissing(settings, data, path);
            foreach (string folder in DataFolders)
                changes += AddMissing(settings, data, folder);

            Save(settings, changes);
            return changes;
        }

        // Grupo local com um bundle por mp3, para cada faixa carregar e descarregar sozinha. Devolve o número de mudanças.
        public static int EnsureMusic(AddressableAssetSettings settings, IEnumerable<string> mp3Paths)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            int changes = 0;
            var music = FindOrCreateGroup(settings, MusicGroup, true, ref changes);

            if (mp3Paths != null)
                foreach (string path in mp3Paths)
                    changes += AddMissing(settings, music, path);

            Save(settings, changes);
            return changes;
        }

        static void Save(AddressableAssetSettings settings, int changes)
        {
            if (changes == 0) return;
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
        }

        static AddressableAssetGroup FindOrCreateGroup(AddressableAssetSettings settings, string name, bool packSeparately, ref int changes)
        {
            var group = settings.FindGroup(name);
            if (group != null) return group;

            group = settings.CreateGroup(name, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
            schema.IncludeInBuild = true;
            schema.BundleMode = packSeparately
                ? BundledAssetGroupSchema.BundlePackingMode.PackSeparately
                : BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            changes++;
            return group;
        }

        // An entry whose address is the project path, only when the asset exists and has no entry in any group yet.
        static int AddMissing(AddressableAssetSettings settings, AddressableAssetGroup group, string path)
        {
            if (string.IsNullOrEmpty(path)) return 0;
            // Sem a opção, um asset recém-apagado ainda devolve o GUID e ganharia uma entrada morta.
            string guid = AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets);
            if (string.IsNullOrEmpty(guid)) return 0;
            if (settings.FindAssetEntry(guid) != null) return 0;
            var entry = settings.CreateOrMoveEntry(guid, group, false, false);
            if (entry == null) return 0;
            entry.SetAddress(path, false);
            return 1;
        }
    }
}
