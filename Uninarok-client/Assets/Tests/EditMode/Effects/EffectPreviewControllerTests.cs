using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Uninarok.Effects.Editor;

namespace Uninarok.Effects.Tests
{
    /// <summary>
    /// FR-11: the browse list built from the project's effect assets (the index asset does not exist yet) and the play state of
    /// the preview window, driven without a window. The window's own drawing is not covered here.
    /// </summary>
    public sealed class EffectPreviewControllerTests
    {
        const string SparkleKey = "texture/effect/_authored/warp_portal/sparkle.quad";

        EffectBrowseSource source;
        EffectPreviewStage stage;
        EffectPreviewController player;

        [SetUp]
        public void SetUp()
        {
            source = EffectBrowseSource.Load();
            stage = new EffectPreviewStage(source.CreateCatalog());
            player = new EffectPreviewController(stage);
        }

        [TearDown]
        public void TearDown()
        {
            stage?.Dispose();
            source?.Dispose();
        }

        [Test]
        public void FilterWarpPortal_ListsExactlyTheThreeWarpKeys_FR11()
        {
            var keys = source.Keys;
            var hits = EffectBrowse.Filter(keys, "warp_portal").Select(i => keys[i]).ToArray();
            Assert.That(hits, Is.EqualTo(new[]
            {
                "texture/effect/_authored/warp_portal/ring_inner.cylinder",
                "texture/effect/_authored/warp_portal/ring_outer.cylinder",
                "texture/effect/_authored/warp_portal/sparkle.quad",
            }));
            Assert.That(keys.SequenceEqual(keys.OrderBy(k => k, System.StringComparer.Ordinal)), Is.True, "keys sorted ordinal");
        }

        // T8.11 (FR-6, FR-11, plan D40): selecting a sprite effect after a mesh effect shows the sprite alone, as on a fresh stage
        [Test]
        public void Play_SpriteAfterSparkle_RendersLikeAFreshStage_FR11()
        {
            const string sprite = "sprite/이팩트/fireball.act";
            stage.Distance = 6f;
            Assert.That(player.Play(SparkleKey), Is.True);
            player.SeekSeconds(38f / 60f);
            var sparkle = Capture(stage);
            Assert.That(player.Play(sprite), Is.True);
            player.SeekSeconds(0.2f);
            var after = Capture(stage);

            using (var freshSource = EffectBrowseSource.Load())
            using (var freshStage = new EffectPreviewStage(freshSource.CreateCatalog()))
            {
                freshStage.Distance = 6f;
                var freshPlayer = new EffectPreviewController(freshStage);
                Assert.That(freshPlayer.Play(sprite), Is.True);
                freshPlayer.SeekSeconds(0.2f);
                var fresh = Capture(freshStage);
                int differing = 0, sparkleDiffers = 0;
                for (int i = 0; i < fresh.Length; i++)
                {
                    if (Delta(fresh[i], after[i]) > 12) differing++;
                    if (Delta(sparkle[i], fresh[i]) > 12) sparkleDiffers++;
                }
                Assert.That(sparkleDiffers, Is.GreaterThan(50), "the two frames differ at all (the check can fail)");
                Assert.That(differing, Is.EqualTo(0), "pixels of the sparkle left on the stage after selecting the sprite");
            }
        }

