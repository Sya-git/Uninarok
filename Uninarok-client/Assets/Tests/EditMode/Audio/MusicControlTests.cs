using NUnit.Framework;
using static Uninarok.Audio.Tests.MusicPlayerKit;

namespace Uninarok.Audio.Tests
{
    // T2.1: controles de play e stop e silêncio sem foco (SPEC-0016 FR-4, FR-6).
    public class MusicControlTests
    {
        MusicPlayerKit _kit;

        [SetUp]
        public void SetUp() => _kit = new MusicPlayerKit();

        [TearDown]
        public void TearDown() => _kit.Dispose();

        [Test]
        public void PlayTrack_OutsideAMap_Plays()
        {
            var player = _kit.Start();

            Assert.IsTrue(player.PlayTrack("1"));
            _kit.Run(2f);

            _kit.AssertPlaying(Extra);
            Assert.AreEqual(1f, _kit.SourceVolume, 1e-4f);
        }

        [Test]
        public void PlayTrack_OutsideAMap_SurvivesCloseSession()
        {
            var player = _kit.Start();
            player.PlayTrack("01.mp3");
            _kit.Run(2f);

            player.CloseSession();
            _kit.Run(2f);

            _kit.AssertPlaying(Extra);
        }

        [Test]
        public void PlayTrack_Unknown_ReturnsFalseAndKeepsTheCurrent()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            Assert.IsFalse(player.PlayTrack("999"));
            _kit.Run(1f);

            _kit.AssertPlaying(Prontera);
            Assert.AreEqual(0.8f, _kit.SourceVolume, 1e-4f);
        }

        [Test]
        public void Stop_IsImmediate()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            player.Stop();

            _kit.AssertEmpty();
            Assert.AreEqual(0, _kit.Loader.HeldCount);
        }

        [Test]
        public void Stop_SurvivesAWarp()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            player.Stop();
            int loads = _kit.Loader.TotalLoads;

            player.LeaveMap();
            _kit.Run(1f);
            _kit.Settle("prt_fild08");

            _kit.AssertEmpty();
            Assert.AreEqual(loads, _kit.Loader.TotalLoads);
        }

        [Test]
        public void Play_AfterStop_StartsTheCurrentMapTrack()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            player.Stop();
            _kit.Settle("prt_fild08");
            int starts = player.StartCount;

            player.Play();
            _kit.Run(2f);

            _kit.AssertPlaying(Field);
            Assert.AreEqual(starts + 1, player.StartCount);
            Assert.AreEqual(0.5f, _kit.SourceVolume, 1e-4f);
        }

        [Test]
        public void Play_WhilePlaying_RestartsWithoutReloading()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            int starts = player.StartCount;

            player.Play();
            _kit.Run(2f);

            _kit.AssertPlaying(Prontera);
            Assert.AreEqual(starts + 1, player.StartCount);
            Assert.AreEqual(1, _kit.Loader.LoadCount(_kit.Reference(Prontera)));
            Assert.AreEqual(1, _kit.Loader.HeldCount);
        }

        [Test]
        public void Play_AfterAnotherTrack_ReturnsToTheMapTrack()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            player.PlayTrack("12");
            _kit.Run(2.5f);

            player.Play();
            _kit.Run(2f);

            _kit.AssertPlaying(Prontera);
            Assert.AreEqual(1, _kit.Loader.HeldCount);
        }

        [Test]
        public void Play_OutsideAMap_LoadsNothing()
        {
            var player = _kit.Start();

            player.Play();
            _kit.Run(1f);

            Assert.AreEqual(0, _kit.Loader.TotalLoads);
            _kit.AssertEmpty();
        }

        [Test]
        public void Unfocused_WithOptionOn_MutesWithoutStopping()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            int starts = player.StartCount;
            player.MuteWhenUnfocused = true;

            _kit.Focused = false;
            _kit.Run(1f);
            Assert.AreEqual(0f, _kit.SourceVolume);
            _kit.AssertPlaying(Prontera);

            _kit.Focused = true;
            _kit.Frame(Step);
            Assert.AreEqual(0.8f, _kit.SourceVolume, 1e-4f);
            Assert.AreEqual(starts, player.StartCount);
        }

        [Test]
        public void Unfocused_ByDefault_StaysAudible()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            _kit.Focused = false;
            _kit.Run(1f);

            Assert.IsFalse(player.MuteWhenUnfocused);
            Assert.AreEqual(0.8f, _kit.SourceVolume, 1e-4f);
        }
    }
}
