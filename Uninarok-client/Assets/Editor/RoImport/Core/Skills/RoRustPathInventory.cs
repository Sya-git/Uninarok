using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Source;

namespace Uninarok.RoImport.Core.Skills
{
    public enum RoRustPathKind : byte { Texture, Sprite }

    /// <summary>Um caminho fixo do código, na forma canônica; o sprite não tem extensão.</summary>
    public sealed class RoRustPath
    {
        public RoRustPathKind Kind;
        public RoPath Path;

        /// <summary>Arquivos de origem relativos a <c>src/fx</c>, com <c>/</c>, em ordem ordinal.</summary>
        public IReadOnlyList<string> Files;
    }

    /// <summary>Um caminho montado em tempo de execução.</summary>
    public sealed class RoRustPattern
    {
        /// <summary>O texto do literal como está escrito.</summary>
        public string Pattern;

        public IReadOnlyList<string> Files;
    }

    /// <summary>
    /// SPEC-0014 FR-12 (PLAN-0014 4.10, D23, D24): os caminhos de textura e de sprite escritos no código de efeitos do
    /// rustnarok-client. Nenhum valor de modelo <c>format!</c> é composto.
    /// </summary>
    public sealed class RoRustPathInventory
    {
        static readonly string[] ImageExtensions = { ".tga", ".bmp", ".png", ".jpg" };
        static readonly string[] SpriteExtensions = { ".spr", ".act" };

        const string DataPrefix = "data/";
        const string TexturePrefix = "data/texture/";
        const string SpritePrefix = "data/sprite/";

        /// <summary>Em ordem ordinal do caminho canônico.</summary>
        public IReadOnlyList<RoRustPath> Paths;

        /// <summary>Em ordem ordinal do modelo.</summary>
        public IReadOnlyList<RoRustPattern> Patterns;

        public static RoRustPathInventory Build(IEnumerable<(string File, string Text)> sources)
        {
            var paths = new SortedDictionary<RoPath, (RoRustPathKind Kind, SortedSet<string> Files)>();
            var patterns = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);

            foreach ((string file, string text) in sources)
            {
                string origin = file.Replace('\\', '/');
                foreach (RoRustLiteral literal in RoRustSource.Literals(text))
                {
                    if (literal.IsFormatTemplate)
                    {
                        if (!IsPathTemplate(literal.Value)) continue;
                        if (!patterns.TryGetValue(literal.Raw, out SortedSet<string> origins))
                            patterns.Add(literal.Raw, origins = new SortedSet<string>(StringComparer.Ordinal));
                        origins.Add(origin);
                    }
                    else if (TryCanonical(literal.Value, out RoRustPathKind kind, out RoPath path))
                    {
                        if (!paths.TryGetValue(path, out var entry))
                            paths.Add(path, entry = (kind, new SortedSet<string>(StringComparer.Ordinal)));
                        entry.Files.Add(origin);
                    }
                }
            }

            return new RoRustPathInventory
            {
                Paths = paths.Select(p => new RoRustPath { Kind = p.Value.Kind, Path = p.Key, Files = p.Value.Files.ToArray() }).ToArray(),
                Patterns = patterns.Select(p => new RoRustPattern { Pattern = p.Key, Files = p.Value.ToArray() }).ToArray(),
            };
        }

        /// <summary>A busca da SPEC-0012, só por existência: a textura é aquele arquivo; o sprite exige ACT e SPR.</summary>
        public static bool IsPresent(RoRustPath path, IRoSource data)
        {
            if (path.Kind == RoRustPathKind.Texture) return data.TryGetFile(path.Path, out _);

            // Concatenar, não WithExtension: um nome de sprite pode ter ponto.
            return SpriteExtensions.All(e => data.TryGetFile(RoPath.Parse(path.Path.Canonical + e), out _));
        }