        static int Delta(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        static Color32[] Capture(EffectPreviewStage s)
        {
            var tex = new Texture2D(2, 2);
            try
            {
                Assert.That(tex.LoadImage(EffectEvidence.CapturePng(s, 256, 256)), Is.True);
                return tex.GetPixels32();
            }
            finally { Object.DestroyImmediate(tex); }
        }

        [Test]
        public void Tick_NTicksOfDt_AdvanceTheAgeByExactlyNDt_AtSpeedOne_FR11()
        {
            Assert.That(player.Play(SparkleKey), Is.True);
            player.SetLoop(true);
            float dt = 0.01f;
            for (int i = 0; i < 10; i++) player.Tick(dt);
            Assert.That(player.Seconds, Is.EqualTo(10 * dt).Within(1e-4f));
        }

        [Test]
        public void Step_ChangesTheShownFrameByOne_FR11()
        {
            Assert.That(player.Play(SparkleKey), Is.True);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(1));
            Assert.That(player.Length, Is.GreaterThan(0f));
            Assert.That(player.FrameRate, Is.EqualTo(stage.Runtime.Settings.AuthoredFrameRate), "authored entries step at AuthoredFrameRate");

            player.Pause();
            player.SeekFrame(10);
            Assert.That(player.ShownFrame, Is.EqualTo(10));
            player.Step(1);
            Assert.That(player.ShownFrame, Is.EqualTo(11));
            Assert.That(player.Paused, Is.True, "a step pauses");
            player.Step(-1);
            Assert.That(player.ShownFrame, Is.EqualTo(10));
            player.Step(-1);
            Assert.That(player.ShownFrame, Is.EqualTo(9));
        }

        [Test]
        public void Step_ClampsAtFrameZeroAndLastFrame_FR11()
        {
            player.Play(SparkleKey);
            player.Stop();
            Assert.That(player.ShownFrame, Is.EqualTo(0));
            Assert.That(player.Paused, Is.True);
            player.Step(-1);
            Assert.That(player.ShownFrame, Is.EqualTo(0));

            int last = player.LastFrame;
            Assert.That(last, Is.GreaterThan(0));
            player.SeekFrame(last);
            Assert.That(player.ShownFrame, Is.EqualTo(last));
            player.Step(1);
            Assert.That(player.ShownFrame, Is.EqualTo(last));
        }

        [Test]
        public void PauseHoldsTheFrameAndResumeAdvances_FR11()
        {
            player.Play(SparkleKey);
            player.Pause();
            player.SeekFrame(5);
            float before = player.Seconds;
            player.Tick(0.05f);
            Assert.That(player.Seconds, Is.EqualTo(before), "paused: TimeScale 0");

            player.Resume();
            player.Tick(0.05f);
            Assert.That(player.Seconds, Is.GreaterThan(before));
        }

        [Test]
        public void SpeedIsClampedAndScalesTheClock_FR11()
        {
            player.Play(SparkleKey);
            Assert.That(player.SetSpeed(10f), Is.EqualTo(4f));
            Assert.That(stage.Runtime.SpeedOf(player.Handle), Is.EqualTo(4f));
            Assert.That(player.SetSpeed(0f), Is.EqualTo(0.1f));
            Assert.That(player.SetSpeed(2f), Is.EqualTo(2f));

            player.Pause();
            player.SeekSeconds(0f);
            player.Resume();
            player.Tick(0.01f);
            Assert.That(player.Seconds, Is.EqualTo(0.02f).Within(1e-4f));
        }

        [Test]
        public void LoopOffEndsTheEffectAndStepRestartsIt_FR11()
        {
            player.Play(SparkleKey);
            player.SetLoop(false);
            Assert.That(player.Loop, Is.False);
            player.Tick(player.Length + 0.5f);
            Assert.That(player.Ended, Is.True);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(0));
            Assert.That(player.ShownFrame, Is.EqualTo(player.LastFrame));

