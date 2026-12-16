using System;
using Uninarok.ClientData;

namespace Uninarok.World
{
    /// <summary>Nome da classe do personagem, pela msgstringtable (SPEC-0025 FR-3, FR-4; PLAN-0025 4.2).</summary>
    public static class JobNames
    {
        /// <summary>Id sem mapeamento ou sem a tabela: o identificador do PlayerJob.</summary>
        public static string Of(short job, bool female, ClientMessageTable table) => throw new NotImplementedException();
    }
}
