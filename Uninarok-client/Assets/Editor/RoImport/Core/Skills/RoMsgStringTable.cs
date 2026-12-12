using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Reader for msgstringtable_ml.csv text (FR-6). Every cell, key included, is base64 of UTF-8.
    /// Columns: 0 key, 1 Ko, 2 EnUs, 7 PtBr, 9 EsEs. TryRead keeps only keys starting with MSI_USESKILL_FAIL or MSI_SKILL_FAIL;
    /// TryReadAll keeps every line.
    /// </summary>
    public static class RoMsgStringTable
    {
        public const string FileName = "msgstringtable_ml.csv";

        const int ColKo = 1, ColEnUs = 2, ColPtBr = 7, ColEsEs = 9;
        // Source column per Texts index (SkillLanguage): EnUs=0, PtBr=1, EsEs=2, Ko=3.
        static readonly int[] Columns = { ColEnUs, ColPtBr, ColEsEs, ColKo };

        static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        /// <summary>Reads the file as UTF-8 and delegates to <see cref="TryRead"/>. A missing file is reported through log.Missing.</summary>
        public static bool TryReadFile(string path, RoSkillDecodeLog log, out IReadOnlyList<RoMessageRow> rows, out string reason)
        {
            if (!File.Exists(path))
            {
                log.Missing(path);
                rows = Array.Empty<RoMessageRow>();
                reason = "file not found: " + path;
                return false;
            }
            return TryRead(File.ReadAllText(path, Encoding.UTF8), log, out rows, out reason);
        }

        /// <summary>
        /// Lê todas as linhas físicas, sem filtro de chave: o índice (base 0) da linha é o id de mensagem do servidor (FR-9).
        /// </summary>
        public static bool TryReadAll(string path, RoSkillDecodeLog log, out IReadOnlyList<RoMessageRow> rows)
        {
            var result = new List<RoMessageRow>();
            rows = result;
            if (!File.Exists(path))
            {
                log.Missing(path);
                return false;
            }

            var lines = File.ReadAllText(path, Encoding.UTF8).Split('\n');
            // A quebra no fim do arquivo não abre uma linha nova.
            int count = lines[lines.Length - 1].Length == 0 ? lines.Length - 1 : lines.Length;
            for (int id = 0; id < count; id++)
            {
                var cells = lines[id].TrimEnd('\r').Split(',');
                // Linha vazia ou com chave indecodificável mantém o índice com uma entrada vazia.
                if (!TryDecode(cells[0], out string key))
                {
                    log.Undecodable(FileName, cells[0], "column 0: invalid base64");
                    key = "";
                    cells = Array.Empty<string>();
                }
                result.Add(new RoMessageRow { Key = key, Texts = DecodeTexts(cells, key, log) });
            }

            log.Decoded(FileName, result.Count);
            return result.Count > 0;
        }

        public static bool TryRead(string text,RoSkillDecodeLog log, out IReadOnlyList<RoMessageRow> rows, out string reason)
        {
            var result = new List<RoMessageRow>();
            rows = result;
            if (string.IsNullOrEmpty(text))
            {
                reason = "msgstringtable text is null or empty";
                return false;
            }

            foreach (var rawLine in text.Split('\n'))
            {
                var line = rawLine.TrimEnd('\r');
                if (line.Length == 0) continue;
                var cells = line.Split(',');

                if (!TryDecode(cells[0], out string key))
                {
                    log.Undecodable(FileName, cells[0], "column 0: invalid base64");
                    continue;
                }
                if (!key.StartsWith("MSI_USESKILL_FAIL", StringComparison.Ordinal) &&
                    !key.StartsWith("MSI_SKILL_FAIL", StringComparison.Ordinal))
                    continue;

                result.Add(new RoMessageRow { Key = key, Texts = DecodeTexts(cells, key, log) });
            }

            log.Decoded(FileName, result.Count);
            reason = "";
            return true;
        }

        static string[] DecodeTexts(string[] cells, string key, RoSkillDecodeLog log)
        {
            var texts = new string[Columns.Length];
            for (int i = 0; i < Columns.Length; i++)
            {
                int col = Columns[i];
                string cell = col < cells.Length ? cells[col] : "";
                if (!TryDecode(cell, out texts[i]))
                {
                    texts[i] = "";
                    log.Undecodable(FileName, key, "column " + col + ": invalid base64");
                }
            }
            return texts;
        }

        static bool TryDecode(string cell, out string value)
        {
            value = "";
            if (cell.Length == 0) return true;
            try
            {
                value = StrictUtf8.GetString(Convert.FromBase64String(cell));
                return true;
            }
            catch (FormatException) { return false; }
            catch (ArgumentException) { return false; }
        }
    }
}
