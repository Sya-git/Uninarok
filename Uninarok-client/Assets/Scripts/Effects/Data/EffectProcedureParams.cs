using System;
using UnityEngine;

namespace Uninarok.Effects
{
    // [SerializeReference] em AuthoredData.Params; uma subclasse por família (FR-13)
    [Serializable] public abstract class EffectProcedureParams { }

    // Família `projectile` (plano 4.14, D52, D53): sprites que voam da outra ponta até a âncora, um por tick de lançamento.
    [Serializable] public sealed class ProjectileParams : EffectProcedureParams
    {
        public string SpriteName; public int Action;
        public int[] LaunchTicks; public int FlightTicks;
        public float RiseCells, Scale;
        public Color[] Looks;                     // cor e alpha por objeto
        public float NearCells;                   // some perto da mira; <= 0 desliga
        public bool TurnToBearing;
    }

    // Família `fall_per_hit` (plano 4.14, D52, D53): um objeto por golpe caindo nos pés da âncora, anel e faíscas.
    // Comprimentos e velocidades em unidades RO, como na referência.
    [Serializable] public sealed class FallPerHitParams : EffectProcedureParams
    {
        public int FirstTexture, TextureCount;    // índices em asset.Textures; a textura troca por tick
        public int FirstTick, EveryTicks, MaxObjects;
        public float SpeedRo;                     // por tick
        public int LifeTicks, LandedAge, FadeFrom;
        public float HalfLength, HalfWidth;
        public Vector3 StartBoxMin, StartBoxMax;
        public float AimSpread;
        public int LengthTicks;                   // duração total
        // Anel ao pousar
        public int RingTexture, RingLife;
        public float RingStep, RingWidth;
        public int RingSides;
        public float RingLift;
        // Faíscas
        public string SparkSprite;                // vazio: sem faíscas
        public int SparkEvery;
        public EffectRange SparkLife, SparkSpeed, SparkScale;
    }

    // Família `arc_per_hit` (plano 4.14, D58): um sprite por golpe, da outra ponta à âncora, em leque e com rastro.
    // Distâncias em unidades RO.
    [Serializable] public sealed class ArcPerHitParams : EffectProcedureParams
    {
        public string SpriteName; public int Action;
        public int FirstTick, EveryTicks, MaxObjects, FlightTicks;
        public float RiseRo, BackRo, BowRo;       // altura, recuo e afastamento da linha
        public float Scale;
        public Color Color;
        public int TrailCount;                    // posições do rastro, o objeto inclusive
    }

    // Família `rising_bands` (plano 4.14, D52): faixas em volta da âncora e brilhos que sobem.
    [Serializable] public sealed class RisingBandsParams : EffectProcedureParams
    { public int LengthTicks; public RisingBand[] Bands; public RisingSparkles Sparkles; }

    [Serializable] public struct RisingBand
    {
        public int Texture; public Color Color; public int FadeAge, Segments; public float SegmentStepDegrees;
        public bool SharedHeightDraw;             // um sorteio de altura para todas as passadas
        public RisingBandPass[] Passes;
    }

    [Serializable] public struct RisingBandPass
    {
        public float Radius, RadiusRandom, Height, HeightRandom; public bool HeightPerSegment;   // unidades RO
        public float LeanDegrees, StartDegrees; public bool RandomStart; public int WaveSpeed;
    }

    [Serializable] public struct RisingSparkles
    {
        public int EveryTicks, LastTick, Count, Texture, FlashTexture;                           // FlashTexture -1: sem clarão
        public Color Color; public float Spread, Size, SizeRandom, Rise, RiseRandom;             // unidades RO
    }
}
