using System;
using System.Collections.Generic;
using Uninarok.RoImport.Core.Catalog.Lua;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>
    /// Lê <c>MapSkyData["&lt;mapa&gt;.rsw"]</c> do <c>mapskydata.lub</c> (PLAN-0006 4.15; FR-30, FR-34). Pura. Esqueleto da T15.2; a
    /// T15.4 implementa. Mapa sem entrada devolve verdadeiro com <paramref name="entry"/> nulo (ausência não é erro); campo faltando
    /// usa o padrão e acrescenta um aviso a <paramref name="warnings"/> (o canal de avisos é escolha do executor da T15.2).
    /// </summary>
    public static class RoSkyTable
    {
        public static bool TryParse(RoLuaChunk chunk, string map, out RoSkyEntry entry, out string reason,
                                    ICollection<string> warnings = null) => throw new NotImplementedException();
    }
}
