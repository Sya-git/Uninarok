using System.Collections.Generic;
using UnityEngine;
using Uninarok.RoImport.Core.Catalog.Lua;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>
    /// Lê a tabela <c>_&lt;mapa&gt;_emitterInfo</c> de um <c>effecttool/&lt;mapa&gt;.lub</c> (PLAN-0006 4.15; FR-29, FR-34). Pura.
    /// <paramref name="map"/> é o nome do arquivo sem o <c>@</c> (<c>1@4cdn</c> dá <c>_14cdn_emitterInfo</c>). Campo faltando usa o
    /// padrão (zero, sem textura) e acrescenta um aviso a <paramref name="warnings"/>; mapa sem a tabela devolve falso com o
    /// motivo, e quem chama trata isso como ausência.
    /// </summary>
    public static class RoEffectToolTable
    {
        public static bool TryParse(RoLuaChunk chunk, string map, out RoEmitterInfo[] emitters, out string reason,
                                    ICollection<string> warnings = null)
        {
            emitters = null;
            string tableName = "_" + map.Replace("@", "") + "_emitterInfo";
            if (!chunk.TryGetTable(tableName, out var table))
            {
                reason = $"a tabela {tableName} não existe";
                return false;
            }

            var list = new List<RoEmitterInfo>();
            foreach (long key in RoLuaTableReads.SortedKeys(table))
            {
                table.TryGet(key, out var value);
                if (value is RoLuaTable entry) list.Add(ReadEmitter(entry, tableName, key, warnings));
                else warnings?.Add($"{tableName}[{key}]: a entrada não é uma tabela, ignorada");
            }

            emitters = list.ToArray();
            reason = null;
            return true;
        }

        static RoEmitterInfo ReadEmitter(RoLuaTable e, string tableName, long index, ICollection<string> warnings)
        {
            string at = $"{tableName}[{index}]";
            Vector3 dir1 = Vec3(e, "dir1", at, warnings), dir2 = Vec3(e, "dir2", at, warnings);
            Vector3 gravity = Vec3(e, "gravity", at, warnings), pos = Vec3(e, "pos", at, warnings), radius = Vec3(e, "radius", at, warnings);
            Vector2 rate = Vec2(e, "rate", at, warnings), size = Vec2(e, "size", at, warnings), life = Vec2(e, "life", at, warnings);
            Vector4 color = default;
            if (e.TryGet("color", out var c) && RoLuaTableReads.TryNumbers(c, 4, out var n))
                color = new Vector4((float)n[0], (float)n[1], (float)n[2], (float)n[3]);
            else Missing(warnings, at, "color");

            string texture = null;
            if (!e.TryGet("texture", out var t) || !t.TryGetString(out texture)) Missing(warnings, at, "texture");

            float speed = (float)Scalar(e, "speed", at, warnings, true);
            int srcMode = (int)Scalar(e, "srcmode", at, warnings, true);
            int destMode = (int)Scalar(e, "destmode", at, warnings, true);
            int maxCount = (int)Scalar(e, "maxcount", at, warnings, true);
            bool zEnable = Scalar(e, "zenable", at, warnings, true) != 0;

            // Campos extras: lidos e guardados, sem aviso quando faltam (só alguns emissores os trazem).
            bool billboardOff = Scalar(e, "billboard_off", at, warnings, false) != 0;
            Vector3 rotateAngle = e.TryGet("rotate_angle", out var ra) && RoLuaTableReads.TryNumbers(ra, 3, out var r)
                ? new Vector3((float)r[0], (float)r[1], (float)r[2]) : default;
            Vector2 scale = e.TryGet("scale", out var sc) && RoLuaTableReads.TryNumbers(sc, 2, out var s)
                ? new Vector2((float)s[0], (float)s[1]) : default;
            bool eternity = Scalar(e, "eternity", at, warnings, false) != 0;

            return new RoEmitterInfo(dir1, dir2, gravity, pos, radius, rate, size, life, speed, color, texture, srcMode, destMode,
                                     maxCount, zEnable, billboardOff, rotateAngle, scale, eternity);
        }

        static void Missing(ICollection<string> warnings, string at, string field) =>
            warnings?.Add($"{at}: o campo {field} falta ou está malformado, usei o padrão");

        static Vector3 Vec3(RoLuaTable e, string field, string at, ICollection<string> warnings)
        {
            if (e.TryGet(field, out var v) && RoLuaTableReads.TryNumbers(v, 3, out var n)) return new Vector3((float)n[0], (float)n[1], (float)n[2]);
            Missing(warnings, at, field);
            return default;
        }

        static Vector2 Vec2(RoLuaTable e, string field, string at, ICollection<string> warnings)
        {
            if (e.TryGet(field, out var v) && RoLuaTableReads.TryNumbers(v, 2, out var n)) return new Vector2((float)n[0], (float)n[1]);
            Missing(warnings, at, field);
            return default;
        }

        static double Scalar(RoLuaTable e, string field, string at, ICollection<string> warnings, bool required)
        {
            if (e.TryGet(field, out var v) && RoLuaTableReads.TryScalar(v, out double d)) return d;
            if (required) Missing(warnings, at, field);
            return 0;
        }
    }
}
