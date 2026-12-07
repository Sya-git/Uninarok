using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Effects.Editor
{
    /// <summary>
    /// The play state of the effect preview window (SPEC-0012 FR-11, plan 4.11) without any GUI: play, pause (runtime
    /// <c>TimeScale</c> 0), stop (seek 0, paused), loop, step by frames, seek, and the speed through
    /// <see cref="EffectRuntime.SetSpeed"/>. The window draws it; tests drive it. The stage belongs to the caller.
    /// <para>Também guarda o contexto de reprodução (âncora, outra ponta, golpes), o alvo que anda em círculo e o toque de
    /// uma pasta inteira, em que o transporte vale para todas as instâncias (SPEC-0012 FR-11, FR-13, plano 4.11).</para>
    /// </summary>
    public sealed class EffectPreviewController
    {
        public enum AnchorChoice { Target, Caster, CellUnderTarget }
        public enum OtherChoice { Caster, Target, None }

        public const int MaxHits = 10;
        // o círculo do alvo passa pela posição inicial dele (a origem): raio de 2 células, uma volta em 4 s
        const float WalkRadius = 2f * EffectPreviewStage.GridCell;
        const float WalkPeriod = 4f;

        readonly EffectPreviewStage stage;
        readonly List<EffectRef> entries = new List<EffectRef>();
        readonly List<EffectHandle> handles = new List<EffectHandle>();
        EffectHandle handle;
        bool paused, ended;
        float length, frameRate, endedAt, walkTime;

        public EffectPreviewController(EffectPreviewStage stage)
        {
            this.stage = stage ?? throw new ArgumentNullException(nameof(stage));
        }

        /// <summary>The handle of the current play (invalid before the first play; stale once a one-shot has ended).
        /// Numa pasta, o da instância mais longa, que dá o relógio mostrado.</summary>
        public EffectHandle Handle => handle;
        /// <summary>The key last played (the folder, without the trailing slash, for a folder); null before the first play.</summary>
        public string Key { get; private set; }
        public bool IsFolder { get; private set; }
        /// <summary>As entradas do toque atual (várias numa pasta).</summary>
        public IReadOnlyList<EffectRef> Entries => entries;
        /// <summary>As instâncias criadas no toque atual; menos que <see cref="Entries"/> quando o pool encheu.</summary>
        public IReadOnlyList<EffectHandle> Handles => handles;
        public AnchorChoice Anchor { get; private set; } = AnchorChoice.Target;
        public OtherChoice Other { get; private set; } = OtherChoice.Caster;
        public int Hits { get; private set; } = 1;
        public bool TargetWalks { get; private set; }
        public bool Loop { get; private set; } = true;
        public bool Paused => paused;
        public float Speed { get; private set; } = 1f;
        /// <summary>True when a one-shot played to its end (nothing is active until the next play, step or seek).</summary>
        public bool Ended => ended;
        public bool HasEffect => Key != null && (ended || AnyActive());
        /// <summary>Seconds in one cycle at speed 1; 0 until an effect has played.</summary>
        public float Length => length;
        /// <summary>Frames per second of the shown frame number: the STR fps, else the authored frame rate.</summary>
        public float FrameRate => frameRate;

        /// <summary>Effect seconds into the cycle; the length once a one-shot has ended.</summary>
        public float Seconds
        {
            get
            {
                if (ended) return endedAt;
                var inst = stage.Runtime.InstanceOf(handle);
                return inst != null && inst.State == EffectInstanceState.Playing ? inst.Age : 0f;
            }
        }

        public float Frame => Seconds * frameRate;
        public int ShownFrame => EffectPreviewMath.ShownFrame(Frame);
        public int LastFrame => EffectPreviewMath.LastFrame(length, frameRate, Loop);

        /// <summary>Starts the key from 0, running; false (and nothing playing) when the key is not in the catalog.</summary>
        public bool Play(string key)
        {
            Key = key;
            IsFolder = false;
            return Start(0f, false);
        }

        /// <summary>Toca juntos todos os assets sob a pasta, com o mesmo contexto; devolve quantas instâncias criou.</summary>
        public int PlayFolder(string folder)
        {
            if (folder == null) throw new ArgumentNullException(nameof(folder));
            Key = folder.TrimEnd('/');
            IsFolder = true;
            Start(0f, false);
            return handles.Count;
        }

        public void SetAnchor(AnchorChoice anchor)
        {
            if (Anchor == anchor) return;
            Anchor = anchor;
            Replay();
        }

        public void SetOther(OtherChoice other)
        {
            if (Other == other) return;
            Other = other;
            Replay();
        }

        /// <summary>Golpes do contexto, limitados a 1..<see cref="MaxHits"/>.</summary>
        public void SetHits(int hits)
        {
            hits = Mathf.Clamp(hits, 1, MaxHits);
            if (Hits == hits) return;
            Hits = hits;
            Replay();
        }

        /// <summary>Liga o andar em círculo do alvo; desligado, ele volta à posição inicial.</summary>
        public void SetTargetWalks(bool walks)
        {
            if (TargetWalks == walks) return;
            TargetWalks = walks;
            walkTime = 0f;
            if (!walks) stage.MoveEntity(EffectPreviewStage.TargetId, Vector3.zero);
        }

        /// <summary>Resumes; a one-shot that ended starts again from 0.</summary>
        public void Resume()
        {
            if (Key == null) return;
            if (ended || !AnyActive()) { Start(0f, false); return; }
            SetPaused(false);
        }

        public void Pause()
        {
            if (Key != null) SetPaused(true);
        }

        public void TogglePause()
        {
            if (paused || ended || (Key != null && !AnyActive())) Resume(); else Pause();
        }

        /// <summary>Seek to 0 and pause.</summary>
        public void Stop()
        {
            if (Key == null) return;
            SeekSeconds(0f);
            SetPaused(true);
        }

        /// <summary>Loop flag; it takes effect at once by replaying at the same time position (a loop is set at play time).</summary>
        public void SetLoop(bool loop)
        {
            if (Loop == loop) return;
            Loop = loop;
            Replay();
        }

        /// <summary>Speed multiplier clamped to 0.1..4; applied to the playing instance (the FR-4 multiplier). Returns the clamped value.</summary>
        public float SetSpeed(float speed)
        {
            Speed = EffectPreviewMath.ClampSpeed(speed);
            foreach (var h in handles) stage.Runtime.SetSpeed(h, Speed);
            return Speed;
        }

        /// <summary>Steps by whole frames (pausing first); clamped at frame 0 and at <see cref="LastFrame"/>.</summary>
        public void Step(int frames)
        {
            if (Key == null) return;
            int target = EffectPreviewMath.StepFrame(Frame, frames, LastFrame);
            SetPaused(true);
            SeekSeconds(EffectPreviewMath.FrameToSeconds(target, frameRate));
        }

        public void SeekFrame(int frame) => SeekSeconds(EffectPreviewMath.FrameToSeconds(frame, frameRate));

        /// <summary>Exact seek (clamped to [0, length]); an ended one-shot is started again first.</summary>
        public void SeekSeconds(float seconds)
        {
            if (Key == null) return;
            if (!AllActive() && !Start(0f, true)) return;
            seconds = float.IsNaN(seconds) ? 0f : Mathf.Clamp(seconds, 0f, length);
            SeekAll(seconds);
            stage.Tick(0f);   // the part draws the sought age now, without the clock moving
            ended = false;
        }

        /// <summary>Advances by wall seconds; notices a one-shot that ended.</summary>
        public void Tick(float deltaSeconds)
        {
            if (TargetWalks) Walk(deltaSeconds);
            if (Key == null) return;
            bool wasActive = AnyActive();
            stage.Tick(deltaSeconds);
            if (wasActive && !AnyActive() && !ended)
            {
                ended = true;
                endedAt = length;
            }
        }

        // Plays Key from `seconds` and applies the controller's context, loop, speed and pause; false when nothing was created.
        bool Start(float seconds, bool startPaused)
        {
            foreach (var h in handles) stage.Runtime.Stop(h);
            handles.Clear();
            entries.Clear();
            handle = default;
            ended = false;
            length = 0f; frameRate = 0f;

            if (IsFolder) stage.Catalog.CollectFolder(Key, entries);
            else if (stage.Catalog.TryResolve(Key, out var single)) entries.Add(single);

            var context = Context();
            foreach (var entry in entries)
            {
                var h = stage.Runtime.Play(entry, context, Loop);
                if (!h.IsValid) continue;   // pool cheio (o runtime avisa)
                handles.Add(h);
                stage.Runtime.SetSpeed(h, Speed);
                if (!handle.IsValid) handle = h;
                var inst = stage.Runtime.InstanceOf(h);
                if (inst != null && inst.State == EffectInstanceState.Playing && inst.Length > length)
                {
                    handle = h;
                    length = inst.Length;
                    frameRate = inst.FrameRate;
                }
            }
            if (handles.Count == 0) { SetPaused(false); return false; }

            if (seconds > 0f) SeekAll(Mathf.Min(seconds, length));
            SetPaused(startPaused);
            stage.Tick(0f);
            return true;
        }

        // o contexto vale no toque: mudar uma escolha ou o loop repete o toque atual no mesmo instante
        void Replay()
        {
            if (Key == null || ended || !AnyActive()) return;
            Start(Math.Min(Seconds, length), paused);
        }

        EffectContext Context()
        {
            EffectEnd anchor;
            switch (Anchor)
            {
                case AnchorChoice.Caster: anchor = EffectEnd.Entity(EffectPreviewStage.CasterId); break;
                case AnchorChoice.CellUnderTarget:
                    // o palco não tem mapa: um ponto fixo no chão, onde o alvo está agora
                    stage.TryGetPosition(EffectPreviewStage.TargetId, out var feet);
                    anchor = EffectEnd.At(feet);
                    break;
                default: anchor = EffectEnd.Entity(EffectPreviewStage.TargetId); break;
            }
            var other = Other == OtherChoice.Caster ? EffectEnd.Entity(EffectPreviewStage.CasterId)
                : Other == OtherChoice.Target ? EffectEnd.Entity(EffectPreviewStage.TargetId)
                : default;
            return new EffectContext(anchor, other, Hits);
        }

        // um one-shot que já teria terminado nesse instante é encerrado, como no toque contínuo
        void SeekAll(float seconds)
        {
            foreach (var h in handles)
            {
                var inst = stage.Runtime.InstanceOf(h);
                if (inst == null) continue;
                if (!Loop && inst.State == EffectInstanceState.Playing && inst.Length < seconds) stage.Runtime.Stop(h);
                else stage.Runtime.Seek(h, seconds);
            }
        }

        bool AnyActive()
        {
            foreach (var h in handles) if (stage.Runtime.IsActive(h)) return true;
            return false;
        }

        bool AllActive()
        {
            foreach (var h in handles) if (!stage.Runtime.IsActive(h)) return false;
            return handles.Count > 0;
        }

        // segue o relógio do preview: pausado, o alvo também para
        void Walk(float deltaSeconds)
        {
            walkTime = Mathf.Repeat(walkTime + deltaSeconds * stage.Runtime.TimeScale, WalkPeriod);
            float angle = walkTime / WalkPeriod * 2f * Mathf.PI;
            stage.MoveEntity(EffectPreviewStage.TargetId,
                new Vector3(Mathf.Sin(angle), 0f, 1f - Mathf.Cos(angle)) * WalkRadius);
        }

        void SetPaused(bool value)
        {
            paused = value;
            stage.Runtime.TimeScale = value ? 0f : 1f;
        }
    }
}
