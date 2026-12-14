using System;
using System.Collections.Generic;
using Uninarok.UI;

namespace Uninarok.World.UI.Chat
{
    /// <summary>O jogador sobre quem o menu foi pedido; <see cref="Name"/> é null enquanto o nome não chegou.</summary>
    public readonly struct PlayerMenuTarget
    {
        public readonly uint UnitId;
        public readonly string Name;

        public PlayerMenuTarget(uint unitId, string name)
        {
            UnitId = unitId;
            Name = name;
        }
    }

    // SPEC-0022 FR-36; PLAN-0022 4.11, D11. As opções do menu do jogador no mapa: cada spec registra as suas, sem editar o
    // chat. Thread principal.
    public sealed class PlayerMenu
    {
        readonly List<(int Order, Func<PlayerMenuTarget, UiMenuItem?> Item)> _options =
            new List<(int, Func<PlayerMenuTarget, UiMenuItem?>)>();

        /// <summary>
        /// Registra uma opção na posição <paramref name="order"/> (crescente; empate segue o registro). <paramref name="item"/>
        /// devolve null quando a opção não vale para o alvo.
        /// </summary>
        public void Add(int order, Func<PlayerMenuTarget, UiMenuItem?> item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            int at = _options.Count;
            while (at > 0 && _options[at - 1].Order > order) at--;
            _options.Insert(at, (order, item));
        }

        /// <summary>As opções que valem para <paramref name="target"/>, em ordem.</summary>
        public IReadOnlyList<UiMenuItem> Build(in PlayerMenuTarget target)
        {
            var items = new List<UiMenuItem>(_options.Count);
            foreach (var option in _options)
            {
                UiMenuItem? item = option.Item(target);
                if (item.HasValue) items.Add(item.Value);
            }

            return items;
        }
    }
}
