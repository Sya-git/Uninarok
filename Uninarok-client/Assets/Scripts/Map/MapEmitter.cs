using System;
using UnityEngine;

namespace Uninarok.Map
{
    /// <summary>
    /// Um emissor de partículas do mapa, vindo do <c>effecttool</c> do cliente (PLAN-0006 4.15, 4.16; SPEC-0006 FR-29). Só dados:
    /// posição e vetores já no espaço Unity, mistura em códigos de mistura do D3D (os do <c>EffectBlend</c>). Os pares são
    /// {mínimo, máximo}. Esqueleto da T15.2; a T15.5 fecha os campos.
    /// </summary>
    [Serializable]
    public struct MapEmitter
    {
        public Vector3 position, dir1, dir2, gravity, radius;
        /// <summary>Partículas por segundo, vida (s) e tamanho: {mínimo, máximo}.</summary>
        public Vector2 rate, life, size;
        public float speed;
        public Color color;
        /// <summary>Nome da textura de efeito, como no arquivo (com ou sem o prefixo <c>effect\</c>).</summary>
        public string texture;
        public int srcMode, destMode, maxCount;
        public bool zEnable;
    }
}
