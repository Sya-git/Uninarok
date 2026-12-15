using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Uninarok.World.Chat;
using Uninarok.World.View;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// Os comandos de dev, digitados no chat (SPEC-0022 FR-31; plano §4.4 e §4.10, D5): o chat tenta esta fonte quando o nome
    /// não é um comando do jogo. Só dev; outras specs acrescentam os seus com <see cref="Add"/> e <see cref="AddWithArguments"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class DevCommandLine : MonoBehaviour, IChatCommandSource
    {
        readonly Dictionary<string, Func<string, string>> _commands = new Dictionary<string, Func<string, string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Respostas que chegam depois da execução, como o fim de uma carga.</summary>
        public event Action<string> Replied;

        internal void Use(WorldBootstrap world) =>
            Register(() => world != null && world.Session != null ? world.Session.Inventory : null);

        /// <summary>O <c>/drop</c>, sobre o inventário.</summary>
        internal void Register(Func<OwnInventory> inventory) => AddWithArguments("/drop", arguments => Drop(inventory?.Invoke(), arguments));

        internal void Show(string message)
        {
            if (!string.IsNullOrEmpty(message)) Replied?.Invoke(message);
        }

        // SPEC-0010 FR-20, SPEC-0026 FR-6, FR-11: "/drop item [amount]" é arrastar o item para fora do inventário; sozinho, lista
        // os itens. Só os não vestidos; do item pedido, o de menor índice.
        static string Drop(OwnInventory inventory, string arguments)
        {
            if (inventory == null) return "no character";
            var parts = arguments.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                string list = string.Join(", ", Unworn(inventory).Select(i => $"{i.ItemId} x{i.Amount}"));
                return list.Length > 0 ? list : "no items";
            }
            ushort amount = 1;
            if (parts.Length > 2 || !uint.TryParse(parts[0], out uint item) || parts.Length == 2 && (!ushort.TryParse(parts[1], out amount) || amount == 0)) return "/drop item [amount]";
            foreach (var held in Unworn(inventory))
            {
                if (held.ItemId != item) continue;
                if (amount > held.Amount) return $"only {held.Amount} of item {item}";
                return inventory.Drop(held.Index, amount) ? null : "not now";
            }
            return "no item " + item;
        }

        static IEnumerable<InventoryItem> Unworn(OwnInventory inventory)
        {
            for (int index = OwnInventory.FirstIndex; index < OwnInventory.FirstIndex + OwnInventory.Capacity; index++)
                if (inventory.TryGet((ushort)index, out var item) && item.WornAt == 0) yield return item;
        }

        /// <summary>Adds a command; what it returns is shown, null shows nothing.</summary>
        public void Add(string name, Func<string> run)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            AddWithArguments(name, arguments => arguments.Length == 0 ? run() : $"{name} takes nothing");
        }

        /// <summary>Adds a command that gets what follows its name.</summary>
        public void AddWithArguments(string name, Func<string, string> run) => _commands[name ?? throw new ArgumentNullException(nameof(name))] = run ?? throw new ArgumentNullException(nameof(run));

        /// <summary>false quando o nome não é de um comando de dev; <paramref name="reply"/> null não mostra nada.</summary>
        public bool TryRun(string line, out string reply)
        {
            reply = null;
            line = (line ?? string.Empty).Trim();
            int space = line.IndexOf(' ');
            string name = space < 0 ? line : line.Substring(0, space);
            if (!_commands.TryGetValue(name, out var run)) return false;
            reply = run(space < 0 ? string.Empty : line.Substring(space + 1).Trim());
            return true;
        }
    }
}
