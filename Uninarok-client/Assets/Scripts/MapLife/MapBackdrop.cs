using System;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// O fundo do mapa na câmera do jogo (PLAN-0006 4.12, SPEC-0006 FR-34): onde não há geometria a tela mostra a cor de
    /// limpeza, preta ou a <c>BG_Color</c>. <see cref="Apply"/> guarda o estado anterior da câmera; <see cref="Reset"/> o devolve.
    /// </summary>
    public static class MapBackdrop
    {
        /// <summary>Põe <c>clearFlags = SolidColor</c> e a cor de fundo dos settings na câmera, guardando o estado anterior.</summary>
        public static void Apply(Camera camera, MapSettings settings)
            => throw new NotImplementedException("pending T12.9");

        /// <summary>Devolve à câmera o estado guardado por <see cref="Apply"/>; sem estado guardado, não faz nada.</summary>
        public static void Reset(Camera camera)
            => throw new NotImplementedException("pending T12.9");
    }
}
