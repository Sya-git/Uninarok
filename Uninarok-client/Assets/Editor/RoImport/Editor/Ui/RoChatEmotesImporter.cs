using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.SkillData;
using Uninarok.World.UI.Chat;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0022 FR-21; PLAN-0022 4.8, D8, D18. Gera o ChatEmotes do emotionlist (tipos, ordem e comandos declarados) e do
    // msgstringtable_ml.csv (o texto de MSI_EMOTION_*: pt, senão en), este lido como no RoClientMessageImporter.
    [NoAutoStaticsCleanup] // lista somente leitura, nada a reiniciar
    public static class RoChatEmotesImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/ChatEmotes.asset";
        const string Tag = "[ChatEmotes] ";

        // O comando é da ajuda do chat (FR-18); o cliente também o declara para o emote ET_HELP.
        static readonly string[] ChatReserved = { "/help" };

        [MenuItem("Tools/Ragnarok/UI/Import Chat Emotes", priority = 62)]
        static void ImportChatEmotes() => Run();

        // Cria ou atualiza o asset. Sem o emotionlist ou o CSV, não grava nada e devolve null.
        public static ChatEmotes Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
        {
            string dataRoot = (options?.Source as RoFolderSource)?.Root ?? RoSourceLocation.Resolve();
            var report = new RoReport();
            RoEmoteTable table;
            using (var session = new RoImportApi.Session(options, report))
                table = RoCatalogTables.Load(session.Context.Source, null, RoCatalogNeeds.Emotes, RoItemTableLanguage.Portuguese, report).Emotes;

            var log = new RoSkillDecodeLog();
            bool read = RoMsgStringTable.TryReadAll(Path.Combine(dataRoot, RoMsgStringTable.FileName), log, out var rows);
            if (table == null || !read)
            {
                Debug.LogWarning(Tag + RoEmoteTable.File + " ou " + RoMsgStringTable.FileName + " ausente ou ilegível; o asset é mantido como está.");
                return null;
            }

            var entries = Build(table, rows);
            var asset = AssetDatabase.LoadAssetAtPath<ChatEmotes>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ChatEmotes>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            string before = EditorJsonUtility.ToJson(asset);
            asset.Entries = entries;
            if (EditorJsonUtility.ToJson(asset) != before) EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);

            Debug.Log($"{Tag}{entries.Length} emotes gravados em {assetPath}.");
            return asset;
        }

        static ChatEmotes.Entry[] Build(RoEmoteTable table, IReadOnlyList<RoMessageRow> rows)
        {
            var entries = new List<ChatEmotes.Entry>();
            // Um comando vale para um só emote: o primeiro que o declara.
            var taken = new HashSet<string>(ChatReserved, StringComparer.OrdinalIgnoreCase);
            var others = table.Commands.Keys.Concat(table.MessageIds.Keys).OrderBy(type => type);
            foreach (int type in table.Order.Concat(others).Distinct())
            {
                var commands = new List<string>();
                if (table.MessageIds.TryGetValue(type, out int message)) Add(commands, taken, Text(rows, message));
                if (table.Commands.TryGetValue(type, out var declared))
                    foreach (string command in declared) Add(commands, taken, command);
                if (commands.Count == 0) continue; // bandeiras e afins: o cliente não declara comando

                entries.Add(new ChatEmotes.Entry { Type = type, Command = commands[0], Aliases = commands.Skip(1).ToArray() });
            }
            return entries.ToArray();
        }

        static void Add(List<string> commands, HashSet<string> taken, string command)
        {
            if (command.Length > 1 && command[0] == '/' && taken.Add(command)) commands.Add(command);
        }

        static string Text(IReadOnlyList<RoMessageRow> rows, int id)
        {
            if (id >= rows.Count) return string.Empty;
            string text = rows[id].Texts[(int)SkillLanguage.PtBr];
            return text.Length > 0 ? text : rows[id].Texts[(int)SkillLanguage.EnUs];
        }
    }
}
