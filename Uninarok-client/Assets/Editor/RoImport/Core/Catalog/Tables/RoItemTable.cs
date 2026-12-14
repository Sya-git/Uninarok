using System;
using System.Collections.Generic;
using Uninarok.RoImport.Core.Catalog.Lua;

namespace Uninarok.RoImport.Core.Catalog.Tables
{
    /// <summary>Which language's item table feeds ground items and equipment lookups (SPEC-0008 FR-12, OQ-4; PLAN-0008 4.8).</summary>
    public enum RoItemTableLanguage
    {
        Portuguese,
        English,
        Spanish,
    }

    /// <summary>The fields of one item the catalog (PLAN-0008 4.2) and the item data (PLAN-0021 4.2) use.</summary>
    public readonly struct RoItemInfo
    {
        public RoItemInfo(string identifiedResource, string unidentifiedResource, int classNum,
            string identifiedName = null, string unidentifiedName = null, int slotCount = 0,
            string[] identifiedDescription = null, string[] unidentifiedDescription = null)
        {
            IdentifiedResource = identifiedResource;
            UnidentifiedResource = unidentifiedResource;
            ClassNum = classNum;
            IdentifiedName = identifiedName;
            UnidentifiedName = unidentifiedName;
            SlotCount = slotCount;
            _identifiedDescription = identifiedDescription;
            _unidentifiedDescription = unidentifiedDescription;
        }

        readonly string[] _identifiedDescription;
        readonly string[] _unidentifiedDescription;

        /// <summary><c>identifiedResourceName</c>: the sprite name of the identified item (<c>빨간포션</c>), or null.</summary>
        public string IdentifiedResource { get; }
        /// <summary><c>unidentifiedResourceName</c>, or null.</summary>
        public string UnidentifiedResource { get; }
        /// <summary><c>ClassNum</c>: the view id of a weapon, headgear, garment or shield, 0 when none (sprite-catalog.md §2.1).</summary>
        public int ClassNum { get; }
        /// <summary><c>identifiedDisplayName</c>: o nome mostrado do item identificado, ou null.</summary>
        public string IdentifiedName { get; }
        /// <summary><c>unidentifiedDisplayName</c>, ou null.</summary>
        public string UnidentifiedName { get; }
        /// <summary><c>slotCount</c>: número de slots de carta, 0 quando não há.</summary>
        public int SlotCount { get; }
        /// <summary><c>identifiedDescriptionName</c>: as linhas como estão no arquivo (com <c>^RRGGBB</c>); vazia quando não há.</summary>
        public IReadOnlyList<string> IdentifiedDescription => _identifiedDescription ?? Array.Empty<string>();
        /// <summary><c>unidentifiedDescriptionName</c>, como <see cref="IdentifiedDescription"/>.</summary>
        public IReadOnlyList<string> UnidentifiedDescription => _unidentifiedDescription ?? Array.Empty<string>();
    }

    /// <summary>
    /// The client's item table (<c>System/iteminfo_new.lub</c> and its <c>english/</c>, <c>spanish/</c> copies; global
    /// <c>tbl</c>, T0.3), reduced while parsing to <c>identifiedResourceName</c>, <c>unidentifiedResourceName</c> and
    /// <c>ClassNum</c> (<see cref="RoLuaOptions.SkipField"/>; FR-4, FR-5, FR-12), mais <c>identifiedDisplayName</c>,
    /// <c>unidentifiedDisplayName</c> e <c>slotCount</c> (SPEC-0021 FR-9; PLAN-0021 4.2), e as linhas de
    /// <c>identifiedDescriptionName</c> e <c>unidentifiedDescriptionName</c> (SPEC-0026 FR-9; PLAN-0026 4.9). As strings
    /// repetidas são compartilhadas entre itens.
    /// </summary>
    public sealed class RoItemTable
    {
        const string Identified = "identifiedResourceName";
        const string Unidentified = "unidentifiedResourceName";
        const string ClassNumField = "ClassNum";
        const string IdentifiedDisplay = "identifiedDisplayName";
        const string UnidentifiedDisplay = "unidentifiedDisplayName";
        const string SlotCountField = "slotCount";
        const string IdentifiedDescriptionField = "identifiedDescriptionName";
        const string UnidentifiedDescriptionField = "unidentifiedDescriptionName";

