using System.Collections.Generic;
using Uninarok.RoImport.Core.Catalog.Lua;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>
    /// Leituras comuns dos intérpretes de <c>effecttool</c> e <c>mapskydata</c> (T15.4): valores posicionais de números,
    /// escalares que vêm sozinhos ou em tabela de um número, e as chaves inteiras de uma tabela de entradas. Puro.
    /// </summary>
    internal static class RoLuaTableReads
    {
        /// <summary>Os números de uma tabela posicional; falso se não for tabela, ou se faltar ou sobrar algo que não seja número.</summary>
        public static bool TryNumbers(RoLuaValue value, int count, out double[] numbers)
        {
            numbers = null;
            if (!(value is RoLuaTable table) || table.Items.Count < count) return false;
            var result = new double[count];
            for (int i = 0; i < count; i++)
                if (!table.Items[i].TryGetNumber(out result[i])) return false;
            numbers = result;
            return true;
        }

        /// <summary>Um número que vem sozinho ou como primeiro item de uma tabela (<c>speed = { 4 }</c>).</summary>
        public static bool TryScalar(RoLuaValue value, out double number)
        {
            if (value != null && value.TryGetNumber(out number)) return true;
            if (TryNumbers(value, 1, out var one)) { number = one[0]; return true; }
            number = 0;
            return false;
        }

        /// <summary>As chaves inteiras de uma tabela (posicionais e <c>[k]</c>), em ordem crescente.</summary>
        public static List<long> SortedKeys(RoLuaTable table)
        {
            var keys = new List<long>(table.Indexed.Keys);
            for (int i = 1; i <= table.Items.Count; i++) keys.Add(i);
            keys.Sort();
            return keys;
        }
    }
}
