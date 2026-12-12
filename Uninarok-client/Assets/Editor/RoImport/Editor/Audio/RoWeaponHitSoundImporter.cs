using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Uninarok.Audio;
using Uninarok.Audio.Editor;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Ui;

namespace Uninarok.RoImport.Editor.Audio
{
    /// <summary>
    /// Importa os sons de acerto por tipo de arma (SPEC-0017 FR-4, FR-5, FR-6; PLAN-0017 4.4): lê a
    /// <c>WeaponHitWaveNameTable</c> do cliente, resolve cada wav no <see cref="SoundCatalog"/> e grava o
    /// <see cref="WeaponHitSounds"/>. O que foi editado à mão é mantido; rodar de novo sem mudanças não altera nada.
    /// </summary>
    public static class RoWeaponHitSoundImporter
    {
        const string SettingsPath = "Assets/Settings/Audio/SoundSettings.asset";
        const string TablePath = "Assets/Settings/Audio/WeaponHitSounds.asset";
        const string FistCuePath = "Assets/Settings/Audio/HitFist.asset";
        const string BareSwingWav = "attack_fist.wav";
        const string Tag = "[RoWeaponHit] ";

        // A mão nua sorteia entre estes, no lugar do som que a tabela do cliente traz (plano D7).
        static readonly string[] FistWavs = { "_hit_fist1.wav", "_hit_fist2.wav", "_hit_fist3.wav", "_hit_fist4.wav" };

        [MenuItem(SoundMenu.Root + "/Import Weapon Hit Sounds")]
        static void Import()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError(Tag + SettingsPath + " não encontrado; nada foi alterado");
                return;
            }

            var catalog = settings.Catalog;
            if (catalog == null)
            {
                Debug.LogWarning(Tag + "SoundSettings sem catálogo (rode Sync Sounds); nada foi alterado");
                return;
            }

            // A tabela é lida antes de qualquer escrita: ilegível, nada é criado nem mudado.
            var rows = ReadRows();
            if (rows == null) return;

            var missing = new List<string>();
            var fist = FistCue(catalog, settings.DefaultCategory, missing);
            var table = AssetDatabase.LoadAssetAtPath<WeaponHitSounds>(TablePath);
            bool isNew = table == null;
            if (isNew) table = ScriptableObject.CreateInstance<WeaponHitSounds>();
            bool changed = Fill(table, rows, fist, catalog, missing);

            if (isNew) AssetDatabase.CreateAsset(table, TablePath);
            else if (changed) EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssetIfDirty(table);

            if (settings.WeaponHits == null)
            {
                settings.WeaponHits = table;
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssetIfDirty(settings);
            }

            if (missing.Count > 0)
                Debug.LogWarning(Tag + missing.Count + " wavs ausentes no catálogo de sons:\n" + string.Join("\n", missing));
            Debug.Log(Tag + "tabela " + (isNew ? "criada" : changed ? "atualizada" : "sem mudanças"));
        }

        // Null (com um aviso) quando o arquivo falta ou não dá para ler.
        static IReadOnlyList<(int Type, string Name, string Wav)> ReadRows()
        {
            var source = new RoFolderSource(RoSourceLocation.Resolve());
            var path = RoPath.Parse(RoCatalogTables.TablesFolder + "datainfo/" + RoViewIdTables.WeaponTableFile);
            string reason = "arquivo não encontrado";
            if (source.TryGetFile(path, out var file)
                && RoLubReader.TryRead(path, file.ReadAllBytes(), RoLubEncoding.Cp949, out string lua, out reason)
                && RoWeaponHitTable.TryRead(lua, out var rows, out reason))
                return rows;

            Debug.LogWarning(Tag + path + " em " + source.Root + ": " + reason + "; nada foi alterado");
            return null;
        }

        // A cue da mão nua é criada uma vez e nunca regravada. Sem nenhum wav de soco, não é criada.
        static SoundCue FistCue(SoundCatalog catalog, SoundCategory category, List<string> missing)
        {
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(FistCuePath);
            if (cue != null) return cue;

            var clips = new List<AssetReferenceT<AudioClip>>();
            foreach (string wav in FistWavs)
            {
                var found = Resolve(catalog, wav, missing);
                if (found == null || found.Clips == null) continue;
                foreach (var clip in found.Clips)
                    clips.Add(new AssetReferenceT<AudioClip>(clip.AssetGUID));
            }
            if (clips.Count == 0) return null;

            cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.Clips = clips.ToArray();
            cue.Category = category;
            AssetDatabase.CreateAsset(cue, FistCuePath);
            return cue;
        }

        // Devolve true quando alguma linha mudou.
        static bool Fill(WeaponHitSounds table, IReadOnlyList<(int Type, string Name, string Wav)> rows, SoundCue fist,
            SoundCatalog catalog, List<string> missing)
        {
            var oldRows = table.Rows == null ? new WeaponHitSounds.Row[0] : (WeaponHitSounds.Row[])table.Rows.Clone();
            var oldBareSwing = table.BareSwing;

            var byType = new Dictionary<int, (string Name, string Wav)>();
            foreach (var row in rows)
                byType[row.Type] = (row.Name, row.Wav);

            // Percorre os tipos, não a tabela do cliente: tipo sem entrada vira linha vazia e acima de 30 fica de fora.
            for (int type = 0; type < WeaponHitSounds.Types; type++)
            {
                bool listed = byType.TryGetValue(type, out var entry);
                SoundCue fresh = type == 0 ? fist : listed ? Resolve(catalog, entry.Wav, missing) : null;
                table.Import(type, listed ? entry.Name : string.Empty, fresh);
            }
            table.ImportBareSwing(Resolve(catalog, BareSwingWav, missing));

            if (oldRows.Length != table.Rows.Length || !Same(oldBareSwing, table.BareSwing)) return true;
            for (int i = 0; i < oldRows.Length; i++)
                if (!Same(oldRows[i], table.Rows[i])) return true;
            return false;
        }

        static bool Same(WeaponHitSounds.Row a, WeaponHitSounds.Row b) =>
            a.Name == b.Name && a.Sound == b.Sound && a.Imported == b.Imported;

        static SoundCue Resolve(SoundCatalog catalog, string wav, List<string> missing)
        {
            if (catalog.TryResolve(wav, out var cue)) return cue;
            if (!missing.Contains(wav)) missing.Add(wav);
            return null;
        }
    }
}
