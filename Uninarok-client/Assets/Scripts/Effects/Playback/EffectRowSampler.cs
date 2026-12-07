using System;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>Uma cópia de `part` ou `spr` em um instante (SPEC-0012 FR-12, plano 4.13).</summary>
    [Serializable] public struct EffectRowSample
    {
        public bool Visible; public Vector3 Pivot;                         // mundo
        public Vector2 Size; public float AngleDegrees; public Color Color; public int Texture;   // Size em unidades; com sprite: fator do tamanho natural (porcentagem / 100)
        public bool Ray;                                                   // circlePattern: o quad parte do centro
    }

    /// <summary>Uma cópia de `ring` em um instante (plano 4.13, D51).</summary>
    public struct EffectRingSample
    {
        public bool Visible; public Vector3 Center;                        // mundo, já com RingOffset
        public float TopRadius, BottomRadius, Height, SpinDegrees;         // unidades e graus
        public Vector3 Tilt; public Color Color;
        public int ShownSides, TotalSides; public float UPerSide;          // u do lado i = i × UPerSide
    }

    /// <summary>
    /// Amostragem das linhas `part`, `ring` e `spr` (SPEC-0012 FR-12, FR-13, FR-9; plano 4.13), pura e sem alocação.
    /// Stubs: `part` e a repetição são da T13.6; `ring` e sprites, da T13.7.
    /// </summary>
    public static class EffectRowSampler
    {
        public static int CopyCount(EffectRowData d, int hits, EffectSettings s) => throw new NotImplementedException();

        /// <summary>Nascimento da cópia em segundos de efeito.</summary>
        public static float CopyBirth(EffectRowData d, int copy) => throw new NotImplementedException();

        public static float CopyLife(EffectRowData d, int copy, uint seed) => throw new NotImplementedException();

        /// <summary>Última cópia nascida mais a sua vida.</summary>
        public static float Length(EffectRowData d, int hits, uint seed, EffectSettings s) => throw new NotImplementedException();

        public static void Sample(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                  in Vector3 anchor, in Vector3 other, in EffectView view, out EffectRowSample q)
            => throw new NotImplementedException();

        public static void SampleRing(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                      in Vector3 anchor, out EffectRingSample r)
            => throw new NotImplementedException();

        /// <summary>Segundos entre dois ciclos de uma linha que repete (D51).</summary>
        public static float CyclePeriod(EffectRowData d, EffectSettings s, int hits, uint seed) => throw new NotImplementedException();

        // Sprites (D51): `frames` e `actFrameMs` são os da ação devolvida por SpriteAction, lidos pelo chamador no SpriteAnimation.
        public static int SpriteAction(EffectRowData d, int copy, uint seed) => throw new NotImplementedException();

        /// <summary>Vida de uma cópia de `spr`, em segundos.</summary>
        public static float SpriteLife(EffectRowData d, EffectSettings s, int copy, uint seed, int frames, float actFrameMs)
            => throw new NotImplementedException();

        /// <summary>Quadro de uma cópia de `spr`; false = terminou.</summary>
        public static bool SampleSpriteFrame(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                             int frames, float actFrameMs, out int frame)
            => throw new NotImplementedException();

        /// <summary>Quadro do sprite de uma linha `part`.</summary>
        public static int PartSpriteFrame(EffectRowData d, float copyAge, int frames, float actFrameMs)
            => throw new NotImplementedException();
    }
}
