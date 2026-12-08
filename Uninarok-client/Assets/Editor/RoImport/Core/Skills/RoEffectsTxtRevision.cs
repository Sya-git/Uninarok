using System;
using System.IO;
using System.Linq;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>SPEC-0014 FR-11 (PLAN-0014 4.8): commit da cópia local do rustnarok-client, lido sem chamar o git.</summary>
    public static class RoEffectsTxtRevision
    {
        const string Unknown = "unknown";

        // A cópia tem o arquivo em <raiz>/src/fx/effects.txt: a pasta do arquivo e mais duas. Subir além da raiz acharia
        // o .git deste repositório (a cópia fica em Tools/refs/) e daria a revisão errada.
        const int MaxFolders = 3;

        /// <summary>
        /// Na primeira pasta, subindo, que tem <c>.git</c> ou <c>REVISION</c>: o commit do HEAD (ref solta,
        /// <c>packed-refs</c> ou HEAD destacado), senão a primeira linha do <c>REVISION</c>, senão "unknown". Nunca lança.
        /// </summary>
        public static string Read(string effectsTxtPath)
        {
            try
            {
                var folder = new FileInfo(effectsTxtPath).Directory;
                for (int i = 0; i < MaxFolders && folder != null; i++, folder = folder.Parent)
                {
                    string git = Path.Combine(folder.FullName, ".git");
                    string revision = Path.Combine(folder.FullName, "REVISION");
                    bool hasGit = Directory.Exists(git);
                    if (!hasGit && !File.Exists(revision)) continue;

                    return (hasGit ? ReadHead(git) : null) ?? FirstLine(revision) ?? Unknown;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException
                || e is ArgumentException || e is NotSupportedException)
            {
                // Sem revisão legível a importação segue; a listagem mostra "unknown".
            }
            return Unknown;
        }

        static string ReadHead(string git)
        {
            string head = FirstLine(Path.Combine(git, "HEAD"));
            if (head == null) return null;
            if (!head.StartsWith("ref:", StringComparison.Ordinal)) return IsHash(head) ? head : null;

            string name = head.Substring("ref:".Length).Trim();
            string loose = FirstLine(Path.Combine(git, name));
            if (loose != null) return IsHash(loose) ? loose : null;

            // packed-refs: "<hash> <ref>"; comentários (#) e tags descascadas (^) não casam com o nome.
            string packed = Path.Combine(git, "packed-refs");
            if (!File.Exists(packed)) return null;
            return File.ReadLines(packed)
                .Select(line => line.Split(' '))
                .Where(parts => parts.Length == 2 && parts[1] == name && IsHash(parts[0]))
                .Select(parts => parts[0])
                .FirstOrDefault();
        }

        static string FirstLine(string path) =>
            File.Exists(path)
                ? File.ReadLines(path).Select(line => line.Trim()).FirstOrDefault(line => line.Length > 0)
                : null;

        static bool IsHash(string text) => text.Length >= 40 && text.All(Uri.IsHexDigit);
    }
}
