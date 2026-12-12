using NUnit.Framework;
using Uninarok.Sprites;

namespace Uninarok.Units.Tests
{
    // TASKS-0009 T3.2 (FR-5, FR-7, FR-8; PLAN-0009 4.4, D9, D19)
    public class UnitClockTests
    {
        static SpriteAnimation.ActionData Action(int frames, float ms = 100f) => new SpriteAnimation.ActionData { FrameCount = frames, FrameMs = ms };

        static UnitClock Clock(PlayMode mode = PlayMode.Loop, int animation = (int)PcAnimation.Walk)
        {
            var c = new UnitClock();
            c.Play(animation, mode);
            return c;
        }

        [Test]
        public void UnitClock_BodyDrivesFrame_TrailOf150msFollows100msBody()
        {
            var body = Action(8, 100f);
            var c = Clock();
            for (int i = 0; i < 40; i++)
            {
                int frame = c.Advance(i == 0 ? 0f : 50f, body, -1, out _);
                Assert.That(frame, Is.EqualTo(i / 2 % 8), $"at {i * 50} ms");
                Assert.That(UnitClock.PartFrame(frame, 8, -1, c.Ticks), Is.EqualTo(frame), "a trail with its own 150 ms shows the body's frame");
                Assert.That(UnitClock.PartFrame(frame, 5, -1, c.Ticks), Is.EqualTo(frame % 5), "fewer frames wrap");
            }
        }

        [Test]
        public void UnitClock_NoDriftAfter10MinutesSimulated()
        {
            var body = Action(8, 100f);
            var c = Clock();
            const float dt = 1000f / 60f;
            int frame = 0;
            const int frames = 10 * 60 * 60;
            for (int i = 0; i < frames; i++)
            {
                frame = c.Advance(dt, body, -1, out _);
                Assert.That(c.Ticks, Is.LessThan(8));
                Assert.That(UnitClock.PartFrame(frame, 8, -1, c.Ticks), Is.EqualTo(frame));
            }
            // 600,000 ms = 6,000 frame times = 750 loops: back at the start, give or take one frame of float rounding.
            Assert.That(frame, Is.EqualTo(0).Or.EqualTo(7));
        }

        [Test]
        public void UnitClock_OnceHoldStops()
        {
            var body = Action(4, 100f);
            var c = Clock(PlayMode.OnceHold, (int)PcAnimation.Dead);
            Assert.That(c.Advance(250f, body, -1, out bool ended), Is.EqualTo(2));
            Assert.That(ended, Is.False);
            Assert.That(c.Advance(500f, body, -1, out ended), Is.EqualTo(3));
            Assert.That(c.Advance(10000f, body, -1, out ended), Is.EqualTo(3), "holds the last frame");
            Assert.That(ended, Is.False, "hold does not report");
            Assert.That(c.Finished, Is.True);
        }

        [Test]
        public void UnitClock_OnceEndReportsOnce()
        {
            var body = Action(4, 100f);
            var c = Clock(PlayMode.OnceEnd, (int)PcAnimation.Attack1);
            c.Advance(350f, body, -1, out bool ended);
            Assert.That(ended, Is.False, "the last frame is still being shown");
            int frame = c.Advance(50f, body, -1, out ended);
            Assert.That(ended, Is.True);
            Assert.That(frame, Is.EqualTo(3));
            for (int i = 0; i < 10; i++)
            {
                c.Advance(100f, body, -1, out ended);
                Assert.That(ended, Is.False);
            }
            c.Play((int)PcAnimation.Attack1, PlayMode.OnceEnd);
            c.Advance(1000f, body, -1, out ended);
            Assert.That(ended, Is.True, "playing again reports again, even over a long frame");
        }

        [Test]
        public void UnitClock_IdleAndSit_FrameIsHeadFacing()
        {
            var body = Action(3, 100f);
            foreach (var animation in new[] { PcAnimation.Idle, PcAnimation.Sit })
            {
                Assert.That(UnitAnimations.IsHeadFrame((int)animation), Is.True);
                var c = Clock(PlayMode.Loop, (int)animation);
                foreach (var head in new[] { HeadFacing.Straight, HeadFacing.Left, HeadFacing.Right })
                    for (int i = 0; i < 10; i++) Assert.That(c.Advance(70f, body, (int)head, out _), Is.EqualTo((int)head));
            }
            Assert.That(UnitAnimations.IsHeadFrame((int)PcAnimation.Walk), Is.False);
        }

