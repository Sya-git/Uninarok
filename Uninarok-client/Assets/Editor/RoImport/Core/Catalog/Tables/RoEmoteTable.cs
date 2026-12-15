using System;
using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Catalog.Tables
{
    /// <summary>
    /// The emote ids of <c>emotion/emotionlist.lub</c> (PLAN-0008 4.2, 4.3.9; FR-6): the top-level <c>ET_*</c> globals
    /// (<c>ET_SURPRISE = 0</c>) and <c>EMOTION_ORDERLIST</c>, plus the message id and the commands declared by the loader
    /// calls <c>InsertEmotionListTable</c> and <c>InsertEmotionMsgListTable</c> (SPEC-0022 FR-21; PLAN-0022 4.8).
    /// </summary>
    public sealed class RoEmoteTable
    {
        public const string File = "emotionlist.lub";
        const string Prefix = "ET_";

        RoEmoteTable(Dictionary<string, int> ids, int[] order, Dictionary<int, int> messageIds,
                     Dictionary<int, IReadOnlyList<string>> commands)
        {
            Ids = ids;
            Order = order;
            MessageIds = messageIds;
            Commands = commands;
        }

        /// <summary><c>ET_SURPRISE</c> → 0.</summary>
        public IReadOnlyDictionary<string, int> Ids { get; }

        /// <summary><c>EMOTION_ORDERLIST</c>: the emote ids in the order of the client's emote window (empty when absent).</summary>
        public IReadOnlyList<int> Order { get; }

        /// <summary>Emote id → message id (<c>MSI_EMOTION_*</c>) of its command; an emote declared with <c>-1</c> is left out.</summary>
        public IReadOnlyDictionary<int, int> MessageIds { get; }

        /// <summary>
        /// Emote id → the literal commands the list declares for it, in file order (<c>"/delight"</c>, <c>"/e1"</c>). The
        /// command taken from the message table (<c>c_GetMsgString</c>) is not here: see <see cref="MessageIds"/>.
        /// </summary>
        public IReadOnlyDictionary<int, IReadOnlyList<string>> Commands { get; }

        public static bool TryRead(string lua, out RoEmoteTable table, out string reason)
        {
            table = null;
            if (!RoLuaTables.TryRead(lua, File, null, null, out var chunk, out reason)) return false;

            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var kv in chunk.Globals)
                if (kv.Key.StartsWith(Prefix, StringComparison.Ordinal) && kv.Value.TryGetInteger(out long id)) ids[kv.Key] = (int)id;
            if (ids.Count == 0)
            {
                reason = $"{File}: no {Prefix}* ids";
                return false;
            }

            var order = new List<int>();
            if (chunk.TryGetTable("EMOTION_ORDERLIST", out var list))
                foreach (var item in list.Items)
                    if (item.TryGetInteger(out long id)) order.Add((int)id);
            var messageIds = new Dictionary<int, int>();
            var commands = new Dictionary<int, List<string>>();
            foreach (var call in chunk.Calls)
            {
                if (!call.TryGetInteger(0, out int emote)) continue;
                if (call.Name == "InsertEmotionListTable")
                {
                    if (call.TryGetInteger(1, out int message) && message >= 0) messageIds[emote] = message;
                }
                else if (call.Name == "InsertEmotionMsgListTable" && call.Arguments.Count > 1 && call.Arguments[1] != null &&
                         call.Arguments[1].TryGetString(out string command))
                {
                    if (!commands.TryGetValue(emote, out var declared)) commands[emote] = declared = new List<string>();
                    declared.Add(command);
                }
            }

            var read = new Dictionary<int, IReadOnlyList<string>>(commands.Count);
            foreach (var kv in commands) read[kv.Key] = kv.Value;
            table = new RoEmoteTable(ids, order.ToArray(), messageIds, read);
            return true;
        }
    }
}
