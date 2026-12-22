using System.Collections.Generic;
using UnityEngine;
using Uninarok.RoImport.Core.Catalog.Lua;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>
    /// Lê <c>MapSkyData["&lt;mapa&gt;.rsw"]</c> do <c>mapskydata.lub</c> (PLAN-0006 4.15; FR-30, FR-34). Pura. Mapa sem entrada
    /// devolve verdadeiro com <paramref name="entry"/> nulo (ausência não é erro, sem aviso); campo de nuvem faltando usa o
    /// padrão (zero) e acrescenta um aviso a <paramref name="warnings"/>. <c>BG_Color</c>, <c>Star_Effect</c> e <c>BG_Fog</c>
    /// faltando são normais (nem toda entrada os tem) e não avisam. <c>Old_Cloud_Effect</c> é ignorado.
    /// </summary>
    public static class RoSkyTable
    {
        public static bool TryParse(RoLuaChunk chunk, string map, out RoSkyEntry entry, out string reason,
                                    ICollection<string> warnings = null)
        {
            entry = null;
            reason = null;
            if (!chunk.TryGetTable("MapSkyData", out var all)) { reason = "a tabela MapSkyData não existe"; return false; }
            if (!all.TryGet(map + ".rsw", out var value) || !(value is RoLuaTable e)) return true;

            bool hasBg = false;
            Vector3 bg = default;
            if (e.TryGet("BG_Color", out var c) && RoLuaTableReads.TryNumbers(c, 3, out var n))
            {
                hasBg = true;
                bg = new Vector3((float)n[0], (float)n[1], (float)n[2]);
            }

            var clouds = new List<RoSkyCloud>();
            if (e.TryGet("Cloud_Effect", out var ce) && ce is RoLuaTable layers)
            {
                foreach (long key in RoLuaTableReads.SortedKeys(layers))
                {
                    layers.TryGet(key, out var layer);
                    if (layer is RoLuaTable l) clouds.Add(ReadCloud(l, map, key, warnings));
                    else warnings?.Add($"{map}.rsw Cloud_Effect[{key}]: a camada não é uma tabela, ignorada");
                }
            }

            entry = new RoSkyEntry(hasBg, bg, Flag(e, "Star_Effect"), Flag(e, "BG_Fog"), clouds.ToArray());
            return true;
        }

        static bool Flag(RoLuaTable e, string field)
        {
            if (!e.TryGet(field, out var v)) return false;
            if (v is RoLuaBoolean b) return b.Value;
            return RoLuaTableReads.TryScalar(v, out double d) && d != 0;
        }

        static RoSkyCloud ReadCloud(RoLuaTable l, string map, long index, ICollection<string> warnings)
        {
            string at = $"{map}.rsw Cloud_Effect[{index}]";
            Vector3 color = default;
            if (l.TryGet("Color", out var c) && RoLuaTableReads.TryNumbers(c, 3, out var n)) color = new Vector3((float)n[0], (float)n[1], (float)n[2]);
            else warnings?.Add($"{at}: o campo Color falta ou está malformado, usei o padrão");

            return new RoSkyCloud(Num(l, "Num", at, warnings), Num(l, "CullDist", at, warnings), Num(l, "Size", at, warnings),
                Num(l, "Size_Extra", at, warnings), Num(l, "Expand_Rate", at, warnings), Num(l, "Alpha_Inc_Time", at, warnings),
                Num(l, "Alpha_Inc_Time_Extra", at, warnings), Num(l, "Alpha_Inc_Speed", at, warnings), Num(l, "Alpha_Dec_Time", at, warnings),
                Num(l, "Alpha_Dec_Time_Extra", at, warnings), Num(l, "Alpha_Dec_Speed", at, warnings), Num(l, "Height", at, warnings),
                Num(l, "Height_Extra", at, warnings), color);
        }

        static float Num(RoLuaTable l, string field, string at, ICollection<string> warnings)
        {
            if (l.TryGet(field, out var v) && RoLuaTableReads.TryScalar(v, out double d)) return (float)d;
            warnings?.Add($"{at}: o campo {field} falta ou está malformado, usei o padrão");
            return 0f;
        }
    }
}
