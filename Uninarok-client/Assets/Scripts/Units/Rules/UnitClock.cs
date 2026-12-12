using Uninarok.Sprites;

namespace Uninarok.Units
{
    /// <summary>
    /// The one clock of a unit (PLAN-0009 4.4, D9, D19; SPEC-0009 FR-5, FR-7, FR-8): the body's frame time drives it and every
    /// part shows the body's frame. Pure, no allocation. The elapsed time is kept inside one frame and the ticks inside one
    /// loop, so nothing drifts.
    /// </summary>
    public struct UnitClock
    {
        public int Animation;
        public PlayMode Mode;
        /// <summary>Multiplies the body's frame time: 2 plays at half speed (walk and attack speed, later specs).</summary>
        public float Speed;
        /// <summary>
        /// While above 0 the animation lasts exactly this many ms: each frame lasts <c>FitMs / FrameCount</c> of the action shown,
        /// whatever the file's frame time and the direction (SPEC-0011 FR-4, PLAN-0011 4.9). <see cref="Play"/> sets it to 0.
        /// </summary>
        public int FitMs;
        /// <summary>
        /// Congelado (SPEC-0015 FR-4): o relógio não avança e mostra o frame em que está (a ação de cast fica no frame 0). <see cref="Play"/>
        /// o desliga.
        /// </summary>
        public bool Frozen;
        /// <summary>
        /// A fatia da ação que toca (SPEC-0015 FR-4): <see cref="SliceCount"/> frames a partir de <see cref="SliceFirst"/>; 0 é a ação
        /// inteira. Os frames da fatia contam de 0 em <see cref="Ticks"/>. <see cref="Play"/> a zera.
        /// </summary>
        public byte SliceFirst, SliceCount;

        float _elapsedMs;   // into the current frame
        float _fitMs;       // into the animation, while FitMs is set
        int _ticks;         // whole frames since the animation started, wrapped (see Advance)
        bool _finished;

        // Quadros em que a animação entrou (PLAN-0017 4.1): o que o último Advance atravessou.
        bool _fresh;        // Play sem Advance: a posição inicial ainda não foi contada
        bool _started;
        int _entered;
        int _cycleFirst, _cycleCount, _cycleHead;

        /// <summary>
        /// Posições atravessadas pelo último <see cref="Advance"/>, no máximo um ciclo da ação (ou da fatia). Vale 0 parado e logo
        /// após <see cref="SetFrame"/> (SPEC-0017 FR-2).
        /// </summary>
        public int Entered => _entered;
        /// <summary>O último <see cref="Advance"/> foi o primeiro após <see cref="Play"/> e conta a posição inicial.</summary>
        public bool Started => _started;

        /// <summary>Frame times passed since the animation started; wraps at <see cref="TickWrap"/>.</summary>
        public int Ticks => _ticks;
        /// <summary>True once a play-once animation reached its end.</summary>
        public bool Finished => _finished;

        /// <summary>
        /// Ticks wrap at this value: a multiple of every frame count up to 10, and of 12, 16, 24 and 48 (the group sizes of
        /// animated headgears, D19), so a wrap never shows.
        /// </summary>
        public const int TickWrap = 5040 * 2;

        public void Play(int animation, PlayMode mode)
        {
            Animation = animation;
            Mode = mode;
            if (!(Speed > 0f)) Speed = 1f;
            FitMs = 0;
            Frozen = false;
            SliceFirst = SliceCount = 0;
            _fitMs = 0f;
            _elapsedMs = 0f;
            _ticks = 0;
            _finished = false;
            _fresh = true;
            _started = false;
            _entered = 0;
        }

        /// <summary>
        /// Advances by the body action's frame time and returns the body's frame. With <paramref name="headFrame"/> ≥ 0 (a
        /// player idle or sitting) the frame is the head facing and time only moves <see cref="Ticks"/>. A play-once animation
        /// stops on its last frame; <paramref name="ended"/> is true once, when an <see cref="PlayMode.OnceEnd"/> animation has
        /// shown its last frame for its full time.
        /// </summary>
        public int Advance(float deltaMs, in SpriteAnimation.ActionData body, int headFrame, out bool ended)
        {
            ended = false;
            int count = body.FrameCount;
            int first = 0;
            if (SliceCount > 0 && SliceFirst < count)
            {
                first = SliceFirst;
                count = System.Math.Min(SliceCount, count - first);
            }
            _cycleFirst = first;
            _cycleCount = count;
            _cycleHead = headFrame;
            _started = _fresh;
            _fresh = false;
            int passed = 0;
            if (!Frozen)
            {
                if (FitMs > 0 && count > 0) passed = AdvanceFit(deltaMs, count, ref ended);
                else passed = AdvanceFrames(deltaMs, body.FrameMs, count, headFrame, ref ended);
            }
            _entered = count > 0 ? System.Math.Min(System.Math.Min(passed, count) + (_started ? 1 : 0), count) : 0;

            if (headFrame >= 0) return count > 0 ? headFrame % count : 0;
            return first + FrameOf(count);
        }

