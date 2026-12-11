using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-4, FR-5, FR-7, FR-12, plan 4.6 boot.
    public sealed class SoundBootTests
    {
        [TearDown]
        public void TearDown() => SoundSystem.Shutdown();

        [Test]
        public void MissingSettings_GiveAnEmptyCentre_WithOneWarningAndNoError()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Audio\] no SoundSettings"));

            SoundSystem.Boot(null);

            Assert.IsNull(SoundSystem.Game);
            Assert.IsNotNull(SoundSystem.Centre);
            Assert.IsFalse(SoundSystem.Centre.TryResolve("poring_attack.wav", out var cue));
            Assert.IsNull(cue);
            SoundSystem.Centre.PlayUi(null);
            Assert.IsFalse(SoundSystem.Centre.StartUi(null, true).IsValid);
            Assert.IsTrue(SoundSystem.Centre.IsDone(SoundSystem.Centre.Preload(new SoundCue[0])));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void CentreIsNeverNull_BeforeBoot()
        {
            SoundSystem.Shutdown();
            Assert.IsNotNull(SoundSystem.Centre);
            Assert.IsFalse(SoundSystem.Centre.TryResolve("x.wav", out _));
        }

        [Test]
        public void EmptySoundSystem_HasANonNullMusic_FR2()
        {
            SoundSystem.Shutdown();

            Assert.IsNotNull(SoundSystem.Music);
            Assert.IsNull(SoundSystem.Music.CurrentTrack);
            Assert.IsFalse(SoundSystem.Music.PlayTrack("1"));
            SoundSystem.Music.EnterMap("prontera");
            SoundSystem.Music.CloseSession();
        }

        [Test]
        public void Boot_WithoutMusicWiring_WarnsAndKeepsTheOtherSounds()
        {
            using (var kit = new SoundCentreKit())
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Audio\].*music is off"));

                SoundSystem.Boot(kit.Settings);

                Assert.IsNotNull(SoundSystem.Game);
                Assert.IsNotNull(SoundSystem.Music);
                Assert.IsNotInstanceOf<MusicPlayer>(SoundSystem.Music);
            }
        }

        [Test]
        public void Boot_WithMusicWiring_BuildsThePlayer_TickedByTheDriver_AndShutdownDropsIt_FR2()
        {
            using (var kit = new MusicPlayerKit())
            {
                var settings = kit.Sound.Settings;
                settings.MusicTable = kit.Table;
                settings.MusicCategory = kit.Category;

                SoundSystem.Boot(settings);

                var music = SoundSystem.Music as MusicPlayer;
                Assert.IsNotNull(music);
                Assert.AreSame(music, Object.FindAnyObjectByType<SoundCentreDriver>().Music);

                SoundSystem.Shutdown();

                Assert.IsNotNull(SoundSystem.Music);
                Assert.AreNotSame(music, SoundSystem.Music);
            }
        }

        [Test]
        public void EmptySoundSystem_HasANonNullAmbient_FR8()
        {
            SoundSystem.Shutdown();

            Assert.IsNotNull(SoundSystem.Ambient);
            SoundSystem.Ambient.Begin(new AmbientSource[0]);
            SoundSystem.Ambient.End();
        }

        [Test]
        public void Boot_WithAmbientWiring_BuildsThePlayer_TickedByTheDriver_AndShutdownDropsIt_FR8()
        {
            using (var kit = new MusicPlayerKit())
            {
                var settings = kit.Sound.Settings;
                settings.AmbientCategory = kit.Category;
                settings.SourceAmbient = settings.Source3D;

                SoundSystem.Boot(settings);

                var ambient = SoundSystem.Ambient as AmbientPlayer;
                Assert.IsNotNull(ambient);
                Assert.AreSame(ambient, Object.FindAnyObjectByType<SoundCentreDriver>().Ambient);

                SoundSystem.Shutdown();

                Assert.IsNotNull(SoundSystem.Ambient);
                Assert.AreNotSame(ambient, SoundSystem.Ambient);
            }
        }

        [Test]
        public void Boot_WithSettings_BuildsRootListenerAndDriver()
        {
            using (var kit = new SoundCentreKit())
            {
                SoundSystem.Boot(kit.Settings);

                Assert.IsNotNull(SoundSystem.Game);
                Assert.AreSame(SoundSystem.Game, SoundSystem.Centre);
                var driver = Object.FindFirstObjectByType<SoundCentreDriver>();
                Assert.IsNotNull(driver);
                Assert.AreEqual(SoundSystem.RootName, driver.gameObject.name);
                Assert.AreEqual(1, driver.GetComponentsInChildren<AudioListener>().Length);
                var order = (DefaultExecutionOrder)System.Attribute.GetCustomAttribute(typeof(SoundCentreDriver), typeof(DefaultExecutionOrder));
                Assert.AreEqual(960, order.order);
            }
        }

        [Test]
        public void ListenerFollowsTheSource_AndSitsAtTheOriginWithout()
        {
            using (var kit = new SoundCentreKit())
            {
                SoundSystem.Boot(kit.Settings);
                var driver = Object.FindFirstObjectByType<SoundCentreDriver>();
                var tr = driver.ListenerTransform;

                driver.PoseListener();
                Assert.AreEqual(Vector3.zero, tr.position);
                Assert.AreEqual(0f, tr.eulerAngles.y, 0.01f);

                kit.Listener.Focus = new Vector3(3f, 7f, 4f);
                kit.Listener.Yaw = 90f;
                SoundSystem.Game.Listener = kit.Listener;
                driver.PoseListener();
                Assert.AreEqual(new Vector3(3f, 0f, 4f), tr.position);
                Assert.AreEqual(90f, tr.eulerAngles.y, 0.01f);
            }
        }
    }
}