        [Test]
        public void UnitClock_HeadFacingIgnoredWhileWalking_ShowsAgainOnIdle()
        {
            var c = Clock(PlayMode.Loop, (int)PcAnimation.Idle);
            Assert.That(c.Advance(10f, Action(3, 100f), (int)HeadFacing.Left, out _), Is.EqualTo(2));
            c.Play((int)PcAnimation.Walk, PlayMode.Loop);
            Assert.That(c.Advance(250f, Action(8, 100f), -1, out _), Is.EqualTo(2), "two frame times");
            Assert.That(c.Advance(100f, Action(8, 100f), -1, out _), Is.EqualTo(3));
            c.Play((int)PcAnimation.Idle, PlayMode.Loop);
            Assert.That(c.Advance(10f, Action(3, 100f), (int)HeadFacing.Left, out _), Is.EqualTo(2));
        }

        [Test]
        public void UnitClock_AnimatedHeadgear_PlaysItsGroup_ForTheHeadFacing()
        {
            var body = Action(3, 100f);
            var c = Clock(PlayMode.Loop, (int)PcAnimation.Idle);
            for (int i = 0; i < 20; i++)
            {
                int frame = c.Advance(i == 0 ? 0f : 100f, body, (int)HeadFacing.Right, out _);
                Assert.That(UnitClock.PartFrame(frame, 24, (int)HeadFacing.Right, c.Ticks), Is.EqualTo(8 + i % 8), "8 frames per head facing");
                Assert.That(UnitClock.PartFrame(frame, 3, (int)HeadFacing.Right, c.Ticks), Is.EqualTo(1));
            }
        }

        [Test]
        public void UnitClock_Speed_And_SetFrame()
        {
            var body = Action(4, 100f);
            var c = Clock();
            c.Speed = 2f;
            Assert.That(c.Advance(150f, body, -1, out _), Is.EqualTo(0));
            Assert.That(c.Advance(50f, body, -1, out _), Is.EqualTo(1));
            c.SetFrame(3);
            Assert.That(c.FrameOf(4), Is.EqualTo(3));
        }

        // TASKS-0011 T5.1 (SPEC-0011 FR-4; PLAN-0011 4.9): an attack lasts its attackMT whatever its frames.
        [Test]
        public void UnitClock_FitMs_LastsExactly_AnyFrameCount()
        {
            foreach (int duration in new[] { 288, 500, 1320 })
                for (int frames = 1; frames <= 12; frames++)
                {
                    var body = Action(frames, 77f);
                    var c = Clock(PlayMode.OnceEnd, (int)PcAnimation.Attack1);
                    c.FitMs = duration;
                    int last = -1, ends = 0;
                    for (int ms = 1; ms <= duration + 50; ms++)
                    {
                        int frame = c.Advance(1f, body, -1, out bool ended);
                        if (ended) ends++;
                        Assert.That(frame, Is.GreaterThanOrEqualTo(last), "frames only go forward");
                        last = frame;
                        if (ms == duration - 1) Assert.That(c.Finished, Is.False, $"{frames} frames over {duration} ms: not before");
                        if (ms == duration) Assert.That(c.Finished, Is.True, $"{frames} frames over {duration} ms: exactly then");
                        if (ms == duration / 2 && frames > 1) Assert.That(frame, Is.EqualTo(frames * (duration / 2) / duration), "half way");
                    }
                    Assert.That((last, ends), Is.EqualTo((frames - 1, 1)));
                }

            var play = Clock();
            play.FitMs = 500;
            play.Play((int)PcAnimation.Walk, PlayMode.Loop);
            Assert.That(play.FitMs, Is.EqualTo(0), "Play goes back to the file's frame time");
        }

