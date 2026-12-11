using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Uninarok.Audio;
using Uninarok.Audio.Editor;
using Uninarok.RoImport.Core.Audio;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Ui;

namespace Uninarok.RoImport.Editor.Audio
{
    /// <summary>
    /// Converte a música do cliente (PLAN-0016 4.2, D9; FR-1): lê o mp3nametable.txt, ajusta a importação dos mp3 de
    /// <c>Assets/Audio/BGM</c>, registra-os no grupo <c>audio-bgm</c> e grava o <see cref="MusicTable"/>. O único campo
    /// da tabela ajustado à mão, o <see cref="MusicTrack.Volume"/>, é mantido; rodar de novo sem mudanças não altera nada.
    /// </summary>
    public static class RoMusicConverter
    {
        const string BgmFolder = "Assets/Audio/BGM";
        const string TableFile = "mp3nametable.txt";
        const string TableAssetPath = "Assets/Data/Audio/MusicTable.asset";
        const float VorbisQuality = 0.7f;
        const string Tag = "[RoMusic] ";

        [MenuItem(SoundMenu.Root + "/Convert Music")]
        static void Convert()
        {
            // Sem tabela ou sem mp3, nada é alterado: não se esvazia uma tabela boa por causa de uma fonte ausente.
            var rows = ReadRows();
            if (rows == null) return;

            string[] mp3Paths = FindMp3Paths();
            if (mp3Paths.Length == 0)
            {
                Debug.LogWarning(Tag + "nenhum mp3 em " + BgmFolder + "; nada foi alterado");
                return;
            }

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.LogError(Tag + "o projeto não tem configuração do Addressables");
                return;
            }

            int reimported = ApplyImportSettings(mp3Paths);
            int entryChanges = SoundAddressables.EnsureMusic(settings, mp3Paths);
            bool tableWritten = WriteTable(rows, mp3Paths);

            Debug.Log(Tag + mp3Paths.Length + " faixas; " + reimported + " mp3 reimportados, " + entryChanges
                      + " mudanças no Addressables, tabela " + (tableWritten ? "gravada" : "sem mudanças"));
        }

        static IReadOnlyList<(string Map, string File)> ReadRows()
        {
            var source = new RoFolderSource(RoSourceLocation.Resolve());
            if (!RoPath.TryParse(TableFile, out var path) || !source.TryGetFile(path, out var file))
            {
                Debug.LogWarning(Tag + TableFile + " não encontrado em " + source.Root + "; nada foi alterado");
                return null;
            }

            var badLines = new List<string>();
            var rows = RoMp3NameTable.Parse(File.ReadAllText(file.DiskPath), badLines);
            if (badLines.Count > 0)
                Debug.LogWarning(Tag + badLines.Count + " linhas ruins em " + TableFile + ":\n" + string.Join("\n", badLines));
            return rows;
        }

        // Em ordem de nome, para a tabela sair igual a cada execução.
        static string[] FindMp3Paths()
        {
            if (!AssetDatabase.IsValidFolder(BgmFolder)) return Array.Empty<string>();
            return AssetDatabase.FindAssets("t:AudioClip", new[] { BgmFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p, StringComparer.Ordinal)
                .ToArray();
        }

        // Só reimporta o mp3 que está diferente do plano (D9). Devolve quantos reimportou.
        static int ApplyImportSettings(string[] mp3Paths)
        {
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in mp3Paths)
                {
                    if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;

                    var s = importer.defaultSampleSettings;
                    if (!importer.forceToMono && importer.loadInBackground
                        && s.loadType == AudioClipLoadType.Streaming
                        && s.compressionFormat == AudioCompressionFormat.Vorbis
                        && Mathf.Approximately(s.quality, VorbisQuality)
                        && !s.preloadAudioData)
                        continue;

                    importer.forceToMono = false;
                    importer.loadInBackground = true;
                    s.loadType = AudioClipLoadType.Streaming;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = VorbisQuality;
                    s.preloadAudioData = false;
                    importer.defaultSampleSettings = s;
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return changed;
        }

        // Devolve true quando criou ou mudou o asset.
        static bool WriteTable(IReadOnlyList<(string Map, string File)> rows, string[] mp3Paths)
        {
            var table = AssetDatabase.LoadAssetAtPath<MusicTable>(TableAssetPath);

            var volumes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            if (table != null && table.Tracks != null)
                foreach (var track in table.Tracks)
                    if (track.File != null) volumes[track.File] = track.Volume;

            var tracks = new MusicTrack[mp3Paths.Length];
            var indexByFile = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < mp3Paths.Length; i++)
            {
                string name = Path.GetFileName(mp3Paths[i]);
                tracks[i] = new MusicTrack
                {
                    File = name,
                    Clip = new AssetReferenceT<AudioClip>(AssetDatabase.AssetPathToGUID(mp3Paths[i])),
                    Volume = volumes.TryGetValue(name, out float volume) ? volume : 1f
                };
                indexByFile[name] = i;
            }

            var maps = new List<string>(rows.Count);
            var mapTracks = new List<int>(rows.Count);
            var missing = new List<string>();
            foreach (var row in rows)
            {
                if (!indexByFile.TryGetValue(row.File, out int index))
                {
                    missing.Add(row.Map + " -> " + row.File);
                    continue;
                }
                maps.Add(row.Map);
                mapTracks.Add(index);
            }
            if (missing.Count > 0)
                Debug.LogWarning(Tag + missing.Count + " mapas apontam para um mp3 ausente e ficam fora da tabela:\n"
                                 + string.Join("\n", missing));

            if (table != null && SameContent(table, tracks, maps, mapTracks)) return false;

            bool isNew = table == null;
            if (isNew) table = ScriptableObject.CreateInstance<MusicTable>();
            table.Tracks = tracks;
            table.Maps = maps.ToArray();
            table.MapTracks = mapTracks.ToArray();

            if (isNew) AssetDatabase.CreateAsset(table, TableAssetPath);
            else EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssetIfDirty(table);
            return true;
        }

        static bool SameContent(MusicTable table, MusicTrack[] tracks, List<string> maps, List<int> mapTracks)
        {
            if (table.Tracks == null || table.Maps == null || table.MapTracks == null) return false;
            if (table.Tracks.Length != tracks.Length) return false;
            for (int i = 0; i < tracks.Length; i++)
            {
                var old = table.Tracks[i];
                if (old.File != tracks[i].File || old.Volume != tracks[i].Volume
                    || old.Clip?.AssetGUID != tracks[i].Clip.AssetGUID)
                    return false;
            }
            return table.Maps.SequenceEqual(maps) && table.MapTracks.SequenceEqual(mapTracks);
        }
    }
}
