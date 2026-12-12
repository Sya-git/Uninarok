using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Catalog.Tables
{
    /// <summary>
    /// A tabela de sons de acerto de <c>weapontable.lub</c> (SPEC-0017 FR-4; PLAN-0017 4.4): <c>WeaponHitWaveNameTable</c>,
    /// lida com as constantes de <c>Weapon_IDs</c>.
    /// </summary>
    public static class RoWeaponHitTable
    {
        /// <summary>
        /// Lê as entradas da tabela em ordem de tipo, sem filtrar: um tipo sem entrada não aparece, e o limite de tipos é de
        /// quem importa. <c>Name</c> é a constante do tipo (<c>WEAPONTYPE_BOW</c>), vazio se não houver.
        /// </summary>
        public static bool TryRead(string lua, out IReadOnlyList<(int Type, string Name, string Wav)> rows, out string reason)
        {
            const string file = RoViewIdTables.WeaponTableFile;
            rows = null;
            if (!RoLuaTables.TryRead(lua, file, null, null, out var chunk, out reason)) return false;
            if (!RoLuaTables.TryTable(chunk, "Weapon_IDs", file, out var ids, out reason)) return false;
            if (!RoLuaTables.TryTable(chunk, "WeaponHitWaveNameTable", file, out var waves, out reason)) return false;

            var names = new Dictionary<int, string>();
            foreach (var kv in RoLuaTables.Constants(ids))
                if (!names.ContainsKey(kv.Value)) names.Add(kv.Value, kv.Key);

            var list = new List<(int Type, string Name, string Wav)>();
            foreach (var kv in RoLuaTables.Names(waves))
                list.Add((kv.Key, names.TryGetValue(kv.Key, out string name) ? name : string.Empty, kv.Value));
            if (list.Count == 0)
            {
                reason = $"{file}: WeaponHitWaveNameTable has no entries";
                return false;
            }
            list.Sort((a, b) => a.Type.CompareTo(b.Type));
            rows = list;
            return true;
        }
    }
}
