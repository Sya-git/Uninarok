using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Desenha uma linha por dados `part`, `ring` ou `spr` (SPEC-0012 FR-12, FR-13, FR-9; plano 4.13). No bind: cópias, cópias
    /// vivas ao mesmo tempo, lotes e o estado delas. Por tick: nascem as cópias (as pontas são capturadas no nascimento de
    /// cada uma), as vivas são amostradas pelo <see cref="EffectRowSampler"/> e escritas por um <see cref="EffectDrawSpan"/>,
    /// e o resto fica oculto, sem alocação.
    /// <para>Repetição: com <c>Repeat</c> a instância vira um loop de período <see cref="EffectRowSampler.CyclePeriod"/>; a
    /// cópia do ciclo k nasce em <c>CopyBirth + k × período</c>, então ciclos vizinhos podem estar vivos juntos
    /// (<c>repeatDelay</c> negativo, ou <c>delayStart</c> maior que a espera).</para>
    /// <para>Sprites (`spr`, ou `part` com `spriteName`) são quads da mesma malha (<see cref="EffectSpriteQuads"/>, D44):
    /// um lote por página de atlas. Num `spr` a vida e o quadro vêm do sampler a partir da ação sorteada, e `repeat` com
    /// `duration` só repete os quadros até a duração acabar.</para>
    /// </summary>
    internal sealed class EffectRowPart : IEffectPart
    {
        /// <summary>Uma cópia viva: quem é e onde estavam as pontas quando nasceu.</summary>
        struct Copy
        {
            public long Id;                     // ciclo × cópias + cópia; -1 = vazio
            public Vector3 Anchor, Other;
        }

        readonly EffectRuntime runtime;
        Copy[] copies = System.Array.Empty<Copy>();
        int[] batches = System.Array.Empty<int>();     // um por textura da faixa; com sprite, só o primeiro
        EffectSpriteQuads sprite;               // null: a linha desenha texturas
        int count;                              // cópias de um ciclo
        int alivePerCycle;                      // cópias de um ciclo vivas ao mesmo tempo
        int cycles;                             // ciclos que podem estar vivos ao mesmo tempo
        int textures;
        float period;
        bool ring, bound;

        public EffectRowPart(EffectRuntime runtime) { this.runtime = runtime; }

        public bool CanDraw => bound;

        public string Problem { get; private set; }

        public float Bind(EffectInstance instance)
        {
            bound = false;
            Problem = null;
            var asset = instance.Asset;
            var d = asset != null ? asset.Row : null;
            if (d == null) return Fail("has no row data");
            ring = asset.Kind == EffectKind.Ring;
            sprite = null;
            if (asset.Kind == EffectKind.Spr || !string.IsNullOrEmpty(d.SpriteName))
            {
                if (ring) return Fail("is a ring that names a sprite");
                if (!runtime.SpriteAnimations.TryGet(d.SpriteName, out var animation, out var problem)) return Fail(problem);
                sprite = runtime.SpriteAnimations.QuadsOf(animation);
                if (sprite.Pages.Length == 0) return Fail("sprite '" + d.SpriteName + "' has no image");
                if (!sprite.TryGetAction(d.Action, out _)) return Fail("sprite '" + d.SpriteName + "' has no action " + d.Action);
                if (d.SideAction >= 0 && !sprite.TryGetAction(d.SideAction, out _))
                    return Fail("sprite '" + d.SpriteName + "' has no action " + d.SideAction);
            }
            if (ring && (d.ShownSides < 1 || d.TotalSides < 1)) return Fail("has an invalid ring side count");

            var settings = runtime.Settings;
            uint seed = instance.Seed;
            count = EffectRowSampler.CopyCount(d, instance.Hits, settings);

            // Maior vida e maior (nascimento + vida): num `spr` as duas vêm do sprite (D51).
            float maxLife = 0f, length = 0f;
            for (int i = 0; i < count; i++)
            {
                float life = Life(d, settings, i, seed);
                maxLife = Mathf.Max(maxLife, life);
                length = Mathf.Max(length, EffectRowSampler.CopyBirth(d, i) + life);
            }
            if (!(length > 0f)) return Fail("has no length");
            float interval = d.TimeBetweenDupli * 0.001f;
            alivePerCycle = interval > 0f ? (int)Mathf.Min(count, Mathf.Ceil(maxLife / interval) + 1f) : count;

            // Num `spr`, `duration` encerra o que repete.
            if (d.Repeat && !(d.IsSpr && d.HasDuration)) instance.Loop = true;
            period = d.IsSpr
                ? Mathf.Max(length + (d.RepeatDelay + d.DelayLate - d.SprDelay) * 0.001f, settings.ProcedureTickSeconds)
                : EffectRowSampler.CyclePeriod(d, settings, instance.Hits, seed);
            cycles = instance.Loop
                ? Mathf.FloorToInt(Mathf.Max(0f, length - EffectRowSampler.CopyBirth(d, 0)) / period) + 1
                : 1;

            long alive = (long)alivePerCycle * cycles;
            long quads = alive * (ring ? d.ShownSides : 1);
            textures = ring || sprite != null ? 1 : Mathf.Max(1, d.TextureCount);
            // Cada textura da faixa (ou página do sprite) pode receber todas as cópias vivas no mesmo quadro.
            long total = sprite != null ? alive * sprite.MaxLayers * sprite.Pages.Length : quads * textures;
            if (total > EffectMeshWriter.MaxVertices / EffectMeshWriter.QuadVertices)
                return Fail("needs more vertices than one mesh holds");

            if (batches.Length < textures) batches = new int[textures];
            var writer = instance.GetWriter();
            writer.BeginLayout();
            var layout = new EffectLayoutBuilder(writer, runtime.Materials, asset, runtime.SpriteAnimations);
            var facing = ring ? EffectFacing.Ground : EffectFacing.Camera;
            if (sprite != null)
                batches[0] = layout.SpriteBatch(d.SpriteName, d.SrcBlend, d.DstBlend, (int)alive,
                    d.Overlay, d.ZIndex, d.RenderBeforeEntities);
            else
                for (int t = 0; t < textures; t++)
                    batches[t] = layout.Batch(d.FirstTexture + t, d.SrcBlend, d.DstBlend, facing, (int)quads,
                    d.Overlay, d.ZIndex, d.RenderBeforeEntities, ring && d.RepeatTextureX > 1f);
            if (!writer.EndLayout(new Bounds(Vector3.zero, Vector3.zero)))
            {
                writer.Upload();
                Problem = "has an invalid layout";
                return 0f;
            }
            writer.Upload();
            if (layout.UnknownBlend) runtime.WarnBlendOnce(asset);

            if (copies.Length < alive) copies = new Copy[alive];
            for (int i = 0; i < copies.Length; i++) copies[i].Id = -1;
            // Quem nasce no instante 0 nasce no tick do vínculo, antes de qualquer movimento das entidades.
            for (int i = 0; i < count && EffectRowSampler.CopyBirth(d, i) <= 0f; i++)
                copies[i % alivePerCycle] = new Copy { Id = i, Anchor = instance.AnchorBirth, Other = instance.OtherBirth };

            bound = true;
            return instance.Loop ? period : length;
        }

        float Life(EffectRowData d, EffectSettings settings, int copy, uint seed)
        {
            if (!d.IsSpr || sprite == null) return EffectRowSampler.CopyLife(d, copy, seed);
            sprite.TryGetAction(EffectRowSampler.SpriteAction(d, copy, seed), out var action);
            return EffectRowSampler.SpriteLife(d, settings, copy, seed, action.FrameCount, action.FrameMs);
        }

        float Fail(string why)
        {
            Problem = why;
            return 0f;
        }

        public void Tick(EffectInstance instance)
        {
            if (!bound) return;
            var d = instance.Asset.Row;
            var settings = runtime.Settings;
            var view = runtime.View;
            uint seed = instance.Seed;
            var writer = instance.GetWriter();
            var worldToObject = instance.Object.transform.worldToLocalMatrix;
            var draw = new EffectDrawSpan(writer, worldToObject);
            // Um trajeto captura as duas pontas mesmo com attachedEntity (FR-13).
            bool follows = d.AttachedEntity && d.Trajectory == EffectTrajectory.None;
            Vector3 min = default, max = default;
            bool any = false;

            // Do ciclo mais antigo ao atual: os novos desenham por cima.
            for (int back = Mathf.Min(instance.Cycle, cycles - 1); back >= 0; back--)
            {
                int cycle = instance.Cycle - back;
                float age = instance.Age + back * period;
                for (int i = 0; i < count; i++)
                {
                    float copyAge = age - EffectRowSampler.CopyBirth(d, i);
                    if (copyAge < 0f || copyAge > Life(d, settings, i, seed)) continue;

                    ref var copy = ref copies[cycle % cycles * alivePerCycle + i % alivePerCycle];
                    long id = (long)cycle * count + i;
                    if (copy.Id != id) copy = new Copy { Id = id, Anchor = instance.AnchorNow, Other = instance.OtherNow };
                    Vector3 anchor = follows ? instance.AnchorNow : copy.Anchor;

                    if (sprite != null)
                    {
                        int action = EffectRowSampler.SpriteAction(d, i, seed);
                        sprite.TryGetAction(action, out var data);
                        int frame;
                        if (!d.IsSpr)
                            frame = EffectRowSampler.PartSpriteFrame(d, copyAge, data.FrameCount, data.FrameMs);
                        else if (!EffectRowSampler.SampleSpriteFrame(d, settings, i, copyAge, seed, data.FrameCount, data.FrameMs, out frame))
                            continue;
                        EffectRowSampler.Sample(d, settings, i, copyAge, seed, anchor, copy.Other, view, out var q);
                        if (!q.Visible) continue;
                        draw.Sprite(batches[0], action, frame, q.Pivot, q.Size, q.AngleDegrees, q.Color);
                        Encapsulate(ref min, ref max, ref any, q.Pivot,
                            sprite.Reach * Mathf.Max(Mathf.Abs(q.Size.x), Mathf.Abs(q.Size.y)));
                    }
                    else if (ring)
                    {
                        EffectRowSampler.SampleRing(d, settings, i, copyAge, seed, anchor, out var r);
                        if (!r.Visible) continue;
                        if (d.RotateWithCamera) r.Center = anchor + Quaternion.Euler(0f, view.YawDegrees, 0f) * (r.Center - anchor);
                        DrawRing(ref draw, batches[0], r, d.RotateWithCamera ? view.YawDegrees : 0f);
                        float reach = Mathf.Max(Mathf.Abs(r.TopRadius), Mathf.Abs(r.BottomRadius)) + Mathf.Abs(r.Height);
                        Encapsulate(ref min, ref max, ref any, r.Center, reach);
                    }
                    else
                    {
                        EffectRowSampler.Sample(d, settings, i, copyAge, seed, anchor, copy.Other, view, out var q);
                        if (!q.Visible) continue;
                        int texture = Mathf.Clamp(q.Texture - d.FirstTexture, 0, textures - 1);
                        draw.Billboard(batches[texture], q.Pivot, q.Size, q.AngleDegrees, q.Color, q.Ray);
                        Encapsulate(ref min, ref max, ref any, q.Pivot, Mathf.Abs(q.Size.x) + Mathf.Abs(q.Size.y));
                    }
                }
            }

            draw.End();
            writer.Upload();
            // Os bounds acompanham as cópias: uma que não segue a âncora fica para trás do objeto da instância.
            if (any) writer.Mesh.bounds = new Bounds(worldToObject.MultiplyPoint3x4((min + max) * 0.5f), max - min);
        }

        public void Release(EffectInstance instance)
        {
            bound = false;
            sprite = null;
        }

        /// <summary>
        /// <c>ShownSides</c> quads de mundo. O lado i vai do ângulo i ao i + 1 de <c>TotalSides</c>; giro vertical, depois a
        /// inclinação x, y, z (a ordem do `Ring::mesh` do rustnarok) e por fim o giro da câmera. v 0 embaixo e 1 em cima (no Unity v 0 é a base da imagem).
        /// </summary>
        static void DrawRing(ref EffectDrawSpan draw, int batch, in EffectRingSample r, float cameraYaw)
        {
            Quaternion turn = Quaternion.Euler(0f, cameraYaw, 0f)
                              * Quaternion.Euler(0f, 0f, r.Tilt.z) * Quaternion.Euler(0f, r.Tilt.y, 0f)
                              * Quaternion.Euler(r.Tilt.x, 0f, 0f) * Quaternion.Euler(0f, r.SpinDegrees, 0f);
            float step = 2f * Mathf.PI / r.TotalSides;
            Vector3 up = Vector3.up * r.Height;
            Vector3 low = new Vector3(0f, 0f, 1f);
            for (int side = 0; side < r.ShownSides; side++)
            {
                float angle = (side + 1) * step;
                Vector3 next = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                float u0 = side * r.UPerSide, u1 = (side + 1) * r.UPerSide;
                draw.WorldQuad(batch, new EffectWorldQuad
                {
                    P0 = r.Center + turn * (low * r.TopRadius + up),
                    P1 = r.Center + turn * (next * r.TopRadius + up),
                    P2 = r.Center + turn * (next * r.BottomRadius),
                    P3 = r.Center + turn * (low * r.BottomRadius),
                    Uv0 = new Vector2(u0, 1f), Uv1 = new Vector2(u1, 1f), Uv2 = new Vector2(u1, 0f), Uv3 = new Vector2(u0, 0f),
                    Color = r.Color,
                });
                low = next;
            }
        }

        static void Encapsulate(ref Vector3 min, ref Vector3 max, ref bool any, in Vector3 center, float reach)
        {
            var extent = new Vector3(reach, reach, reach);
            min = any ? Vector3.Min(min, center - extent) : center - extent;
            max = any ? Vector3.Max(max, center + extent) : center + extent;
            any = true;
        }
    }
}
