using System;
using UnityEngine;
using Uninarok.Map;
using Uninarok.MapLife;
using Uninarok.World.View;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// <c>/lamps [on|off]</c> (SPEC-0006 FR-28, plano 4.14): liga ou desliga as lâmpadas do mapa; sem argumento alterna.
    /// Só dev (guarda no assembly).
    /// </summary>
    internal sealed class MapDevCommands
    {
        readonly MapLampSwitch _switch;

        internal MapDevCommands(MapLampSwitch lampSwitch)
        {
            _switch = lampSwitch ?? throw new ArgumentNullException(nameof(lampSwitch));
        }

        /// <summary>Adiciona <c>/lamps</c> à linha de comando de um mundo; a chave acompanha o mapa carregado.</summary>
        internal static MapDevCommands Register(DevCommandLine line, WorldBootstrap world)
        {
            var commands = new MapDevCommands(new MapLampSwitch());
            world.MapChanged += map => commands.OnMapChanged(map);
            if (world.Map != null) commands.OnMapChanged(world.Map);
            line.AddWithArguments("/lamps", commands.Run);
            return commands;
        }

        // Mapa novo: guarda os Light do MapRoot dele; sem mapa: esquece (LeaveMap).
        void OnMapChanged(MapData map)
        {
            if (map == null) { _switch.Clear(); return; }
            foreach (var root in UnityEngine.Object.FindObjectsByType<MapRoot>())
            {
                if (root.Data != map) continue;
                _switch.Bind(root);
                return;
            }
            _switch.Clear();
        }

        /// <summary>Executa <c>/lamps</c>; devolve a mensagem a mostrar.</summary>
        internal string Run(string args)
        {
            var arg = (args ?? string.Empty).Trim();
            if (arg.Length == 0) _switch.Toggle();
            else if (string.Equals(arg, "on", StringComparison.OrdinalIgnoreCase)) _switch.Set(true);
            else if (string.Equals(arg, "off", StringComparison.OrdinalIgnoreCase)) _switch.Set(false);
            else return "usage: /lamps [on|off]";
            return _switch.IsOn ? "lamps on" : "lamps off";
        }
    }
}