        /// <summary>
        /// Quadro do corpo da <paramref name="k"/>-ésima posição atravessada pelo último <see cref="Advance"/>, com 0 na atual e
        /// <paramref name="k"/> menor que <see cref="Entered"/>. Já inclui <see cref="SliceFirst"/>.
        /// </summary>
        public int EnteredFrame(int k)
        {
            int count = _cycleCount;
            if (count <= 0) return 0;
            if (_cycleHead >= 0) return _cycleHead % count;
            int position = (FrameOf(count) - k) % count;
            return _cycleFirst + (position < 0 ? position + count : position);
        }

        // Pelo tempo de quadro do arquivo; devolve quantas posições novas foram atravessadas.
        int AdvanceFrames(float deltaMs, float bodyFrameMs, int count, int headFrame, ref bool ended)
        {
            float frameMs = bodyFrameMs * (Speed > 0f ? Speed : 1f);
            if (frameMs < 0.001f) frameMs = 0.001f;

            if (_finished) return 0;
            _elapsedMs += deltaMs;
            if (_elapsedMs < frameMs) return 0;
            int passed = (int)(_elapsedMs / frameMs);
            _elapsedMs -= passed * frameMs;
            if (Mode == PlayMode.Loop || count <= 0)
            {
                _ticks = Wrap(_ticks, passed, headFrame >= 0 ? TickWrap : LoopWrap(count));
                return passed;
            }
            // Once: the last frame is shown for its own time, then the animation is over.
            // A direction with fewer frames may leave the ticks past its end: that is not an entry.
            int before = System.Math.Min(_ticks, count - 1);
            _ticks += passed;
            if (_ticks >= count)
            {
                _ticks = count - 1;
                _elapsedMs = 0f;
                _finished = true;
                ended = Mode == PlayMode.OnceEnd;
            }
            return _ticks - before;
        }

        // FitMs: time into the animation, not frames, so a direction with another frame count shows the same point of it.
        // The position before the step is counted with this action's frame count too, so turning is not an entry.
        int AdvanceFit(float deltaMs, int count, ref bool ended)
        {
            bool wasFinished = _finished;
            int before = FitPosition(count);
            int cycles = 0;
            if (!_finished)
            {
                _fitMs += deltaMs;
                if (Mode == PlayMode.Loop)
                {
                    cycles = (int)(_fitMs / FitMs);
                    _fitMs %= FitMs;
                }
                else if (_fitMs >= FitMs)
                {
                    _fitMs = FitMs;
                    _finished = true;
                    ended = Mode == PlayMode.OnceEnd;
                }
            }
            _ticks = _finished ? count - 1 : FitPosition(count);
            if (wasFinished) return 0;
            // More than one cycle is one cycle (and the product cannot overflow).
            return cycles > 1 ? count : cycles * count + _ticks - before;
        }

        int FitPosition(int count) => System.Math.Min(count - 1, (int)(_fitMs * count / FitMs));

        /// <summary>The frame of an action with <paramref name="count"/> frames, without advancing.</summary>
        public int FrameOf(int count)
        {
            if (count <= 0) return 0;
            if (Mode == PlayMode.Loop) return _ticks % count;
            return _ticks < count ? _ticks : count - 1;
        }

        /// <summary>
        /// Moves the clock to a frame of the current animation (tools: step and scrub). O quadro posto assim não conta como entrada.
        /// </summary>
        public void SetFrame(int frame)
        {
            MoveTo(frame);
            _fresh = false;
            _started = false;
            _entered = 0;
        }

        /// <summary>
        /// Congela em um quadro (pose de cast) sem anular a entrada: logo após <see cref="Play"/>, o primeiro <see cref="Advance"/>
        /// ainda conta a pose (PLAN-0017 4.1).
        /// </summary>
        public void Freeze(int frame)
        {
            Frozen = true;
            MoveTo(frame);
        }

        void MoveTo(int frame)
        {
            _ticks = frame < 0 ? 0 : frame;
            _elapsedMs = 0f;
            _finished = false;
        }

        /// <summary>
        /// The frame a part with <paramref name="partCount"/> frames shows for the body's <paramref name="bodyFrame"/> (D19): while
        /// the frame is the head facing, a part with 3 × k frames plays its group of k on the clock's ticks; otherwise the
        /// body's frame, wrapped.
        /// </summary>
        public static int PartFrame(int bodyFrame, int partCount, int headFrame, int ticks)
        {
            if (partCount <= 0) return 0;
            if (headFrame >= 0 && partCount > 3 && partCount % 3 == 0)
            {
                int group = partCount / 3;
                return (headFrame % 3) * group + ticks % group;
            }
            return bodyFrame % partCount;
        }

        // A loop's own count times itself would do; a whole number of loops keeps every part's wrap equal to the body's.
        static int LoopWrap(int count) => count > 0 ? count : 1;

        static int Wrap(int ticks, int passed, int wrap) => (int)(((long)ticks + passed) % wrap);
    }
}
