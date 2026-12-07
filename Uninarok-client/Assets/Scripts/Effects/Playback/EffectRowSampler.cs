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
    /// Todo sorteio vem da semente da instância por um canal (cópia, parâmetro, ponta): a cópia é igual em todo frame e seek.
    /// </summary>
    public static class EffectRowSampler
    {
        // Parâmetros sorteados: um canal por (cópia, parâmetro, ponta).
        const int DrawPosX = 0, DrawPosY = 1, DrawPosZ = 2, DrawSizeX = 3, DrawSizeY = 4, DrawSizeBoth = 5, DrawAngle = 6,
                  DrawDuration = 7, DrawSpark = 8, DrawCircleOuter = 9, DrawSide = 10, DrawDrainArc = 11, DrawDrainRetreat = 12,
                  DrawsPerCopy = 16;
        // `ring` e `spr` são linhas diferentes: os canais livres servem aos dois.
        const int DrawTiltX = 13, DrawTiltY = 14, DrawTiltZ = 15, DrawAction = 13, DrawFrameTicks = 14;

        const int Sides = 5;                       // soulStrikePattern e drainPattern
        const float SideStepDegrees = 360f / Sides;
        const float SideCells = 2f;
        const float DrainExtraCells = 2f;
        const float FadePortion = 0.25f;
        const float OrbitPhaseDegrees = 90f;       // rotateLate vem em unidades de 90°
        const float SpinDegreesPerSecond = 250f;   // ring com rotate: 0,25° por ms
        const float RingGrowSeconds = 1f;          // animações 1 e 2 crescem em no máximo 1 s

        public static int CopyCount(EffectRowData d, int hits, EffectSettings s)
            => Mathf.Max(1, Mathf.Min(d.Duplicate == -1 ? hits : d.Duplicate, s.MaxRowCopies));

        /// <summary>Nascimento da cópia em segundos de efeito.</summary>
        public static float CopyBirth(EffectRowData d, int copy)
            => ((d.IsSpr ? d.SprDelay : d.DelayStart) + copy * d.TimeBetweenDupli) * 0.001f;

        /// <summary>Vida de uma cópia de `part` ou `ring`, em segundos.</summary>
        public static float CopyLife(EffectRowData d, int copy, uint seed) => Draw(d.Duration, seed, copy, DrawDuration) * 0.001f;

        /// <summary>Maior (nascimento + vida) entre as cópias: com durationRand uma anterior pode acabar depois (D51).</summary>
        public static float Length(EffectRowData d, int hits, uint seed, EffectSettings s)
        {
            float length = 0f;
            for (int copy = 0, count = CopyCount(d, hits, s); copy < count; copy++)
                length = Mathf.Max(length, CopyBirth(d, copy) + CopyLife(d, copy, seed));
            return length;
        }

        public static void Sample(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                  in Vector3 anchor, in Vector3 other, in EffectView view, out EffectRowSample q)
        {
            q = default;
            if (d.IsSpr)
            {
                // O fim de um `spr` é o do SampleSpriteFrame. `head` já está em YOffset (pixels, y para baixo).
                if (copyAge < 0f) return;
                q.Visible = true;
                q.Pivot = anchor - Vector3.up * (d.YOffset / s.PixelsPerCell * EffectUnits.GatCell);
                q.Size = new Vector2(d.Scale, d.Scale);
                q.Color = d.Tint;
                q.Color.a = d.SprAlpha;
                return;
            }

            float life = CopyLife(d, copy, seed);
            if (copyAge < 0f || copyAge > life) return;
            float p = life > 0f ? Mathf.Clamp01(copyAge / life) : 1f;
            q.Visible = true;

            // Posição: base (âncora ou trajeto) mais o deslocamento da linha, em células (x, y no chão; z é a altura).
            float x = Along(d.PosX, p, seed, copy, DrawPosX);
            float y = Along(d.PosY, p, seed, copy, DrawPosY);
            float z = Along(d.PosZ, p, seed, copy, DrawPosZ);
            if (d.OrbitRadius.x != 0f || d.OrbitRadius.y != 0f)
            {
                float turn = ((d.OrbitPhase + d.OrbitPhaseDelta * copy) * OrbitPhaseDegrees + 360f * d.OrbitTurns * p) * Mathf.Deg2Rad;
                if (d.OrbitRadius.x != 0f) x = d.OrbitRadius.x * Mathf.Cos(turn) * (d.OrbitClockwise ? -1f : 1f);
                if (d.OrbitRadius.y != 0f) y = d.OrbitRadius.y * Mathf.Sin(turn);
            }

            Vector3 pivot = anchor, travel = default;
            if (d.Trajectory != EffectTrajectory.None) pivot = OnTrajectory(d, copy, p, seed, anchor, other, out travel);
            pivot += new Vector3(x, z, y) * EffectUnits.GatCell;

            // Ângulo na tela: anti-horário, 0 com a imagem em pé.
            float angle = Draw(d.Angle, seed, copy, DrawAngle);
            if (d.Rotate) angle = Mathf.Lerp(angle, d.ToAngle, p);
            if (d.RotateToTarget && d.Trajectory != EffectTrajectory.None)
                angle += Mathf.Atan2(-Vector3.Dot(travel, view.Right), Vector3.Dot(travel, view.Up)) * Mathf.Rad2Deg;
            else if (d.RotateWithCamera)
                angle += view.YawDegrees;

            if (d.CirclePattern)
            {
                // duplicate=-1 não chega aqui com os golpes: nos dados só a Soul Strike o usa, sem circlePattern.
                angle += 360f * copy / CopyCount(d, 1, s);
                float pixels = Mathf.Lerp(d.CircleInnerSize, Draw(d.CircleOuterSize, seed, copy, DrawCircleOuter), p);
                float radians = angle * Mathf.Deg2Rad;
                Vector3 direction = view.Up * Mathf.Cos(radians) - view.Right * Mathf.Sin(radians);
                pivot += direction * (pixels / s.PixelsPerCell * EffectUnits.GatCell);
                q.Ray = true;
            }

            q.Pivot = pivot;
            q.AngleDegrees = angle;

            // Tamanho: textura em pixels STR; sprite em porcentagem do tamanho natural.
            float unit = string.IsNullOrEmpty(d.SpriteName) ? EffectUnits.GatCell / s.PixelsPerCell : 0.01f;
            float delta = d.SizeDelta * copy;
            // Com um só sorteio (sizeRand), largura e altura usam o mesmo canal.
            q.Size = new Vector2(
                (Along(d.SizeX, p, seed, copy, d.SizeX.OneDraw ? DrawSizeBoth : DrawSizeX) + delta) * unit,
                (Along(d.SizeY, p, seed, copy, d.SizeY.OneDraw ? DrawSizeBoth : DrawSizeY) + delta) * unit);

            q.Color = d.Tint;
            q.Color.a = Alpha(d, copy, copyAge, p, seed);

            q.Texture = d.FirstTexture;
            if (d.TextureCount > 1 && d.FrameDelay > 0f)
                q.Texture += (int)(copyAge * 1000f / d.FrameDelay) % d.TextureCount;
        }

        public static void SampleRing(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                      in Vector3 anchor, out EffectRingSample r)
        {
            r = default;
            float life = CopyLife(d, copy, seed);
            if (copyAge < 0f || copyAge > life) return;
            float p = life > 0f ? Mathf.Clamp01(copyAge / life) : 1f;
            float grow = life > 0f ? Mathf.Clamp01(copyAge / Mathf.Min(life, RingGrowSeconds)) : 1f;
            float upAndBack = 1f - Mathf.Abs(2f * p - 1f);

            float top = d.TopSize, bottom = d.BottomSize, height = d.Height;
            switch (d.Animation)
            {
                case 1: height *= grow; break;
                case 2: top *= grow; break;
                case 3: top *= 1f - p; bottom *= 1f - p; height *= upAndBack; break;
                case 4: top *= p; bottom *= p; break;
                case 5: height *= upAndBack; break;
            }

            r.Visible = true;
            // RingOffset em células: x e y no chão, z é a altura.
            r.Center = anchor + new Vector3(d.RingOffset.x, d.RingOffset.z, d.RingOffset.y) * EffectUnits.GatCell;
            r.TopRadius = top * EffectUnits.GatCell;
            r.BottomRadius = bottom * EffectUnits.GatCell;
            r.Height = height * EffectUnits.GatCell;
            r.SpinDegrees = d.Spin ? copyAge * SpinDegreesPerSecond : 0f;
            r.Tilt = d.Tilt + new Vector3(
                Truncated(d.TiltRandom.x, seed, copy, DrawTiltX),
                Truncated(d.TiltRandom.y, seed, copy, DrawTiltY),
                Truncated(d.TiltRandom.z, seed, copy, DrawTiltZ));
            r.Color = d.Tint;
            r.Color.a = Alpha(d, copy, copyAge, p, seed);
            r.TotalSides = d.TotalSides;
            r.ShownSides = d.ShownSides;
            // lado / total × (total / mostrados) × repetições: a textura se estica pelos lados mostrados.
            r.UPerSide = d.RepeatTextureX / Mathf.Max(1, d.ShownSides);
        }

        /// <summary>Segundos entre dois ciclos de uma linha que repete (D51).</summary>
        public static float CyclePeriod(EffectRowData d, EffectSettings s, int hits, uint seed)
            // delayStart está no Length do primeiro ciclo e sai do período.
            => Mathf.Max(Length(d, hits, seed, s) + (d.RepeatDelay + d.DelayLate - d.DelayStart) * 0.001f, s.ProcedureTickSeconds);

        // Sprites (D51): `frames` e `actFrameMs` são os da ação devolvida por SpriteAction, lidos pelo chamador no SpriteAnimation.
        public static int SpriteAction(EffectRowData d, int copy, uint seed)
            => d.SideAction >= 0 && Unit(seed, copy, DrawAction) < 0.5f ? d.SideAction : d.Action;

        /// <summary>Vida de uma cópia de `spr`, em segundos.</summary>
        public static float SpriteLife(EffectRowData d, EffectSettings s, int copy, uint seed, int frames, float actFrameMs)
        {
            if (d.Repeat && d.HasDuration) return CopyLife(d, copy, seed);
            if (d.Drawn > 0) return d.Drawn * s.ProcedureTickSeconds;
            float pass = Mathf.Max(0, frames - d.FirstFrame) * SpriteFrameMs(d, s, copy, seed, actFrameMs) * 0.001f;
            return (d.StopAtEnd || d.Hold) && d.HasDuration ? Mathf.Max(pass, CopyLife(d, copy, seed)) : pass;
        }

        /// <summary>Quadro de uma cópia de `spr`; false = terminou.</summary>
        public static bool SampleSpriteFrame(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                             int frames, float actFrameMs, out int frame)
        {
            frame = 0;
            if (frames <= 0 || copyAge < 0f || copyAge >= SpriteLife(d, s, copy, seed, frames, actFrameMs)) return false;
            int index = d.FirstFrame + (int)(copyAge * 1000f / SpriteFrameMs(d, s, copy, seed, actFrameMs));
            if (d.Repeat) index %= frames;
            else if (index >= frames)
            {
                if (!d.StopAtEnd && !d.Hold) return false;
                index = frames - 1;
            }
            frame = index;
            return true;
        }

        /// <summary>Quadro do sprite de uma linha `part`.</summary>
        public static int PartSpriteFrame(EffectRowData d, float copyAge, int frames, float actFrameMs)
        {
            int last = Mathf.Max(0, frames - 1);
            if (!d.PlaySprite) return Mathf.Clamp(d.FirstFrame, 0, last);
            return (int)(Mathf.Max(0f, copyAge) * 1000f / Mathf.Max(1f, actFrameMs)) % (last + 1);
        }

        // Ticks (com sorteio) vencem delayFrame, que vence o tempo do ACT; nunca menos de 1 ms.
        static float SpriteFrameMs(EffectRowData d, EffectSettings s, int copy, uint seed, float actFrameMs)
        {
            if (d.FrameTicks > 0)
            {
                int extra = (int)(Unit(seed, copy, DrawFrameTicks) * Mathf.Max(1, d.FrameTicksRand));
                return (d.FrameTicks + extra) * s.ProcedureTickSeconds * 1000f;
            }
            return Mathf.Max(1f, d.FrameMs > 0f ? d.FrameMs : actFrameMs);
        }

        // Sorteio em [0, 1) da cópia.
        static float Unit(uint seed, int copy, int draw) => EffectRandom.Range(seed, (copy * DrawsPerCopy + draw) * 2, 0f, 1f);

        // Sorteio inteiro de 0 até `spread` (exclusive), truncado; `spread` 0 dá 0.
        static float Truncated(float spread, uint seed, int copy, int draw) => (int)(Unit(seed, copy, draw) * spread);

        static float Draw(in EffectRange range, uint seed, int copy, int draw, int end = 0)
            => EffectRandom.Range(seed, (copy * DrawsPerCopy + draw) * 2 + end, range.Min, range.Max);

        // Valor de uma dimensão no progresso p; smooth é a curva logarítmica log10(1 + 9p).
        static float Along(in EffectAxis axis, float p, uint seed, int copy, int draw)
        {
            float start = Draw(axis.Start, seed, copy, draw);
            float end = axis.OneDraw ? start : Draw(axis.End, seed, copy, draw, 1);
            return Mathf.Lerp(start, end, axis.Smooth ? Mathf.Log10(1f + 9f * p) : p);
        }

        static float Alpha(EffectRowData d, int copy, float copyAge, float p, uint seed)
        {
            float alpha = Mathf.Clamp01(d.AlphaMax + d.AlphaMaxDelta * copy);
            if (d.FadeIn && p < FadePortion) alpha *= p / FadePortion;
            if (d.FadeOut && p > 1f - FadePortion) alpha *= (1f - p) / FadePortion;
            if (d.Sparkling)
                alpha *= 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * Draw(d.SparkNumber, seed, copy, DrawSpark) * copyAge);
            return alpha;
        }

        // Ponto do trajeto em p. `travel` é o vetor do início ao fim, usado por rotateToTarget e pelo recuo.
        static Vector3 OnTrajectory(EffectRowData d, int copy, float p, uint seed, in Vector3 anchor, in Vector3 other,
                                    out Vector3 travel)
        {
            bool toSource = d.Trajectory == EffectTrajectory.ToSrc;
            Vector3 start = toSource ? other : anchor, end = toSource ? anchor : other;
            start.y += (d.ZOffset + d.ZOffsetStart) * EffectUnits.GatCell;
            end.y += d.ZOffset * EffectUnits.GatCell;
            float arc = d.Arc, retreat = d.Retreat;

            if (d.SidePattern != EffectSidePattern.None)
            {
                bool drain = d.SidePattern == EffectSidePattern.Drain;
                // Soul Strike: um sorteio para a linha toda (o da primeira cópia). Drain: o lado é o número da cópia.
                int side = drain ? copy % Sides : Mathf.Min((int)EffectRandom.Range(seed, DrawSide * 2, 0f, Sides), Sides - 1);
                float radians = side * SideStepDegrees * Mathf.Deg2Rad;
                float across = SideCells * Mathf.Cos(radians), along = SideCells * Mathf.Sin(radians);
                start += new Vector3(across, 0f, along) * EffectUnits.GatCell;
                arc += along;
                retreat += across;
                if (drain)
                {
                    arc += EffectRandom.Range(seed, (copy * DrawsPerCopy + DrawDrainArc) * 2, 0f, DrainExtraCells);
                    retreat += EffectRandom.Range(seed, (copy * DrawsPerCopy + DrawDrainRetreat) * 2, 0f, DrainExtraCells);
                }
            }

            travel = end - start;
            float bulge = Mathf.Sin(Mathf.PI * p) * EffectUnits.GatCell;
            return Vector3.Lerp(start, end, p) + Vector3.up * (arc * bulge) - travel.normalized * (retreat * bulge);
        }
    }
}
