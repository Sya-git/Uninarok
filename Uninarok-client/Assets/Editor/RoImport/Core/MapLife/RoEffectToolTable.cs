using System;
using System.Collections.Generic;
using Uninarok.RoImport.Core.Catalog.Lua;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>
    /// Lê a tabela <c>_&lt;mapa&gt;_emitterInfo</c> de um <c>effecttool/&lt;mapa&gt;.lub</c> (PLAN-0006 4.15; FR-29). Pura. Esqueleto
    /// da T15.2; a T15.4 implementa. <paramref name="map"/> é o nome do arquivo sem o <c>@</c> (<c>1@4cdn</c> dá <c>_14cdn_emitterInfo</c>).
    /// Campo faltando usa o padrão e acrescenta um aviso a <paramref name="warnings"/> (escolha do executor da T15.2: o plano não
    /// previa o canal de avisos); mapa sem a tabela devolve falso com o motivo, e quem chama trata isso como ausência.
    /// </summary>
    public static class RoEffectToolTable
    {
        public static bool TryParse(RoLuaChunk chunk, string map, out RoEmitterInfo[] emitters, out string reason,
                                    ICollection<string> warnings = null) => throw new NotImplementedException();
    }
}
