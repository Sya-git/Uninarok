using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Uninarok.Audio.Tests.MusicPlayerKit;

namespace Uninarok.Audio.Tests
{
    // T2.1: faixa por mapa, carga sob demanda e fades (SPEC-0016 FR-1, FR-2, FR-3).
    public class MusicPlayerTests
    {
        const float Tolerance = 0.03f;

        MusicPlayerKit _kit;

        [SetUp]
        public void SetUp() => _kit = new MusicPlayerKit();

        [TearDown]
        public void TearDown() => _kit.Dispose();

        [Test]
        public void Start_LoadsNothing()
        {
            _kit.Start();
            _kit.Run(1f);

            Assert.AreEqual(0, _kit.Loader.TotalLoads);
            _kit.AssertEmpty();
        }

        [Test]
        public void EnterMap_PlaysTheMapTrackInLoop()
        {
            _kit.Start();

            _kit.Settle("prontera");

            _kit.AssertPlaying(Prontera);
            Assert.IsTrue(_kit.Source.loop);
            Assert.AreEqual(0, _kit.Source.priority);
            Assert.AreSame(_kit.Category.Output, _kit.Source.outputAudioMixerGroup);
            Assert.AreEqual(0.8f, _kit.SourceVolume, 1e-4f);
            Assert.AreEqual(1, _kit.Loader.HeldCount);
        }

        [Test]
        public void EnterMap_MapWithoutTrack_WarnsAndStaysSilent()
        {
            _kit.Start();
            _kit.Settle("prontera");

            LogAssert.Expect(LogType.Warning, new Regex("geffen"));
            _kit.Settle("geffen");

            _kit.AssertEmpty();
            Assert.AreEqual(0, _kit.Loader.HeldCount);
        }

        [Test]
        public void Warp_FadesOutSwapsAndFadesIn()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            player.LeaveMap();
            _kit.Run(0.5f);
            Assert.AreEqual(0.4f, _kit.SourceVolume, Tolerance);
            _kit.Run(1f);
            Assert.AreEqual(0f, _kit.SourceVolume);
            _kit.AssertPlaying(Prontera);   // muda durante o carregamento, sem trocar

            player.EnterMap("prt_fild08");
            _kit.Frame(Step);
            _kit.AssertPlaying(Field);
            Assert.AreEqual(0f, _kit.SourceVolume);
            _kit.Run(0.5f);
            Assert.AreEqual(0.25f, _kit.SourceVolume, Tolerance);
            _kit.Run(1f);
            Assert.AreEqual(0.5f, _kit.SourceVolume, 1e-4f);
            Assert.AreEqual(1, _kit.Loader.ReleaseCount(_kit.Reference(Prontera)));
            Assert.AreEqual(1, _kit.Loader.HeldCount);
        }

        [Test]
        public void Warp_BeforeTheFadeEnds_NeverSwapsAboveZero()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            player.LeaveMap();
            _kit.Run(0.3f);
            player.EnterMap("prt_fild08");

