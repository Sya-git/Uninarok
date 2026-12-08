using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Ui;

namespace Uninarok.RoImport.Editor.Skills
{
    /// <summary>
    /// SPEC-0014 FR-12 (PLAN-0014 4.10): gera o inventário dos caminhos fixos do rustnarok-client a partir de todo
    /// <c>*.rs</c> sob a pasta do <c>effects.txt</c>. Não cria nem altera asset. Só no editor, síncrono.
    /// </summary>
    public static class RoRustPathInventoryTool
    {
        const string Tag = "[RoRustPaths] ";
        const string DefaultOutput = "../docs/specs/0014-skill-data/rustnarok-paths.md";

        /// <summary>
        /// Usa <see cref="RoImportOptions.EffectsTxtPath"/> e <see cref="RoImportOptions.Source"/>. Escreve só quando o
        /// conteúdo muda; sem a cópia local ou sem os dados de trabalho, um aviso e nada é escrito.
        /// </summary>
        public static void Run(RoImportOptions options = null, string outputPath = null)
        {
            options = options ?? new RoImportOptions();
            string projectRoot = Path.GetDirectoryName(Application.dataPath) ?? ".";

            string setting = !string.IsNullOrWhiteSpace(options.EffectsTxtPath) ? options.EffectsTxtPath : RoImportSettings.instance.EffectsTxtPath;
            string effectsTxt = Path.GetFullPath(Path.Combine(projectRoot, setting));
            string folder = Path.GetDirectoryName(effectsTxt);
            string[] files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.rs", SearchOption.AllDirectories) : Array.Empty<string>();
            if (files.Length == 0)
            {
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": no *.rs file in the local copy (" + folder + "); nothing was written");
                return;
            }

            // Sem a raiz de dados, todo caminho sairia como ausente.
            IRoSource data = options.Source ?? new RoFolderSource(RoSourceLocation.Resolve());
            if (data is RoFolderSource disk && !Directory.Exists(disk.Root))
            {
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": the working data folder does not exist (" + disk.Root + "); nothing was written");
                return;
            }

            var sources = new List<(string File, string Text)>(files.Length);
            var strict = new UTF8Encoding(false, true);
            foreach (string file in files)
            {
                try
                {
                    sources.Add((file.Substring(folder.Length + 1), File.ReadAllText(file, strict)));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is DecoderFallbackException)
                {
                    Debug.LogError(Tag + "cannot read " + file + " (" + e.Message + "); nothing was written");
                    return;
                }
            }

            RoRustPathInventory inventory = RoRustPathInventory.Build(sources);
            string text = inventory.ToMarkdown(RoEffectsTxtRevision.Read(effectsTxt), data);
            string output = Path.GetFullPath(Path.Combine(projectRoot, outputPath ?? DefaultOutput));
            string summary = inventory.Paths.Count + " paths, " + inventory.Patterns.Count + " patterns, " + output;

            // O checkout com autocrlf devolve CRLF; só a diferença de conteúdo conta.
            if (File.Exists(output) && File.ReadAllText(output).Replace("\r\n", "\n") == text)
            {
                Debug.Log(Tag + "unchanged: " + summary);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, text, new UTF8Encoding(false));
            Debug.Log(Tag + "written: " + summary);
        }
    }
}
