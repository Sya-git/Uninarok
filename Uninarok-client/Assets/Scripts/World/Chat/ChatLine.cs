using System;

namespace Uninarok.World.Chat
{
    /// <summary>
    /// O que uma linha mostra e o que uma aba aceita (SPEC-0022 FR-6). <see cref="None"/> numa linha: entra em todas as
    /// abas.
    /// </summary>
    [Flags]
    public enum ChatCategory : byte { None = 0, Talk = 1, Whisper = 2, Notice = 4, Item = 8, Exp = 16, SkillFail = 32 }

    /// <summary>Tipo da linha, que define a cor dela na janela (SPEC-0022 FR-7).</summary>
    public enum ChatKind : byte { OwnTalk, Talk, Whisper, Notice, Gain, Error, Party }

    /// <summary>Uma linha do chat (SPEC-0022, plano §4.2). Não é alterada depois de entrar no <see cref="ChatLog"/>.</summary>
    public sealed class ChatLine
    {
        public ChatKind Kind;
        public ChatCategory Category;
        public string Text;
        /// <summary>Cor pedida pelo servidor; null usa a cor do <see cref="Kind"/>.</summary>
        public uint? Color;
        /// <summary>Só para texto do servidor: os códigos <c>^RRGGBB</c> valem como cor.</summary>
        public bool Markup;
    }
}
