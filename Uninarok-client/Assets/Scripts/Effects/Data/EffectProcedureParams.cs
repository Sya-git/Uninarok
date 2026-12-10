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
        // Sem SpriteName (a pedra do Arremessar Pedra, 308; prims/throw.rs): um quadrado de asset.Textures[Texture] voltado à
        // câmera, de meia largura Scale em unidades RO, no lugar do quadro de sprite.
        public int Texture;
        public float HopCells;                    // arco: HopCells × sen(180° × passo / FlightTicks) acima da reta (0: reto)
        public float SpinPerTick;                 // giro somado por passo, em graus (0: sem giro)
        // Revisão 2026-12-10 (PLAN-0012 D59, D60; só acréscimo de campos):
        public bool HitOnArrival;                 // todo golpe chega com o último lançamento (a Fire Ball, 24); falso: sem golpes
        public Vector2Int[] AroundCells;          // offsets de célula em volta da âncora; vazio: um voo por lançamento à âncora
        public bool AimAnchor;                    // com AroundCells, um voo à âncora antes dos das células
        public float PointRiseCells;              // altura na chegada aos pontos (com AroundCells)
        public int WaitTicks;                     // espera antes do voo
        public bool ActionByDirection;            // ação do sprite = Action + direção do voo vista pela câmera (8 setores, como as unidades)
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

    // Família `burst` (SPEC-0014 FR-10, PLAN-0014 4.9): disco e raios chapados na tela acima dos pés da âncora, por cima da
    // cena. Comprimentos em pixels de tela (EffectSettings.PixelsPerCell).
    [Serializable] public sealed class BurstParams : EffectProcedureParams
    {
        public int LifeTicks;                     // vida das partes e duração do efeito
        public float RisePixels;                  // centro acima dos pés
        public int DiscTexture;                   // índice em asset.Textures
        public float DiscRadius;                  // <= 0: sem disco
        public BurstAlpha DiscAlpha;
        public int RayTexture, RayCount;
        public float RayLength; public int RayLengthRandom;      // comprimento = rand(RayLengthRandom) + RayLength
        public float RayGrowth; public int RayGrowthRandom;      // por tick, em décimos de pixel: rand + base
        public float RayTurnDrag;                 // o giro perde 1/RayTurnDrag do inicial por tick
        public BurstAlpha RayAlpha;
    }

    // Alpha 0..255: sobe Step por tick até Max; a partir de FadeTick desce até zero no fim da vida.
    [Serializable] public struct BurstAlpha { public float Step, Max; public int FadeTick; }

    // Família `performer_cones` (SPEC-0014 FR-10, PLAN-0014 4.9): cones de bolhas que giram em volta de quem toca ou dança,
    // com os pés na âncora de agora. Cada cone é desenhado em duas camadas: uma branca, com o blend do asset, e depois uma
    // somada na cor do efeito. A textura troca a cada tick. Comprimentos em unidades RO.
    [Serializable] public sealed class PerformerConesParams : EffectProcedureParams
    {
        public int LifeTicks;                     // duração do efeito
        public int FadeAge;                       // idade (tick + 1) a partir da qual o alpha cai
        public int FirstTexture, TextureCount;    // índices em asset.Textures
        public float Radius, Height;
        public Color Color;                       // camada somada
        public float Strength;                    // alpha da camada somada em relação à branca (no máximo 255)
        public PerformerCone[] Cones;
    }

    [Serializable] public struct PerformerCone
    {
        public float StartDegrees, LeanDegrees;
        public int WaveSpeed; public float WavePhaseDegrees;     // onda do topo, em graus por tick
    }

    // Família `spike_line` (SPEC-0014 FR-10, PLAN-0014 4.9): espinhos que sobem do chão, em linha da outra ponta até a âncora
    // (um por tick) ou todos de uma vez em volta da âncora. Comprimentos em unidades RO.
    [Serializable] public sealed class SpikeLineParams : EffectProcedureParams
    {
        public int Texture;                       // índice em asset.Textures
        public int LengthTicks;                   // duração do efeito; na linha, também o limite de espinhos
        public int ClusterCount;                  // > 0: tantos de uma vez na âncora; 0: linha
        public float FirstRo, StepRo, ReachRo;    // só na linha: primeiro espinho, passo e distância da âncora que a encerra
        public int LifeTicks, FadeTicks;          // vida de cada espinho; esmaece nos últimos FadeTicks
        public int Alpha;                         // 0..255
        public float DepthRo;                     // a base nasce abaixo do chão
        public float SpeedRo, SpeedChangeRo;      // subida por tick e a variação dela
        public int StopAge;                       // para de subir depois deste tick de vida
        public EffectRange AroundRo, HalfRo, HeightRo, PitchDegrees;     // sorteios por espinho
    }

    // Família `layered_parts` (SPEC-0014 FR-10, D33; PLAN-0012 4.14): um efeito montado de poucas partes elementares, cada
    // uma com seus nascimentos, vida e envoltória de alpha. Uma parte nascida no tick b vive min(LifeTicks, LengthTicks − b − 1)
    // ticks: o fim do efeito a corta. Curvas por idade n (1 no tick em que a parte nasce): v(n) = base + Speed × n + Curve ×
    // n(n + 1). Comprimentos em unidades RO; nas partes `Screen`, em pixels de tela (EffectSettings.PixelsPerCell).
    [Serializable] public sealed class LayeredPartsParams : EffectProcedureParams
    {
        public int LengthTicks;                   // duração do efeito
        public bool FollowsAnchor;                // true: a âncora de agora; false: a do nascimento
        public LayeredPart[] Parts;               // no máximo uma parte Particles
    }

    // Billboard: quadrado voltado à câmera; com SpriteName, um quadro de sprite no lugar do quadrado (Blessing, 42). Streaks: riscos com ângulo, tamanho e distância sorteados. GroundRing: anel
    // deitado no chão. Dome: esfera de linhas e colunas que gira. Particles: sprites que andam, sobem e quicam; sem SpriteName,
    // quadrados de Texture voltados à câmera, de meia largura Scale em unidades RO (a areia do Chutar Areia, 310).
    // GroundDecal: quadrado texturizado deitado no chão, que gira e muda de cor com a idade (lock-on e marcador de célula).
    public enum LayeredPartKind : byte { Billboard, Streaks, GroundRing, Dome, Particles, GroundDecal }

    [Serializable] public struct LayeredPart
    {
        public LayeredPartKind Kind;
        public int Texture;                       // índice em asset.Textures (todas menos as de sprite)
        public string SpriteName;                 // Particles (vazio: de textura); Billboard de sprite (no mundo, não Screen)
        public float FrameMs;                     // sprite: a ação 0 troca de quadro a cada FrameMs desde o nascimento
                                                  // (0: só o primeiro quadro)
        public float PulseTicks;                  // alpha × |sen(180° × a / PulseTicks)|, a = idade (0: sem pulso)
        public int FirstTick, EveryTicks, LastTick, Count;       // nascimentos em FirstTick + k × EveryTicks até LastTick
                                                                 // (EveryTicks 0: um só), Count objetos em cada um
        public int LifeTicks;
        public LayeredAlpha Alpha;
        public Color Color;                       // rgb que multiplica a textura; o alpha vem da envoltória
        public bool Additive;                     // soma (DstBlend 2); senão, o blend do asset
        public bool Overlay;                      // sem teste de profundidade, por cima da cena
        public bool Screen;                       // Billboard e Streaks: chapado na tela a partir dos pés, em pixels
        public float Lift, LiftSpeed, LiftCurve;  // altura sobre os pés
        // Billboard (o de sprite usa só Lift, RandomSpin e Scale, o fator do tamanho natural)
        public Vector2 Half;                      // meia largura e meia altura
        public float HalfSpeed, HalfCurve;        // somados às duas metades
        public int HalfTicks;                     // a idade da curva para em HalfTicks (0: não para)
        public bool RandomSpin;                   // giro sorteado de 0 a 360 graus
        public float Wobble, WobbleSpeed;         // tamanho × (1 + Wobble × sen(grau inteiro de fase sorteada + WobbleSpeed × n))
        // Streaks: meia largura, meia altura e distância ao centro sorteadas; rumo sorteado de 0 a 360
        public EffectRange Width, Length, Distance;
        public float DistanceSpeed, DistanceCurve;
        public bool Crossed;                      // no mundo: duas faixas em pé, cruzadas, em vez de um risco na tela
        // GroundRing (raio de fora, largura até MaxWidth) e Dome (raio; Rows × Segments células que giram TurnPerTick)
        public float RadiusSpeed, RadiusCurve, MaxWidth;
        public int Segments, Rows;
        public float TurnPerTick;
        // Particles: distância ao centro, inclinação da saída, velocidade de corrida e de subida, escala (sorteios)
        public EffectRange Around, Tilt, Run, Rise, Scale;
        public float RunDragTicks, RiseDragTicks; // a velocidade perde a inicial / DragTicks por tick (0: não perde)
        public float Bounce;                      // descendo abaixo dos pés, a subida vira −subida / Bounce (0: não quica)
        public float ShrinkTicks;                 // escala × (1 − n / ShrinkTicks) (0: não encolhe)
        public float SpinPerTick;                 // graus
        // GroundDecal: Half são as meias larguras (x e z), Lift a altura sobre os pés e TurnPerTick o giro (graus por tick,
        // no rumo do Dome). A cor vai de Color a ColorB por max(0, sen(360° × n / ColorTicks)) (ColorTicks 0: só Color); só
        // nesta parte o alpha da cor conta, multiplicando a envoltória.
        public Color ColorB;
        public float ColorTicks;
    }

    // Alpha 0..255 na idade a (0 no nascimento): Step × (a + 1) até Max enquanto a < RiseTicks; Max até FallFrom; depois
    // Max − FallStep × (a − FallFrom). Truncado ao inteiro.
    [Serializable] public struct LayeredAlpha { public float Step, Max, FallStep; public int RiseTicks, FallFrom; }

    // Família `hit_spark` (plano 4.14, revisão 2026-12-10, segunda; D61, D62): o golpe padrão do client (EF_HIT1, 0) e o
    // escuro (EF_HITDARK, 180), feitos em código (rustnarok effects.rs, HitSpark). Um anel em pé que voa dos pés do alvo no
    // rumo da outra ponta e quatro faíscas de sprite com rastro. Comprimentos em unidades RO.
    [Serializable] public sealed class HitSparkParams : EffectProcedureParams
    {
        public int LengthTicks;                   // duração do efeito
        public int RingTexture;                   // índice em asset.Textures
        public int RingTicks;                     // o anel some neste tick
        public float RingHeightRo;                // centro do anel e saída das faíscas, acima dos pés
        public float RingInnerRo, RingOuterRo;    // raios do anel
        public float RingFunnelRo;                // a borda de fora fica tanto adiante no rumo (funil raso)
        public int RingSides;
        public string SparkSprite;                // vazio: sem faíscas
        public Color SparkColor;                  // rgb das faíscas; o alpha vem da vida
        public EffectRange SparkScale;            // fator do tamanho natural, sorteado por faísca
    }

    // Família `rising_bands` (plano 4.14, D52): faixas em volta da âncora e brilhos que sobem; também as auras de cast
    // (SPEC-0014 FR-10), com os movimentos Turning e Blooming.
    [Serializable] public sealed class RisingBandsParams : EffectProcedureParams
    {
        public int LengthTicks; public RisingBand[] Bands; public RisingSparkles Sparkles;
        public RisingSparkles SecondSparkles;     // segundo conjunto, com ritmo próprio (cura 325); Count 0: sem
    }

    [Serializable] public struct RisingBand
    {
        public int Texture; public Color Color; public int FadeAge, Segments; public float SegmentStepDegrees;
        public bool SharedHeightDraw;             // um sorteio de altura para todas as passadas
        public RisingBandPass[] Passes;
        public RisingBandMotion Motion;
    }

    // Wall: muro que sobe, ondula e esmaece (cura). Turning: arco com o topo em lombada, que gira com alpha constante.
    // Blooming: cone com o topo em lombada ondulante, que abre, deita, some e renasce. Turning e Blooming contam o tempo
    // através das voltas do laço (Cycle × LengthTicks + Tick), sem emenda: quem toca em laço decide quando acabam.
    public enum RisingBandMotion : byte { Wall, Turning, Blooming }

    [Serializable] public struct RisingBandPass
    {
        public float Radius, RadiusRandom, Height, HeightRandom; public bool HeightPerSegment;   // unidades RO
        public float LeanDegrees, StartDegrees; public bool RandomStart; public int WaveSpeed;
        // Só em Turning e Blooming:
        public int Alpha;                         // 0..255; Turning: constante; Blooming: o do primeiro cone
        public float TurnPerTick;                 // Turning: graus por tick
        public float WavePhaseDegrees;            // Blooming: fase da onda do topo (WaveSpeed graus por tick)
    }

    [Serializable] public struct RisingSparkles
    {
        public int EveryTicks, LastTick, Count, Texture, FlashTexture;                           // FlashTexture -1: sem clarão
        public Color Color; public float Spread, Size, SizeRandom, Rise, RiseRandom;             // unidades RO
        public int FirstTick;                     // tick do primeiro grupo
    }
}
