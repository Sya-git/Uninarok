using System;
using UnityEngine;

namespace Uninarok.Map
{
    /// <summary>
    /// Um emissor de partículas do mapa, vindo do <c>effecttool</c> do cliente (PLAN-0006 4.15, 4.16; SPEC-0006 FR-29). Só dados:
    /// posição e vetores já no espaço Unity, mistura em códigos de mistura do D3D (os do <c>EffectBlend</c>). Os pares são
    /// {mínimo, máximo}. A cor é normalizada (0 a 1). Os extras (<c>billboardOff</c>, <c>rotateAngle</c>, <c>scale</c>, <c>eternity</c>) são guardados como no
    /// <c>effecttool</c>; quem os usa é o <c>MapEmitters</c>.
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
        /// <summary>Extras do <c>effecttool</c>: sem billboard, ângulo de rotação (graus, espaço Unity), escala {x,y} e emissor eterno.</summary>
        public bool billboardOff, eternity;
        public Vector3 rotateAngle;
        public Vector2 scale;
    }
}