        /// <summary>O arquivo de referência; o mesmo conteúdo para as mesmas entradas.</summary>
        public string ToMarkdown(string revision, IRoSource data)
        {
            bool[] present = Paths.Select(p => IsPresent(p, data)).ToArray();
            int sprites = Paths.Count(p => p.Kind == RoRustPathKind.Sprite);

            var text = new StringBuilder();
            text.Append("# Caminhos de textura e de sprite no código do rustnarok-client\n\n");
            text.Append("Arquivo gerado (SPEC-0014 FR-12); não edite à mão. Comando: `Tools/Ragnarok/Skills/Update Rustnarok Path Inventory`.\n\n");
            text.Append("- Origem: rustnarok-client (MIT / Apache-2.0), `src/fx`\n");
            text.Append("- Commit: `").Append(revision).Append("`\n");
            text.Append("- Caminhos: ").Append(Paths.Count)
                .Append(" (texturas: ").Append(Paths.Count - sprites).Append(", sprites: ").Append(sprites).Append(")\n");
            text.Append("- Presentes nos dados de trabalho: ").Append(present.Count(p => p)).Append('\n');
            text.Append("- Padrões montados em tempo de execução: ").Append(Patterns.Count).Append('\n');

            text.Append("\n## Caminhos fixos\n\n| Caminho | Presente | Origem |\n|---|---|---|\n");
            for (int i = 0; i < Paths.Count; i++)
                text.Append("| ").Append(Code(Paths[i].Path.Canonical)).Append(" | ").Append(present[i] ? "sim" : "não")
                    .Append(" | ").Append(Origins(Paths[i].Files)).Append(" |\n");

            text.Append("\n## Caminhos montados em tempo de execução\n\n| Padrão | Origem |\n|---|---|\n");
            foreach (RoRustPattern pattern in Patterns)
                text.Append("| ").Append(Code(pattern.Pattern)).Append(" | ").Append(Origins(pattern.Files)).Append(" |\n");

            return text.ToString();
        }

        static string Cell(string value) => value.Replace("|", "\\|");

        static string Code(string value) => "`" + Cell(value) + "`";

        static string Origins(IReadOnlyList<string> files) => Cell(string.Join(", ", files));

        static bool IsPathTemplate(string value)
        {
            string slashed = value.Replace('\\', '/');
            if (slashed.EndsWith(".str", StringComparison.OrdinalIgnoreCase)) return false;

            return slashed.StartsWith(TexturePrefix, StringComparison.OrdinalIgnoreCase)
                || slashed.StartsWith(SpritePrefix, StringComparison.OrdinalIgnoreCase)
                || ExtensionOf(slashed, ImageExtensions) != null
                || ExtensionOf(slashed, SpriteExtensions) != null;
        }

        static string ExtensionOf(string value, string[] extensions) =>
            extensions.FirstOrDefault(e => value.EndsWith(e, StringComparison.OrdinalIgnoreCase));

        // Falso para um fragmento: extensão solta, prefixo, nome sem extensão fora de data\sprite\ ou outro tipo de arquivo.
        static bool TryCanonical(string value, out RoRustPathKind kind, out RoPath path)
        {
            kind = RoRustPathKind.Sprite;
            path = default;

            string slashed = value.Replace('\\', '/');
            string image = ExtensionOf(slashed, ImageExtensions);
            string extension = image ?? ExtensionOf(slashed, SpriteExtensions);
            if (extension != null)
            {
                string stem = slashed.Substring(0, slashed.Length - extension.Length);
                if (stem.Length == 0 || stem[stem.Length - 1] == '/') return false;
                if (image == null) return RoPath.TryParse(stem, out path);

                kind = RoRustPathKind.Texture;
                if (!RoPath.TryParse(slashed, out path)) return false;
                if (slashed.StartsWith(DataPrefix, StringComparison.OrdinalIgnoreCase)) return true;

                string root = path.Canonical.StartsWith("effect/", StringComparison.Ordinal) ? "texture/" : "texture/effect/";
                path = RoPath.Parse(root + path.Canonical);
                return true;
            }

            return slashed.StartsWith(SpritePrefix, StringComparison.OrdinalIgnoreCase)
                && slashed[slashed.Length - 1] != '/'
                && RoPath.TryParse(slashed, out path)
                && path.Extension.Length == 0;
        }
    }
}
