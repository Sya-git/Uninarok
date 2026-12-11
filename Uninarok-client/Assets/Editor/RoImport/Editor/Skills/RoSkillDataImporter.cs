using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Audio.Editor;
using Uninarok.Effects;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Ledger;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;
using Uninarok.RoImport.Editor.Writing;
using Uninarok.SkillData;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;

namespace Uninarok.RoImport.Editor.Skills
{
    /// <summary>What one skill data import did (PLAN-0014 4.6): the assets written or left alone, and the listing.</summary>
    public sealed class RoSkillDataImportResult
    {
        /// <summary>Assets created or changed; 0 on a run with nothing new (FR-1).</summary>
        public int Written;

        /// <summary>Assets left alone: identical content, or one of the two effect tables kept because there is no effects.txt (D16).</summary>
        public int Unchanged;

        /// <summary>The Addressables changes made (0 when the layout was already there or the run does not touch the project's layout).</summary>
        public int AddressablesChanges;

        /// <summary>The listing of FR-8: <see cref="RoSkillDataReport.ToText"/>.</summary>
        public string ListingText = "";

        public RoSkillDataReport Report;

        /// <summary>The built content (also when nothing was written).</summary>
        public RoSkillDataResult Data;
    }

    /// <summary>
    /// The skill data import (PLAN-0014 2, 4.6; SPEC-0014 FR-1, FR-8, FR-9): decodes the client files and reads the server db and the
    /// authored CSVs, builds the six assets with <see cref="RoSkillDataBuilder"/>, writes each one only when its content changed, and
    /// prints the listing. With the local copy of <c>effects.txt</c> (SPEC-0014 FR-11) it also writes the effect line assets and
    /// rebuilds the effect index before building; without it those and the two effect tables are kept. Expected problems (a missing file, an entry that cannot be decoded) are one warning each and never stop
    /// the run. Editor only, main thread, synchronous.
    /// </summary>
    public static class RoSkillDataImporter
    {
        /// <summary>The folder under the Data root that holds the six assets.</summary>
        public const string OutputFolder = "Skills";

        const string Tag = "[RoSkillData] ";

        /// <summary>
        /// Imports the skill data. <paramref name="write"/> false builds and prints only: no asset, line asset, ledger or index is
        /// touched (the listing menu).
        /// </summary>
        public static RoSkillDataImportResult Run(RoImportOptions options = null, bool write = true)
        {
            options = options ?? new RoImportOptions();
            var roots = options.Roots ?? new RoOutputRoots();

            // 1. The client files, in dependency order (RoSkillClientTables), then the message table.
            var decodeLog = new RoSkillDecodeLog();
            IRoSource data = options.Source;
            string dataRoot = (data as RoFolderSource)?.Root;
            if (data == null)
            {
                dataRoot = RoSourceLocation.Resolve();
                data = new RoFolderSource(dataRoot);
            }
            else if (dataRoot == null)
            {
                dataRoot = RoSourceLocation.Resolve();
            }
            var client = RoSkillClientTables.Load(data, decodeLog);

            IReadOnlyList<RoMessageRow> messages;
            if (!RoMsgStringTable.TryReadFile(Path.Combine(dataRoot, RoMsgStringTable.FileName), decodeLog, out messages, out string messagesReason)
                && File.Exists(Path.Combine(dataRoot, RoMsgStringTable.FileName)))
                Debug.LogWarning(Tag + RoMsgStringTable.FileName + " cannot be used: " + messagesReason);

            // 2. The server db (and clif.h beside it), then the authored CSVs.
            string dbPath = SkillDbPathFor(options);
            RoSkillDb server = null;
            if (!RoSkillDb.TryReadFile(dbPath, out server, out string dbReason))
            {
                server = null;
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": the server skill db is not available (" + dbReason + "); skills have no server flags");
            }
            IReadOnlyList<RoUseSkillFailCause> causes = ReadCauses(dbPath);

            // 2a. O skill_tree.conf só alimenta a seção "Pré-requisitos cliente × servidor"; ausente, a seção fica vazia.
            if (!RoSkillTreeDb.TryReadFile(SkillTreePathFor(options), out RoSkillTreeDb tree, out string treeReason))
            {
                tree = null;
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": the server skill tree is not available (" + treeReason + "); the prerequisite check is skipped");
            }

