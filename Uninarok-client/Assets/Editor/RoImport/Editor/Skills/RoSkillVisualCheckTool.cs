using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Editor.Skills
{
    /// <summary>
    /// SPEC-0014 §5 (PLAN-0014 4.11): gera e mescla a lista de conferência visual que o owner preenche. Não cria nem altera
    /// asset. Só no editor, síncrono.
    /// </summary>
    public static class RoSkillVisualCheckTool
    {
        const string Tag = "[RoVisualCheck] ";
        const string DefaultOutput = "../docs/specs/0014-skill-data/visual-check.md";

        /// <summary>
        /// Monta os dados sem importar e imprime as contagens e as não aprovadas. Escreve só quando o conteúdo muda; sem o db
        /// do servidor, ou com o arquivo existente recusado, nada é escrito.
        /// </summary>
        public static void Run(RoImportOptions options = null, string path = null)
        {
            options = options ?? new RoImportOptions();
            string projectRoot = Path.GetDirectoryName(Application.dataPath) ?? ".";
            string output = Path.GetFullPath(Path.Combine(projectRoot, path ?? DefaultOutput));

            // Sem o db não há como saber o que é skill ativa.
            if (!RoSkillDb.TryReadFile(RoSkillDataImporter.SkillDbPathFor(options), out RoSkillDb server, out string reason))
            {
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": the server skill db is not available (" + reason +
                                 "); nothing was written");
                return;
            }

            IReadOnlyList<RoVisualCheckRow> rows = RoSkillVisualCheck.Rows(RoSkillDataImporter.Run(options, false).Data, server);
            if (rows.Count == 0)
            {
                Debug.LogWarning(Tag + RoIssueCode.SourceMissing + ": no active skill of a covered job; nothing was written");
                return;
            }

            // UTF-8 estrito: um arquivo salvo em outra codificação perderia os acentos das observações.
            var encoding = new UTF8Encoding(false, true);
            string existing = null;
            try
            {
                if (File.Exists(output)) existing = File.ReadAllText(output, encoding);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is DecoderFallbackException)
            {
                Debug.LogError(Tag + "cannot read " + output + " (" + e.Message + "); nothing was written");
                return;
            }

            RoVisualCheckFile file = RoSkillVisualCheck.Merge(rows, existing);
            if (!file.Ok)
            {
                Debug.LogError(Tag + "the existing list was refused and nothing was written (" + output + "):\n" +
                               string.Join("\n", file.Problems));
                return;
            }

            // O checkout com autocrlf devolve CRLF; só a diferença de conteúdo conta.
            bool changed = existing == null || existing.Replace("\r\n", "\n") != file.Text;
            if (changed)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output, file.Text, encoding);
            }
            Debug.Log(Tag + (changed ? "written: " : "unchanged: ") + output + "\n" + CountsOf(file.Text));

            if (file.Problems.Count > 0)
                Debug.LogWarning(Tag + "missing note:\n" + string.Join("\n", file.Problems));
            Debug.Log(Tag + "not approved: " + file.NotApproved.Count + "\n" + string.Join("\n", file.NotApproved));
        }

        // O bloco de contagens do cabeçalho, antes da primeira seção.
        static string CountsOf(string text)
        {
            int start = text.IndexOf("Contagens (", StringComparison.Ordinal);
            int end = text.IndexOf("\n## ", StringComparison.Ordinal);
            return text.Substring(start, end - start).TrimEnd();
        }
    }
}
