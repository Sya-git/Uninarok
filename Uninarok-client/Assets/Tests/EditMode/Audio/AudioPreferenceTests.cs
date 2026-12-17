using System;
using System.Reflection;
using NUnit.Framework;
using static Uninarok.Audio.Tests.MusicPlayerKit;

namespace Uninarok.Audio.Tests
{
    // SPEC-0022 FR-19 (plano §4.9, §6): a música desligada. O ajuste antigo dos sons virou SoundSystem.SetChannel, testado em
    // AudioChannelsTests (SPEC-0024 T2.5). IMusicPlayer.Enabled é achado por nome, por reflexão.
    public sealed class AudioPreferenceTests
    {
        MusicPlayerKit _kit;

        [SetUp]
        public void SetUp() => _kit = new MusicPlayerKit();

        [TearDown]
        public void TearDown()
        {
            SoundSystem.Shutdown();
            _kit.Dispose();
        }

        static PropertyInfo EnabledProperty()
        {
            var property = typeof(IMusicPlayer).GetProperty("Enabled");
            Assert.IsNotNull(property, "IMusicPlayer sem Enabled");
            return property;
        }

        static bool Enabled(IMusicPlayer player) => (bool)EnabledProperty().GetValue(player);

        static void Enable(IMusicPlayer player, bool on) => EnabledProperty().SetValue(player, on);

        // ---- música (T7.2) ----

        [Test]
        public void Music_IsEnabledByDefault()
        {
            Assert.IsTrue(Enabled(_kit.Start()));
        }

        [Test]
        public void Disabled_StopsTheTrack_AndEnterMapLoadsNothing()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            Enable(player, false);
            _kit.Run(2f);
            _kit.AssertEmpty();
            int loads = _kit.Loader.TotalLoads;

            player.LeaveMap();
            _kit.Run(1f);
            _kit.Settle("prt_fild08");

            _kit.AssertEmpty();
            Assert.IsFalse(Enabled(player), "Enabled sobrevive a EnterMap");
            Assert.AreEqual(loads, _kit.Loader.TotalLoads);
            Assert.AreEqual(0, _kit.Loader.HeldCount);
        }

        // A música do login é pedida por PlayTrack, fora de mapa.
        [Test]
        public void Disabled_TheLoginTrack_DoesNotPlay()
        {
            var player = _kit.Start();
            Enable(player, false);

            player.PlayTrack("01.mp3");
            _kit.Run(2f);

            _kit.AssertEmpty();
        }

        [Test]
        public void EnabledAgain_PlaysTheNextMap()
        {
            var player = _kit.Start();
            Enable(player, false);
            _kit.Settle("prontera");

            Enable(player, true);
            player.LeaveMap();
            _kit.Settle("prt_fild08");

            _kit.AssertPlaying(Field);
        }
    }
}