        readonly int[] _ids;
        readonly RoItemInfo[] _items;

        RoItemTable(int[] ids, RoItemInfo[] items)
        {
            _ids = ids;
            _items = items;
        }

        /// <summary>The item ids, ascending.</summary>
        public IReadOnlyList<int> ItemIds => _ids;

        public int Count => _ids.Length;

        /// <summary>The file of a language's table, relative to the <c>System</c> folder.</summary>
        public static string FileName(RoItemTableLanguage language)
        {
            switch (language)
            {
                case RoItemTableLanguage.Portuguese: return "iteminfo_new.lub";
                case RoItemTableLanguage.English: return "english/iteminfo_new.lub";
                case RoItemTableLanguage.Spanish: return "spanish/iteminfo_new.lub";
                default: throw new ArgumentOutOfRangeException(nameof(language), language, null);
            }
        }

        public bool TryGet(int itemId, out RoItemInfo info)
        {
            int i = Array.BinarySearch(_ids, itemId);
            info = i >= 0 ? _items[i] : default;
            return i >= 0;
        }

        public static bool TryRead(string lua, string file, out RoItemTable table, out string reason)
        {
            table = null;
            var options = new RoLuaOptions { SkipField = name => !IsKept(name) };
            if (!RoLuaTables.TryRead(lua, file, options, null, out var chunk, out reason)) return false;
            if (!RoLuaTables.TryTable(chunk, "tbl", file, out var tbl, out reason)) return false;

            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            var ids = new List<int>(tbl.Indexed.Count);
            foreach (var key in tbl.Indexed.Keys)
                if (key >= 0 && key <= int.MaxValue) ids.Add((int)key);
            ids.Sort();

            var items = new RoItemInfo[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                if (!(tbl.Indexed[ids[i]] is RoLuaTable item))
                {
                    reason = $"{file}: item {ids[i]} is not a table";
                    return false;
                }
                items[i] = new RoItemInfo(Shared(item, Identified, names), Shared(item, Unidentified, names), Integer(item, ClassNumField),
                    Shared(item, IdentifiedDisplay, names), Shared(item, UnidentifiedDisplay, names), Integer(item, SlotCountField),
                    Lines(item, IdentifiedDescriptionField, names), Lines(item, UnidentifiedDescriptionField, names));
            }
            table = new RoItemTable(ids.ToArray(), items);
            return true;
        }

        static bool IsKept(string field) =>
            field == Identified || field == Unidentified || field == ClassNumField
            || field == IdentifiedDisplay || field == UnidentifiedDisplay || field == SlotCountField
            || field == IdentifiedDescriptionField || field == UnidentifiedDescriptionField;

        static int Integer(RoLuaTable item, string field) =>
            item.TryGet(field, out var v) && v.TryGetInteger(out long n) ? (int)n : 0;

        static string Shared(RoLuaTable item, string field, Dictionary<string, string> names) =>
            item.TryGet(field, out var v) && v.TryGetString(out string s) && s.Length > 0 ? Share(s, names) : null;

        // As linhas vazias são mantidas: separam parágrafos da descrição.
        static string[] Lines(RoLuaTable item, string field, Dictionary<string, string> names)
        {
            if (!item.TryGet(field, out var v) || !(v is RoLuaTable list) || list.Items.Count == 0) return null;
            var lines = new string[list.Items.Count];
            for (int i = 0; i < lines.Length; i++)
                lines[i] = list.Items[i].TryGetString(out string s) ? Share(s, names) : string.Empty;
            return lines;
        }

        static string Share(string s, Dictionary<string, string> names)
        {
            if (names.TryGetValue(s, out string shared)) return shared;
            names[s] = s;
            return s;
        }
    }
}