        [Test]
        public void UnitClock_FitMs_AnotherFrameCountKeepsTheTime()
        {
            var c = Clock(PlayMode.OnceHold, (int)PcAnimation.Attack1);
            c.FitMs = 600;
            Assert.That(c.Advance(300f, Action(8, 100f), -1, out _), Is.EqualTo(4));
            Assert.That(c.Advance(0f, Action(6, 100f), -1, out _), Is.EqualTo(3), "half way in a direction with 6 frames too");
            Assert.That(c.Advance(150f, Action(6, 100f), -1, out _), Is.EqualTo(4));
        }

        // SPEC-0015 FR-4 (PLAN-0015 4.5): the cast action is held at frame 0 for as long as it lasts.
        [Test]
        public void UnitClock_Frozen_DoesNotAdvance()
        {
            var body = Action(6, 100f);
            var c = Clock(PlayMode.OnceHold, (int)PcAnimation.Cast);
            c.Frozen = true;
            c.SetFrame(0);
            for (int i = 0; i < 100; i++) Assert.That(c.Advance(1000f, body, -1, out bool ended), Is.EqualTo(0), "frame 0, however long it lasts");
            Assert.That(c.Ticks, Is.EqualTo(0));
            c.Play((int)PcAnimation.Attack1, PlayMode.OnceHold);
            Assert.That(c.Frozen, Is.False, "Play thaws it");
            Assert.That(c.Advance(250f, body, -1, out _), Is.EqualTo(2));
        }

        [Test]
        public void UnitClock_Slice_PlaysOnlyThoseFrames()
        {
            var body = Action(8, 100f);
            var c = Clock(PlayMode.OnceHold, (int)PcAnimation.Attack1);
            c.SliceFirst = 2;
            c.SliceCount = 3;
            Assert.That(c.Advance(0f, body, -1, out _), Is.EqualTo(2));
            Assert.That(c.Advance(100f, body, -1, out _), Is.EqualTo(3));
            Assert.That(c.Advance(100f, body, -1, out _), Is.EqualTo(4));
            Assert.That(c.Advance(1000f, body, -1, out _), Is.EqualTo(4), "holds the slice's last frame");
            c.Play((int)PcAnimation.Attack1, PlayMode.OnceHold);
            c.FitMs = 300;
            c.SliceFirst = 4;
            c.SliceCount = 2;
            Assert.That(c.Advance(0f, body, -1, out _), Is.EqualTo(4));
            Assert.That(c.Advance(160f, body, -1, out _), Is.EqualTo(5), "300 ms over the 2 frames of the slice");
            Assert.That(c.Advance(200f, body, -1, out _), Is.EqualTo(5));
        }

        // TASKS-0017 T1.1 (SPEC-0017 FR-2; PLAN-0017 4.1): os quadros em que a animação entrou, um caso por linha da tabela.

        // Os quadros atravessados pelo passo, do mais antigo ao atual.
        static int[] Step(ref UnitClock c, float deltaMs, in SpriteAnimation.ActionData body, int head = -1)
        {
            c.Advance(deltaMs, body, head, out _);
            var frames = new int[c.Entered];
            for (int k = 0; k < frames.Length; k++) frames[frames.Length - 1 - k] = c.EnteredFrame(k);
            return frames;
        }

        [Test]
        public void UnitClock_Entered_FirstAdvanceAfterPlay_CountsTheFirstPosition()
        {
            var body = Action(8);
            var c = Clock();
            Assert.That(Step(ref c, 0f, body), Is.EqualTo(new[] { 0 }));
            Assert.That(c.Started, Is.True);
            Assert.That(Step(ref c, 50f, body), Is.Empty, "still on it");
            Assert.That(c.Started, Is.False);

            c.Play((int)PcAnimation.Walk, PlayMode.Loop);
            Assert.That((c.Entered, c.Started), Is.EqualTo((0, false)), "nothing before the Advance");
            Assert.That(Step(ref c, 250f, body), Is.EqualTo(new[] { 0, 1, 2 }), "the first one and those a long step went over");
            Assert.That(c.Started, Is.True);
        }

