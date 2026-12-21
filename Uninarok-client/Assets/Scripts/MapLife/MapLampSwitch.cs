#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// A chave de dev das lâmpadas do mapa (SPEC-0006 FR-28, PLAN-0006 4.14): liga e desliga os <c>Light</c> do grupo
    /// <c>Lights</c> do mapa e o global <c>_RoLampsOn</c> (a soma das lâmpadas no <c>RoLit</c>), para medir o custo da
    /// diferença. A lista de <c>Light</c> é montada uma vez em <see cref="Bind"/>; ligar e desligar não aloca. Só existe no
    /// editor e em builds de desenvolvimento. Só na thread principal (API do Unity).
    /// </summary>
    public sealed class MapLampSwitch
    {
        /// <summary>Nome do grupo de lâmpadas sob o objeto do mapa (com ou sem a contagem: <c>Lights (21)</c>).</summary>
        const string GroupName = "Lights";

        readonly List<Light> _lights = new List<Light>(32);
        bool _on = true;

        /// <summary>Verdadeiro com as lâmpadas ligadas (o padrão).</summary>
        public bool IsOn => _on;

        /// <summary>Quantos <c>Light</c> a chave guarda.</summary>
        public int Count => _lights.Count;

        /// <summary>
        /// Guarda os <c>Light</c> do grupo <c>Lights</c> do mapa (e os deixa no estado atual da chave). Sem mapa ou sem o
        /// grupo, a lista fica vazia e a chave só escreve o global.
        /// </summary>
        public void Bind(MapRoot root)
        {
            _lights.Clear();
            if (root == null) return;
            var t = root.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                var group = t.GetChild(i);
                if (!IsLightsGroup(group.name)) continue;
                group.GetComponentsInChildren(true, _lights);
                break;
            }
            Apply();
        }

        /// <summary>Esquece os <c>Light</c> (ao sair do mapa). O estado da chave continua.</summary>
        public void Clear() => _lights.Clear();

        /// <summary>Liga ou desliga as lâmpadas.</summary>
        public void Set(bool on)
        {
            _on = on;
            Apply();
        }

        /// <summary>Inverte o estado e o devolve.</summary>
        public bool Toggle()
        {
            Set(!_on);
            return _on;
        }

        void Apply()
        {
            for (int i = 0; i < _lights.Count; i++)
            {
                var light = _lights[i];
                if (light != null) light.enabled = _on;   // destruído com a cena: ignora
            }
            MapLamps.SetOn(_on);
        }

        static bool IsLightsGroup(string name) =>
            name == GroupName || name.StartsWith(GroupName + " (", System.StringComparison.Ordinal);
    }
}
#endif
