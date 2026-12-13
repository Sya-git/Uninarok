using System;

namespace Uninarok.World
{
    /// <summary>
    /// O texto do nome de um alvo (SPEC-0021 FR-7, FR-8, FR-9; PLAN-0021 4.7). Puro: recebe o que já foi buscado no
    /// cache e nas tabelas do cliente. Cria uma string nova a cada chamada; quem exibe compõe só quando o dado muda e
    /// a guarda. Duas linhas vêm na mesma string, separadas por <c>\n</c>. Devolve nulo quando não há nada a mostrar.
    /// Stub: a implementação é da T4.9.
    /// </summary>
    public static class TargetNameFormat
    {
        /// <summary>
        /// O texto de uma unidade. <paramref name="name"/> nulo: nome ainda desconhecido. <paramref name="title"/> é o
        /// texto do título do jogador, nulo ou vazio quando não há.
        /// </summary>
        public static string Unit(TargetKind kind, UnitName name, string title) => throw new NotImplementedException();

        /// <summary>
        /// O texto de um item no chão. <paramref name="template"/> é a mensagem 183 do cliente e
        /// <paramref name="itemName"/> o nome que o <c>ItemDatabase</c> dá, identificado ou não.
        /// </summary>
        public static string Item(string template, string itemName, int amount) => throw new NotImplementedException();
    }
}