            string authoredRoot = options.SkillAuthoredFolder ?? Path.Combine(ProjectRoot, RoSkillAuthored.DefaultRelativeRoot);
            var authored = RoSkillAuthored.LoadFromDisk(authoredRoot);

            // 2b. O effects.txt (FR-11): os assets das linhas e o índice vêm antes do passo 3, que confere as chaves.
            string effectsTxt = !string.IsNullOrWhiteSpace(options.EffectsTxtPath) ? options.EffectsTxtPath : RoImportSettings.instance.EffectsTxtPath;
            RoEffectsTxt imported = RoEffectsTxt.Load(Path.GetFullPath(Path.Combine(ProjectRoot, effectsTxt)));
            RoEffectRowWriteResult rows = null;
            if (imported == null)
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": effects.txt not found (" + effectsTxt +
                                 "); the effect line assets, EffectTable and SkillEffects are kept as they are");
            else
                rows = ImportEffectRows(options, data, roots, imported, write);
            RoHerculesUnitTypes units = ReadUnits(options, dbPath);

            // 3. The sounds and the effect keys the builder resolves against.
            ISoundLookup sounds = options.SkillSounds;
            if (sounds == null)
            {
                var catalog = SoundCatalogEditor.Load();
                if (catalog == null)
                    Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": no sound catalog yet; every wav of the skill data has no cue (import the audio, then this)");
                sounds = new RoSoundKeyLookup(catalog);
            }
            // Sem escrever, o índice ainda não tem as chaves que a importação criaria.
            Func<string, bool> effectKeyExists = options.SkillEffectKeyExists ?? EffectKeys(roots, write ? null : imported);

            // 4. Build, add the decode summary, print, write what changed.
            var result = RoSkillDataBuilder.Build(client, messages, server, authored, sounds, effectKeyExists, causes,
                                                  imported, units, name => EffectProcedures.TryGet(name, out _), tree);
            result.Report.AddDecodeLog(decodeLog);
            result.Report.ImportSource = effectsTxt;
            result.Report.ImportMissingTextures = rows?.MissingTextures;

            foreach (string file in decodeLog.MissingFiles) Debug.LogWarning(Tag + "missing: " + file);
            foreach (string entry in decodeLog.UndecodableEntries) Debug.LogWarning(Tag + "undecodable: " + entry);

            string listing = result.Report.ToText();
            Debug.Log(listing);

            var outcome = new RoSkillDataImportResult { ListingText = listing, Report = result.Report, Data = result };
            if (!write) return outcome;

            Write(outcome, roots, result);
            // The project's layout only; another output folder is not the game's (as for the map scenes and the effects).
            if (options.Roots == null || options.CatalogAddressables != null)
                outcome.AddressablesChanges = RoSkillDataAddressables.Ensure(options.CatalogAddressables ?? RoCatalogAddressables.ProjectSettings(), roots);
            return outcome;
        }

        /// <summary>The path of the server's skill_db.conf of this run as a full path: the override when given, else the setting.</summary>
        internal static string SkillDbPathFor(RoImportOptions options)
        {
            string path = !string.IsNullOrWhiteSpace(options?.SkillDbPath) ? options.SkillDbPath : RoImportSettings.instance.SkillDbPath;
            return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(Directory.GetCurrentDirectory(), path));
        }

        /// <summary>O caminho do skill_tree.conf desta execução como caminho completo: a sobrescrita, se dada, senão a configuração.</summary>
        internal static string SkillTreePathFor(RoImportOptions options)
        {
            string path = !string.IsNullOrWhiteSpace(options?.SkillTreePath) ? options.SkillTreePath : RoImportSettings.instance.SkillTreePath;
            return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(Directory.GetCurrentDirectory(), path));
        }

        /// <summary>
        /// The <c>src/map/clif.h</c> of the Hercules folder that holds the db (<c>.../db/re/skill_db.conf</c> to <c>.../src/map/clif.h</c>):
        /// the nearest ancestor that has it. Null when there is none.
        /// </summary>
        internal static string FindClifH(string skillDbPath)
        {
            string dir = string.IsNullOrEmpty(skillDbPath) ? null : Path.GetDirectoryName(skillDbPath);
            while (!string.IsNullOrEmpty(dir))
            {
                string candidate = Path.Combine(dir, "src", "map", "clif.h");
                if (File.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        /// <summary>
        /// The <c>src/map/skill.h</c> of the Hercules folder that holds the db (<c>.../db/re/skill_db.conf</c> to <c>.../src/map/skill.h</c>):
        /// the nearest ancestor that has it, as <see cref="FindClifH"/> does for the clif.h. Null when there is none.
        /// </summary>
        internal static string FindSkillH(string skillDbPath)
        {
            string dir = string.IsNullOrEmpty(skillDbPath) ? null : Path.GetDirectoryName(skillDbPath);
            while (!string.IsNullOrEmpty(dir))
            {
                string candidate = Path.Combine(dir, "src", "map", "skill.h");
                if (File.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        // Os assets das linhas numa sessão própria (que salva o ledger); o índice só é refeito quando um asset mudou.
        // Sem escrever, o contexto não é salvo e o writer só conta.
        static RoEffectRowWriteResult ImportEffectRows(RoImportOptions options, IRoSource data, RoOutputRoots roots,
                                                       RoEffectsTxt imported, bool write)
        {
            if (!write)
                return RoEffectRowWriter.Write(new RoImportContext(data, roots, options.LedgerFolder ?? RoLedger.DefaultFolder), imported, false);

            RoEffectRowWriteResult rows;
            using (var session = new RoImportApi.Session(options))
            {
                session.Context.EffectsTxtPath = options.EffectsTxtPath;
                EditorApplication.LockReloadAssemblies();
                try { rows = RoEffectRowWriter.Write(session.Context, imported, true); }
                finally { EditorApplication.UnlockReloadAssemblies(); }
            }
            if (rows.Written + rows.Removed > 0) RoImportApi.EffectIndex(options);
            return rows;
        }

        static RoHerculesUnitTypes ReadUnits(RoImportOptions options, string dbPath)
        {
            string skillH = !string.IsNullOrWhiteSpace(options.HerculesSkillHPath) ? options.HerculesSkillHPath : FindSkillH(dbPath);
            if (skillH == null || !File.Exists(skillH))
            {
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": src/map/skill.h not found (" + (skillH ?? "beside " + dbPath) +
                                 "); the ground unit types are not checked");
                return null;
            }
            if (RoHerculesUnitTypes.TryRead(File.ReadAllText(skillH), out var units, out string reason)) return units;
            Debug.LogWarning(Tag + skillH + " cannot be used: " + reason + "; the ground unit types are not checked");
            return null;
        }

        static IReadOnlyList<RoUseSkillFailCause> ReadCauses(string dbPath)
        {
            string clif = FindClifH(dbPath);
            if (clif == null)
            {
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": src/map/clif.h not found beside " + dbPath + "; the refusals have no causes");
                return null;
            }
            if (RoClifFailCauses.TryRead(File.ReadAllText(clif), out var causes, out string reason)) return causes;
            Debug.LogWarning(Tag + clif + " cannot be used: " + reason + "; the refusals have no causes");
            return null;
        }

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath) ?? ".";

        // Keys of the effect index plus the authored effect assets (PLAN-0012 4.4, 4.7): a part path is checked against these.
        // pending: o effects.txt cujos assets de linha esta execução não escreveu.
        static Func<string, bool> EffectKeys(RoOutputRoots roots, RoEffectsTxt pending)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            if (pending != null)
                foreach (var list in pending.Rows.Values)
                    foreach (var row in list) keys.Add(RoEffectRowParser.KeyFor(row));
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(roots.Art.TrimEnd('/') + "/effect/_index.asset");
            if (index != null && index.Keys != null)
                foreach (string key in index.Keys)
                    if (!string.IsNullOrEmpty(key)) keys.Add(key);

            string authored = roots.Data.TrimEnd('/') + "/Effects/Authored";
            if (AssetDatabase.IsValidFolder(authored))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:EffectAsset", new[] { authored }))
                {
                    var asset = AssetDatabase.LoadAssetAtPath<EffectAsset>(AssetDatabase.GUIDToAssetPath(guid));
                    if (asset == null || string.IsNullOrEmpty(asset.Path)) continue;
                    keys.Add(EffectPath.TryNormalize(asset.Path, out string normalized) ? normalized : asset.Path);
                }
            }
            return keys.Contains;
        }

        static void Write(RoSkillDataImportResult outcome, RoOutputRoots roots, RoSkillDataResult r)
        {
            var writer = new RoAssetWriter(roots);

            var catalog = ScriptableObject.CreateInstance<SkillCatalogAsset>();
            catalog.Skills = r.Skills; catalog.Jobs = r.Jobs; catalog.SkillIdsByJob = r.SkillIdsByJob;
            // SPEC-0019: pré-requisitos, SP por nível, slot da árvore e tempos de conjuração; os campos por registro já vão em r.Skills.
            catalog.Prerequisites = r.Prerequisites; catalog.SpAmounts = r.SpAmounts;
            catalog.SkillSlotsByJob = r.SkillSlotsByJob; catalog.CastTimes = r.CastTimes;
            Count(outcome, writer.UpsertObject(AssetPath(roots, "SkillCatalog"), catalog));

            // O texto das descrições é grande e só a interface o usa: asset próprio, fora do catálogo (SPEC-0019 4.10).
            var descriptions = ScriptableObject.CreateInstance<SkillDescriptionAsset>();
            descriptions.SkillIds = r.DescriptionSkillIds; descriptions.FirstLine = r.DescriptionFirstLine;
            descriptions.LineCount = r.DescriptionLineCount; descriptions.Lines = r.DescriptionLines;
            Count(outcome, writer.UpsertObject(AssetPath(roots, "SkillDescriptions"), descriptions));

            var motions = ScriptableObject.CreateInstance<SkillMotionAsset>();
            motions.Rows = r.MotionRows; motions.Defaults = r.MotionDefaults;
            Count(outcome, writer.UpsertObject(AssetPath(roots, "SkillMotions"), motions));

            var effects = ScriptableObject.CreateInstance<EffectTableAsset>();
            effects.Entries = r.Effects; effects.Parts = r.EffectParts; effects.Names = r.EffectNames;
            UpsertEffectTable(outcome, writer, AssetPath(roots, "EffectTable"), effects, r.HasImported);

            var skillEffects = ScriptableObject.CreateInstance<SkillEffectAsset>();
            skillEffects.Rows = r.SkillEffectRows; skillEffects.Refs = r.SkillEffectRefs; skillEffects.GroundUnits = r.GroundUnits;
            skillEffects.CastAuraByElement = r.CastAuraByElement; skillEffects.LockOnEffect = r.LockOnEffect;
            skillEffects.CellMarkerEffect = r.CellMarkerEffect; skillEffects.PerBlow = r.PerBlow;
            UpsertEffectTable(outcome, writer, AssetPath(roots, "SkillEffects"), skillEffects, r.HasImported);

            var messages = ScriptableObject.CreateInstance<SkillMessageAsset>();
            messages.Messages = r.Messages;
            Count(outcome, writer.UpsertObject(AssetPath(roots, "SkillMessages"), messages));

            var constants = ScriptableObject.CreateInstance<SkillConstantsAsset>();
            constants.Constants = r.Constants;
            Count(outcome, writer.UpsertObject(AssetPath(roots, "SkillConstants"), constants));

            AssetDatabase.SaveAssets();
        }

        // D16: sem a fonte, uma tabela já gerada não é reescrita sem o conteúdo importado.
        static void UpsertEffectTable(RoSkillDataImportResult outcome, RoAssetWriter writer, string path, ScriptableObject asset, bool hasImported)
        {
            if (!hasImported && File.Exists(Path.Combine(ProjectRoot, path)))
            {
                outcome.Unchanged++;
                UnityEngine.Object.DestroyImmediate(asset);
                return;
            }
            Count(outcome, writer.UpsertObject(path, asset));
        }

        static string AssetPath(RoOutputRoots roots, string name) => RoOutputPaths.Data(roots, OutputFolder, name, ".asset");

        static void Count(RoSkillDataImportResult outcome, RoStatus status)
        {
            if (status == RoStatus.Skipped) outcome.Unchanged++;
            else outcome.Written++;
        }
    }
}