            player.Step(-1);
            Assert.That(player.Ended, Is.False);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(1));
            Assert.That(player.ShownFrame, Is.EqualTo(player.LastFrame - 1));
        }

        // ---- T16.7: contexto escolhido e pasta ----

        const string WarpFolder = "texture/effect/_authored/warp_portal";

        [Test]
        public void PlayFolder_PlaysEveryAssetOfTheFolderWithTheSameContext_FR11()
        {
            player.SetAnchor(EffectPreviewController.AnchorChoice.Caster);
            player.SetOther(EffectPreviewController.OtherChoice.Target);
            player.SetHits(3);

            Assert.That(player.PlayFolder(WarpFolder + "/"), Is.EqualTo(3));
            Assert.That(player.IsFolder, Is.True);
            Assert.That(player.Key, Is.EqualTo(WarpFolder));
            Assert.That(player.HasEffect, Is.True);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(3));
            foreach (var h in player.Handles)
            {
                var inst = stage.Runtime.InstanceOf(h);
                Assert.That(inst.AnchorEnd.EntityId, Is.EqualTo(EffectPreviewStage.CasterId));
                Assert.That(inst.OtherEnd.EntityId, Is.EqualTo(EffectPreviewStage.TargetId));
                Assert.That(inst.Hits, Is.EqualTo(3));
                Assert.That(inst.Length, Is.LessThanOrEqualTo(player.Length), "the clock is the longest instance");
            }

            Assert.That(player.Play(SparkleKey), Is.True);
            Assert.That(player.IsFolder, Is.False);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(1), "the folder is stopped");
        }

        [Test]
        public void ChosenAnchor_GoesToTheContext_FR13()
        {
            Assert.That(player.Play(SparkleKey), Is.True);
            var inst = stage.Runtime.InstanceOf(player.Handle);
            Assert.That(inst.AnchorEnd.EntityId, Is.EqualTo(EffectPreviewStage.TargetId), "default anchor");
            Assert.That(inst.OtherEnd.EntityId, Is.EqualTo(EffectPreviewStage.CasterId), "default other end");
            Assert.That(inst.Hits, Is.EqualTo(1));

            player.SetAnchor(EffectPreviewController.AnchorChoice.Caster);   // repete o toque
            inst = stage.Runtime.InstanceOf(player.Handle);
            Assert.That(inst.AnchorEnd.Kind, Is.EqualTo(EffectEndKind.Entity));
            Assert.That(inst.AnchorEnd.EntityId, Is.EqualTo(EffectPreviewStage.CasterId));

            var feet = new Vector3(1f, 0f, 0.5f);
            stage.MoveEntity(EffectPreviewStage.TargetId, feet);
            player.SetAnchor(EffectPreviewController.AnchorChoice.CellUnderTarget);
            player.SetOther(EffectPreviewController.OtherChoice.None);
            player.SetHits(99);
            inst = stage.Runtime.InstanceOf(player.Handle);
            Assert.That(inst.AnchorEnd.Kind, Is.EqualTo(EffectEndKind.Point), "a fixed point, it does not follow");
            Assert.That(inst.AnchorEnd.Point, Is.EqualTo(feet));
            Assert.That(inst.OtherEnd.Point, Is.EqualTo(feet), "no other end: the anchor");
            Assert.That(inst.Hits, Is.EqualTo(EffectPreviewController.MaxHits));
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void TargetWalks_MovesTheTargetUntilPausedOrOff_FR11()
        {
            Assert.That(player.Play(SparkleKey), Is.True);
            player.SetTargetWalks(true);
            player.Tick(0.5f);
            Assert.That(stage.TryGetPosition(EffectPreviewStage.TargetId, out var walked), Is.True);
            Assert.That(walked.magnitude, Is.GreaterThan(0.1f));
            Assert.That(stage.Runtime.InstanceOf(player.Handle).Position, Is.EqualTo(walked), "the anchor follows");

            player.Pause();
            player.Tick(0.5f);
            stage.TryGetPosition(EffectPreviewStage.TargetId, out var paused);
            Assert.That(paused, Is.EqualTo(walked));

            player.SetTargetWalks(false);
            stage.TryGetPosition(EffectPreviewStage.TargetId, out var back);
            Assert.That(back, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void UnknownKeyPlaysNothing_FR11()
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unknown path"));
            Assert.That(player.Play("texture/effect/no_such_effect.str"), Is.False);
            Assert.That(player.HasEffect, Is.False);
            Assert.That(stage.Runtime.ActiveCount, Is.EqualTo(0));
            player.Step(1);
            player.Tick(0.1f);
        }
    }
}
