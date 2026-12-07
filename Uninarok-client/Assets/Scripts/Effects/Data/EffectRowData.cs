using System;
using UnityEngine;

namespace Uninarok.Effects
{
    public enum EffectRowSpace : byte { ThreeD, TwoD }                 // coluna <2D|3D> de `part`; as duas desenham como billboard de mundo (D43)
    public enum EffectTrajectory : byte { None, ToSrc, FromSrc }        // toSrc: outra → âncora; fromSrc: âncora → outra; os dois: ToSrc
    public enum EffectSidePattern : byte { None, SoulStrike, Drain }

    [Serializable] public struct EffectRange { public float Min, Max; public bool IsFixed => Min == Max; }   // sorteio uniforme em [Min, Max]

    [Serializable] public struct EffectAxis                              // uma dimensão ao longo da vida da cópia
    {
        public EffectRange Start, End;        // valor na ponta inicial e na final (já com a precedência do parser)
        public bool OneDraw;                  // um único sorteio para as duas pontas (posxRand, sizeRandY, sizeRand)
        public bool Smooth;                   // posySmooth, poszSmooth, sizeSmooth: curva suavizada em vez de linear
    }

    [Serializable] public sealed class EffectRowData
    {
        public EffectRowSpace Space;
        // Entidades e trajeto
        public bool AttachedEntity, RotateToTarget; public EffectTrajectory Trajectory; public EffectSidePattern SidePattern;
        public float Arc, Retreat, ZOffsetStart, ZOffset;                 // células
        // Cópias e tempo (ms)
        public int Duplicate = 1;                                          // -1 = uma cópia por golpe (D46)
        public float TimeBetweenDupli = 200f, DelayStart, DelayLate, RepeatDelay;
        public EffectRange Duration = new EffectRange { Min = 1000f, Max = 1000f };   // durationRand → Min < Max
        public bool HasDuration;                                           // a linha escreveu duration ou durationRand com valor legível (D51)
        public bool Repeat;
        // Posição (células: x através, y ao longo, z altura) e tamanho (part: pixels STR; sprite: porcentagem)
        public EffectAxis PosX, PosY, PosZ, SizeX, SizeY; public float SizeDelta;
        // Rotação e órbita
        public EffectRange Angle; public bool Rotate; public float ToAngle; public bool RotateWithCamera;
        public Vector2 OrbitRadius; public float OrbitTurns = 1f, OrbitPhase, OrbitPhaseDelta; public bool OrbitClockwise;
        // Cor, opacidade, mistura e ordem
        public Color Tint = Color.white; public float AlphaMax = 1f, AlphaMaxDelta; public bool FadeIn, FadeOut;
        public bool Sparkling; public EffectRange SparkNumber;
        public byte SrcBlend = 5, DstBlend = 6;                            // códigos D3D (§4.5); blendMode convertido pelo parser
        public bool Overlay; public int ZIndex; public bool RenderBeforeEntities, ShadowTexture;
        // Textura ou sprite
        public int FirstTexture, TextureCount; public float FrameDelay = 10f;   // faixa em EffectAsset.Textures (file, fileList)
        public string SpriteName; public bool PlaySprite;                  // nome do SPEC-0008 (sprite/이팩트/<nome>)
        public bool CirclePattern; public float CircleInnerSize; public EffectRange CircleOuterSize;
        // Cilindro (ring)
        public float TopSize = 1f, BottomSize = 1f, Height = 1f; public int Animation, TotalSides = 20, ShownSides = 20;
        public float RepeatTextureX = 1f; public Vector3 Tilt, TiltRandom, RingOffset; public bool Spin;
        // Só spr
        public bool IsSpr;                                                 // linha `spr`: o sampler usa Scale, SprAlpha, SprDelay e a vida do sprite (D51)
        public int Action, SideAction = -1, FirstFrame, FrameTicks, FrameTicksRand, Drawn;
        public float FrameMs, Scale = 1f, YOffset, SprAlpha = 1f, SprDelay; public bool StopAtEnd, Hold, Restart, Head, Follows;
        // Rastreio (não lidos pelo player)
        public string[] Parameters;                                        // "nome=valor" como na linha, na ordem
        public string[] Unhandled;                                         // nomes ou valores que o player não desenha (FR-12)
        public int SourceLine; public string SourceRevision;               // linha do effects.txt e commit da cópia local
    }
}
