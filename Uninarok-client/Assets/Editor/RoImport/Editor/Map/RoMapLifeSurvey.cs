using System;

namespace Uninarok.RoImport.Editor.Map
{
    /// <summary>
    /// Relatório de vida do mapa (SPEC-0006 FR-25, FR-28, FR-33; PLAN-0006 §4.11): lâmpadas e zonas de água por mapa dos GRFs.
    /// ESQUELETO da T12.10: só a assinatura que os testes usam; a lógica e o menu `Tools/Ragnarok/Reports/Map Life Survey…`
    /// são da T12.11. Só editor.
    /// </summary>
    public static class RoMapLifeSurvey
    {
        /// <summary>
        /// Lê os GRFs (a ordem é a prioridade) e devolve o relatório em Markdown. A tabela por mapa, ordenada por nome (ordinal),
        /// tem as colunas `| Mapa | Fonte | Lâmpadas | Zonas de água | Divisão da água |`, com a divisão como `LxA` (por exemplo `3×9`).
        /// O texto não depende da data nem da execução: duas execuções dão o mesmo texto.
        /// </summary>
        public static string Generate(string[] grfPaths) => throw new NotImplementedException("T12.11");
    }
}
