namespace Uninarok.World.Chat
{
    /// <summary>
    /// As preferências do chat lembradas neste computador (SPEC-0022, plano §4.4 e §4.5). Quem as guarda é a interface.
    /// </summary>
    public interface IChatPrefs
    {
        /// <summary>FR-32: campo de mensagem sempre focado; falso, o modo do Enter.</summary>
        bool AlwaysFocus { get; set; }

        /// <summary>FR-5: altura do histórico da janela; 0, nenhuma escolhida ainda.</summary>
        float Height { get; set; }

        /// <summary>FR-5: janela escondida pelo jogador.</summary>
        bool Hidden { get; set; }

        /// <summary>FR-19: um liga e desliga ou volume de <see cref="ChatOptions"/>, pelo nome da preferência.</summary>
        int GetOption(string name, int fallback);

        void SetOption(string name, int value);
    }
}
