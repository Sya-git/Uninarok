using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Emissores do mapa (PLAN-0006 4.16; SPEC-0006 FR-17, FR-29): um <c>ParticleSystem</c> por <see cref="MapEmitter"/> e os
    /// avisos de preset ausente. Esqueleto da T15.2; as T15.8 e T15.9 implementam. Thread principal.
    /// </summary>
    public static class MapEmitters
    {
        /// <summary>Cria o <c>ParticleSystem</c> do emissor sob <paramref name="parent"/>, com os valores do <paramref name="emitter"/>.</summary>
        public static ParticleSystem Create(in MapEmitter emitter, Transform parent) => throw new NotImplementedException();

        /// <summary>
        /// Dá um aviso por id de preset ausente (<paramref name="exists"/> falso), nomeando o mapa; ids repetidos avisam uma vez.
        /// Devolve quantos ids distintos faltam.
        /// </summary>
        public static int WarnMissingPresets(string map, IEnumerable<int> presets, Func<int, bool> exists, Action<string> warn) =>
            throw new NotImplementedException();
    }
}