        [Test]
        public void UnitClock_Entered_Loop_OnePerFramePassed_WrapIncluded()
        {
            var body = Action(4);
            var c = Clock();
            var all = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 24; i++) all.AddRange(Step(ref c, i == 0 ? 0f : 50f, body));
            Assert.That(all, Is.EqualTo(new[] { 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3 }), "three cycles");

            Assert.That(Step(ref c, 250f, body), Is.EqualTo(new[] { 0, 1, 2 }), "skipped frames and the wrap");
            Assert.That(Step(ref c, 1000f, body), Has.Length.EqualTo(4), "at most one cycle");

            var one = Action(1);
            c.Play((int)PcAnimation.Walk, PlayMode.Loop);
            Assert.That(Step(ref c, 0f, one), Is.EqualTo(new[] { 0 }));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(Step(ref c, 50f, one), Is.Empty);
                Assert.That(Step(ref c, 50f, one), Is.EqualTo(new[] { 0 }), "a loop of one frame enters it again");
            }
        }

        [TestCase(PlayMode.OnceHold)]
        [TestCase(PlayMode.OnceEnd)]
        public void UnitClock_Entered_Once_UpToTheLastFrame_ThenNone(PlayMode mode)
        {
            var body = Action(4);
            var c = Clock(mode, (int)PcAnimation.Attack1);
            Assert.That(Step(ref c, 0f, body), Is.EqualTo(new[] { 0 }));
            Assert.That(Step(ref c, 150f, body), Is.EqualTo(new[] { 1 }));
            Assert.That(Step(ref c, 1000f, body), Is.EqualTo(new[] { 2, 3 }), "no wrap");
            for (int i = 0; i < 5; i++) Assert.That(Step(ref c, 100f, body), Is.Empty, "parked on the last frame");

            c.Play((int)PcAnimation.Attack1, mode);
            Step(ref c, 350f, body);
            Assert.That(Step(ref c, 50f, body), Is.Empty, "the end of the last frame is not an entry");
            Assert.That(c.Finished, Is.True);

            c.Play((int)PcAnimation.Attack1, mode);
            Step(ref c, 250f, body);
            Assert.That(Step(ref c, 100f, Action(2)), Is.Empty, "turned to fewer frames");
        }

        [Test]
        public void UnitClock_Entered_FitMs_ByTime_TurningIsNotAnEntry()
        {
            var body = Action(8, 77f);
            var other = Action(6, 77f);
            var c = Clock(PlayMode.OnceEnd, (int)PcAnimation.Attack1);
            c.FitMs = 80;
            Assert.That(Step(ref c, 0f, body), Is.EqualTo(new[] { 0 }));
            Assert.That(Step(ref c, 45f, body), Is.EqualTo(new[] { 1, 2, 3, 4 }), "a fast attack keeps its skipped frames");
            Assert.That(Step(ref c, 0f, other), Is.Empty, "turning");
            Assert.That(Step(ref c, 0f, body), Is.Empty, "turning back");
            Assert.That(Step(ref c, 100f, other), Is.EqualTo(new[] { 4, 5 }), "counted in the action shown");
            Assert.That(Step(ref c, 100f, body), Is.Empty, "ended");

            c.Play((int)PcAnimation.Walk, PlayMode.Loop);
            c.FitMs = 400;
            Assert.That(Step(ref c, 350f, Action(4)), Is.EqualTo(new[] { 0, 1, 2, 3 }));
            Assert.That(Step(ref c, 100f, Action(4)), Is.EqualTo(new[] { 0 }), "the wrap");
            Assert.That(Step(ref c, 400f, Action(4)), Is.EqualTo(new[] { 1, 2, 3, 0 }), "a whole cycle");
            Assert.That(Step(ref c, 4000f, Action(4)), Has.Length.EqualTo(4), "at most one cycle");
        }

        [Test]
        public void UnitClock_Entered_AfterSetFrame_IsZero()
        {
            var body = Action(4);
            var c = Clock(PlayMode.OnceHold, (int)PcAnimation.Dead);
            c.SetFrame(3);
            Assert.That(Step(ref c, 0f, body), Is.Empty, "already dead when it appears");
            Assert.That(c.Started, Is.False);
            Assert.That(Step(ref c, 1000f, body), Is.Empty);

            c.Play((int)PcAnimation.Walk, PlayMode.Loop);
            Step(ref c, 0f, body);
            c.SetFrame(2);
            Assert.That(c.Entered, Is.EqualTo(0));
            Assert.That(Step(ref c, 0f, body), Is.Empty);
            Assert.That(Step(ref c, 100f, body), Is.EqualTo(new[] { 3 }), "time goes on from there");
        }

        [Test]
        public void UnitClock_Entered_Slice_OnlyItsFrames()
        {
            var body = Action(8);
            var c = Clock();
            c.SliceFirst = 2;
            c.SliceCount = 3;
            Assert.That(Step(ref c, 0f, body), Is.EqualTo(new[] { 2 }));
            Assert.That(Step(ref c, 300f, body), Is.EqualTo(new[] { 3, 4, 2 }));
            Assert.That(Step(ref c, 1000f, body), Has.Length.EqualTo(3), "a cycle is the slice");

            c.Play((int)PcAnimation.Attack1, PlayMode.OnceHold);
            c.FitMs = 200;
            c.SliceFirst = 4;
            c.SliceCount = 2;
            Assert.That(Step(ref c, 150f, body), Is.EqualTo(new[] { 4, 5 }));
            Assert.That(Step(ref c, 1000f, body), Is.Empty);
        }

        [Test]
        public void UnitClock_Freeze_KeepsTheEntry()
        {
            var body = Action(6);
            var c = Clock(PlayMode.OnceHold, (int)PcAnimation.Cast);
            c.Freeze(2);
            Assert.That(c.Frozen, Is.True);
            Assert.That(Step(ref c, 1000f, body), Is.EqualTo(new[] { 2 }));
            Assert.That(c.Started, Is.True);
            for (int i = 0; i < 5; i++) Assert.That(Step(ref c, 1000f, body), Is.Empty);
        }

        [Test]
        public void UnitClock_Entered_HeadFrames_OnePerTick_ShowTheHeadFacing()
        {
            var body = Action(3);
            var c = Clock(PlayMode.Loop, (int)PcAnimation.Idle);
            int head = (int)HeadFacing.Left;
            Assert.That(Step(ref c, 0f, body, head), Is.EqualTo(new[] { head }));
            Assert.That(c.Started, Is.True);
            Assert.That(Step(ref c, 200f, body, head), Is.EqualTo(new[] { head, head }));
            Assert.That(c.Started, Is.False);
            Assert.That(Step(ref c, 0f, body, (int)HeadFacing.Right), Is.Empty, "turning the head");
        }
    }

    // TASKS-0009 T3.3 (FR-7)
    public class UnitAnimationsTests
    {
        [TestCase(PcAnimation.Attack1, MonsterAnimation.Attack)]
        [TestCase(PcAnimation.Attack2, MonsterAnimation.Attack)]
        [TestCase(PcAnimation.Attack3, MonsterAnimation.Attack)]
        [TestCase(PcAnimation.Dead, MonsterAnimation.Die)]
        [TestCase(PcAnimation.Hurt, MonsterAnimation.Hurt)]
        [TestCase(PcAnimation.Walk, MonsterAnimation.Walk)]
        [TestCase(PcAnimation.Idle, MonsterAnimation.Idle)]
        [TestCase(PcAnimation.Sit, MonsterAnimation.Idle)]
        [TestCase(PcAnimation.Cast, MonsterAnimation.Idle)]
        [TestCase(PcAnimation.PickUp, MonsterAnimation.Idle)]
        public void ToUnit_MapsByName(PcAnimation player, MonsterAnimation unit) => Assert.That(UnitAnimations.ToUnit(player), Is.EqualTo(unit));

        [Test]
        public void TheValues_AreTheDocumentedOnes()
        {
            Assert.That((int)PcAnimation.Standby, Is.EqualTo(4));
            Assert.That((int)PcAnimation.Dead * 8, Is.EqualTo(64));
            Assert.That((int)PcAnimation.Cast * 8, Is.EqualTo(96));
            Assert.That((int)MonsterAnimation.Die * 8, Is.EqualTo(32));
        }
    }
}
