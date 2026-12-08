using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>Um literal de string de um arquivo Rust.</summary>
    public readonly struct RoRustLiteral
    {
        /// <summary><c>Raw</c>: o texto entre as aspas como está escrito. <c>Value</c>: o mesmo sem os escapes.</summary>
        public readonly string Raw, Value;

        /// <summary>Linha (a partir de 1) onde o literal começa.</summary>
        public readonly int Line;

        public readonly bool IsFormatTemplate;

        internal RoRustLiteral(string raw, string value, int line, bool isFormatTemplate)
        {
            Raw = raw;
            Value = value;
            Line = line;
            IsFormatTemplate = isFormatTemplate;
        }
    }

    /// <summary>
    /// SPEC-0014 FR-12 (PLAN-0014 4.10, D23): leitor léxico mínimo de Rust, não um parser. Só reconhece o que muda o
    /// significado de uma aspa ou de um delimitador.
    /// </summary>
    public static class RoRustSource
    {
        enum Kind : byte { Word, Punct, Text }

        struct Token
        {
            public Kind Kind;
            public char Punct;
            public bool Escaped;
            public int Start, Length, Line;
        }

        /// <summary>Os literais de string na ordem da fonte, sem comentários e sem itens <c>#[cfg(test)]</c>. Nunca lança.</summary>
        public static IReadOnlyList<RoRustLiteral> Literals(string text)
        {
            var literals = new List<RoRustLiteral>();
            if (string.IsNullOrEmpty(text)) return literals;

            List<Token> tokens = Tokenize(text);
            for (int i = 0; i < tokens.Count; i++)
            {
                if (IsCfgTest(text, tokens, i))
                {
                    i = LastOfItem(tokens, i + CfgTestLength);
                    continue;
                }

                Token token = tokens[i];
                if (token.Kind != Kind.Text) continue;

                string raw = text.Substring(token.Start, token.Length);
                string value = token.Escaped ? Unescape(raw) : raw;
                bool template = value.IndexOf('{') >= 0 && IsFirstFormatArgument(text, tokens, i);
                literals.Add(new RoRustLiteral(raw, value, token.Line, template));
            }
            return literals;
        }

        const int CfgTestLength = 7; // # [ cfg ( test ) ]

        static bool IsCfgTest(string text, List<Token> tokens, int i) =>
            i + CfgTestLength <= tokens.Count
            && IsPunct(tokens[i], '#') && IsPunct(tokens[i + 1], '[') && IsWord(text, tokens[i + 2], "cfg")
            && IsPunct(tokens[i + 3], '(') && IsWord(text, tokens[i + 4], "test") && IsPunct(tokens[i + 5], ')')
            && IsPunct(tokens[i + 6], ']');

        /// <summary>
        /// Índice do último token do item que começa em <paramref name="from"/>: o <c>;</c> em profundidade zero, ou o
        /// <c>}</c> que fecha o primeiro <c>{</c> aberto em profundidade zero (um <c>{</c> dentro de <c>[]</c> ou
        /// <c>()</c> é parte de um valor, não o corpo do item). O fecho do bloco que envolve o item não é consumido.
        /// </summary>
        static int LastOfItem(List<Token> tokens, int from)
        {
            int depth = 0;
            bool body = false;
            for (int i = from; i < tokens.Count; i++)
            {
                if (tokens[i].Kind != Kind.Punct) continue;
                switch (tokens[i].Punct)
                {
                    case '{':
                        body |= depth == 0;
                        depth++;
                        break;
                    case '(':
                    case '[':
                        depth++;
                        break;
                    case '}':
                    case ')':
                    case ']':
                        if (depth == 0) return i - 1;
                        depth--;
                        if (depth == 0 && body && tokens[i].Punct == '}') return i;
                        break;
                    case ';':
                        if (depth == 0) return i;
                        break;
                }
            }
            return tokens.Count - 1;
        }

        static bool IsFirstFormatArgument(string text, List<Token> tokens, int i) =>
            i >= 3
            && IsWord(text, tokens[i - 3], "format") && IsPunct(tokens[i - 2], '!')
            && (IsPunct(tokens[i - 1], '(') || IsPunct(tokens[i - 1], '[') || IsPunct(tokens[i - 1], '{'));

        static bool IsPunct(Token token, char punct) => token.Kind == Kind.Punct && token.Punct == punct;

        static bool IsWord(string text, Token token, string word) =>
            token.Kind == Kind.Word && token.Length == word.Length
            && string.CompareOrdinal(text, token.Start, word, 0, word.Length) == 0;

        static List<Token> Tokenize(string text)
        {
            var tokens = new List<Token>();
            int i = 0, line = 1;
            while (i < text.Length)
            {
                char c = text[i];
                int start = i;
                if (c == '/' && At(text, i + 1) == '/')
                {
                    int end = text.IndexOf('\n', i);
                    i = end < 0 ? text.Length : end;
                }
                else if (c == '/' && At(text, i + 1) == '*')
                {
                    i = SkipBlockComment(text, i);
                }
                else if (c == '"')
                {
                    i = ReadString(text, i, line, tokens);
                }
                else if (c == '\'')
                {
                    i = SkipCharOrLifetime(text, i);
                }
                else if (IsWordChar(c))
                {
                    while (i < text.Length && IsWordChar(text[i])) i++;
                    var word = new Token { Kind = Kind.Word, Start = start, Length = i - start, Line = line };
                    if ((IsWord(text, word, "r") || IsWord(text, word, "br") || IsWord(text, word, "cr"))
                        && TryReadRawString(text, i, line, tokens, out int end))
                        i = end;
                    else
                        tokens.Add(word);
                }
                else
                {
                    if (!char.IsWhiteSpace(c)) tokens.Add(new Token { Kind = Kind.Punct, Punct = c, Line = line });
                    i++;
                }

                for (int j = start; j < i; j++)
                    if (text[j] == '\n') line++;
            }
            return tokens;
        }

        static char At(string text, int i) => i < text.Length ? text[i] : '\0';

        static bool IsWordChar(char c) => c == '_' || char.IsLetterOrDigit(c);

        static int SkipBlockComment(string text, int i)
        {
            int depth = 0;
            while (i < text.Length)
            {
                if (text[i] == '/' && At(text, i + 1) == '*') { depth++; i += 2; }
                else if (text[i] == '*' && At(text, i + 1) == '/') { depth--; i += 2; if (depth == 0) return i; }
                else i++;
            }
            return text.Length;
        }

        // Uma string sem fecho não é um literal: o resto do texto é descartado.
        static int ReadString(string text, int quote, int line, List<Token> tokens)
        {
            for (int i = quote + 1; i < text.Length; i++)
            {
                if (text[i] == '\\') { i++; continue; }
                if (text[i] != '"') continue;

                tokens.Add(new Token { Kind = Kind.Text, Escaped = true, Start = quote + 1, Length = i - quote - 1, Line = line });
                return i + 1;
            }
            return text.Length;
        }

        // Depois de r, br ou cr: #*" abre a string crua. Sem a aspa é um identificador cru (r#type).
        static bool TryReadRawString(string text, int i, int line, List<Token> tokens, out int end)
        {
            end = i;
            int hashes = 0;
            while (At(text, i + hashes) == '#') hashes++;
            if (At(text, i + hashes) != '"') return false;

            int start = i + hashes + 1;
            string close = "\"" + new string('#', hashes);
            int stop = text.IndexOf(close, start, StringComparison.Ordinal);
            if (stop < 0)
            {
                end = text.Length;
                return true;
            }

            tokens.Add(new Token { Kind = Kind.Text, Start = start, Length = stop - start, Line = line });
            end = stop + close.Length;
            return true;
        }

        // 'x' e '\n' são chars (podem conter uma aspa); 'a sem fecho logo depois é um lifetime.
        static int SkipCharOrLifetime(string text, int quote)
        {
            if (At(text, quote + 1) == '\\')
            {
                int end = quote + 3 < text.Length ? text.IndexOf('\'', quote + 3) : -1;
                return end < 0 ? text.Length : end + 1;
            }

            int width = char.IsHighSurrogate(At(text, quote + 1)) ? 2 : 1;
            return At(text, quote + 1 + width) == '\'' ? quote + 2 + width : quote + 1;
        }

        // Um escape inválido fica como está escrito.
        static string Unescape(string raw)
        {
            if (raw.IndexOf('\\') < 0) return raw;

            var value = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] != '\\')
                {
                    value.Append(raw[i]);
                    continue;
                }

                char next = At(raw, ++i);
                switch (next)
                {
                    case 'n': value.Append('\n'); break;
                    case 'r': value.Append('\r'); break;
                    case 't': value.Append('\t'); break;
                    case '0': value.Append('\0'); break;
                    case '\\':
                    case '"':
                    case '\'': value.Append(next); break;
                    case '\r':
                    case '\n': // barra no fim da linha: a quebra e o recuo seguinte somem
                        while (i + 1 < raw.Length && char.IsWhiteSpace(raw[i + 1])) i++;
                        break;
                    case 'x' when i + 2 < raw.Length && TryHex(raw.Substring(i + 1, 2), out int code):
                        value.Append((char)code);
                        i += 2;
                        break;
                    case 'u' when TryReadUnicode(raw, i + 1, out string scalar, out int close):
                        value.Append(scalar);
                        i = close;
                        break;
                    default:
                        value.Append('\\').Append(next);
                        break;
                }
            }
            return value.ToString();
        }

        static bool TryHex(string digits, out int code) =>
            int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code);

        static bool TryReadUnicode(string raw, int open, out string scalar, out int close)
        {
            scalar = null;
            close = At(raw, open) == '{' ? raw.IndexOf('}', open) : -1;
            if (close < 0 || !TryHex(raw.Substring(open + 1, close - open - 1), out int code)) return false;
            if (code < 0 || code > 0x10FFFF || (code >= 0xD800 && code <= 0xDFFF)) return false;

            scalar = char.ConvertFromUtf32(code);
            return true;
        }
    }
}