            while (_kit.Source.clip == _kit.Loader.Clip(_kit.Reference(Prontera)))
            {
                float before = _kit.SourceVolume;
                _kit.Frame(Step);
                Assert.LessOrEqual(_kit.SourceVolume, before);
            }
            Assert.AreEqual(0f, _kit.SourceVolume);
        }

        [Test]
        public void Warp_SlowLoad_KeepsTheOldTrackMutedUntilReady()
        {
            _kit.Start();
            _kit.Settle("prontera");
            _kit.Loader.SetDelay(_kit.Reference(Field), 3);

            _kit.Player.EnterMap("prt_fild08");
            _kit.Run(2f);

            _kit.AssertPlaying(Prontera);
            Assert.AreEqual(0f, _kit.SourceVolume);
            _kit.Run(2.5f);
            _kit.AssertPlaying(Field);
            Assert.AreEqual(0.5f, _kit.SourceVolume, 1e-4f);
        }

        [TestCase(0.5f, 0.25f)]
        [TestCase(2f, 1f)]
        public void FadeSeconds_SetsTheDuration(float fadeSeconds, float half)
        {
            var player = _kit.Start(fadeSeconds);
            player.EnterMap("prontera");
            _kit.Run(3f);

            player.LeaveMap();
            _kit.Run(half);

            Assert.AreEqual(0.4f, _kit.SourceVolume, Tolerance);
        }

        [Test]
        public void FadeSeconds_Zero_SwapsWithoutFade()
        {
            var player = _kit.Start(0f);
            player.EnterMap("prontera");
            _kit.Frame(Step);
            _kit.Frame(Step);

            Assert.AreEqual(0.8f, _kit.SourceVolume, 1e-4f);
            player.LeaveMap();
            _kit.Frame(Step);
            Assert.AreEqual(0f, _kit.SourceVolume);
        }

        [Test]
        public void LongFrame_DoesNotSkipTheFade()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            player.LeaveMap();
            _kit.Frame(5.0);

            Assert.AreEqual(0.72f, _kit.SourceVolume, 1e-4f);   // dt limitado a 0,1 s
        }

        [Test]
        public void Warp_SameTrack_ReachesZeroWithoutRestarting()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            int starts = player.StartCount;

            player.EnterMap("izlude");
            float lowest = _kit.SourceVolume;
            for (int i = 0; i < 52; i++)
            {
                _kit.Frame(Step);
                lowest = Mathf.Min(lowest, _kit.SourceVolume);
            }

            Assert.AreEqual(0f, lowest);
            Assert.AreEqual(0.8f, _kit.SourceVolume, 1e-4f);
            Assert.AreEqual(starts, player.StartCount);
            Assert.AreEqual(1, _kit.Loader.LoadCount(_kit.Reference(Prontera)));
            _kit.AssertPlaying(Prontera);
        }

        [Test]
        public void EnterMap_SameMap_DoesNotDip()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            player.EnterMap("PRONTERA");
            _kit.Frame(Step);

            Assert.AreEqual(0.8f, _kit.SourceVolume, 1e-4f);
        }

        [Test]
        public void CloseSession_FadesOutStopsAndReleases()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            player.CloseSession();
            _kit.Run(0.5f);
            Assert.AreEqual(0.4f, _kit.SourceVolume, Tolerance);
            _kit.Run(1f);

            _kit.AssertEmpty();
            Assert.AreEqual(0, _kit.Loader.HeldCount);
        }

        [Test]
        public void CloseSession_ThenSameMap_PlaysAgain()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            player.CloseSession();
            _kit.Run(1.5f);

            _kit.Settle("prontera");

            _kit.AssertPlaying(Prontera);
        }

        [Test]
        public void LoadNoLongerWanted_IsReleased()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            _kit.Loader.SetDelay(_kit.Reference(Field), 10);

            player.EnterMap("prt_fild08");
            player.EnterMap("izlude");
            _kit.Run(2.5f);

            Assert.AreEqual(1, _kit.Loader.ReleaseCount(_kit.Reference(Field)));
            Assert.AreEqual(1, _kit.Loader.HeldCount);
            _kit.AssertPlaying(Prontera);
        }

        [Test]
        public void FailedLoad_WarnsOnceAndStaysSilent()
        {
            _kit.Start();
            _kit.Settle("prontera");
            _kit.Loader.SetFails(_kit.Reference(Field));

            LogAssert.Expect(LogType.Warning, new Regex("12\\.mp3"));
            _kit.Settle("prt_fild08");

            _kit.AssertEmpty();
            Assert.AreEqual(0, _kit.Loader.HeldCount);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Dispose_ReleasesEveryLoadAndDestroysTheSource()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");
            _kit.Loader.SetDelay(_kit.Reference(Field), 10);
            player.EnterMap("prt_fild08");
            var source = _kit.Source;

            player.Dispose();

            Assert.AreEqual(0, _kit.Loader.HeldCount);
            Assert.IsTrue(source == null);
        }
    }
}
