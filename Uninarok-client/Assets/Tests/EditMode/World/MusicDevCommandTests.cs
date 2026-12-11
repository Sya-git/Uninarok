using NUnit.Framework;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.World.Dev;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0016 FR-9 (plano 4.6): mensagens e efeitos de /music, sobre o player falso.
    public class MusicDevCommandTests
    {
        FakeMusicPlayer _music;
        MusicTable _table;
        MusicDevCommands _commands;

        [SetUp]
        public void SetUp()
        {
            _music = new FakeMusicPlayer { CurrentTrack = "12.mp3" };
            _table = ScriptableObject.CreateInstance<MusicTable>();
            _table.Tracks = new[] { new MusicTrack { File = "01.mp3" }, new MusicTrack { File = "210.mp3" } };
            _commands = new MusicDevCommands(_music, _table);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_table);

        [TestCase("210", "210.mp3")]
        [TestCase("210.MP3", "210.mp3")]
        [TestCase("1", "01.mp3")]
        public void NameOrNumberPlaysAndNamesTheTableFile(string arg, string file)
        {
            Assert.AreEqual("playing " + file, _commands.Run(arg));
            CollectionAssert.AreEqual(new[] { "PlayTrack " + arg }, _music.Calls);
        }

        [Test]
        public void Stop_StopsTheMusic()
        {
            Assert.AreEqual("music stopped", _commands.Run("STOP"));
            CollectionAssert.AreEqual(new[] { "Stop" }, _music.Calls);
        }

        [Test]
        public void UnknownTrack_NothingIsAsked()
        {
            Assert.AreEqual("unknown track: x", _commands.Run("x"));
            Assert.AreEqual(0, _music.Calls.Count);
        }

        [Test]
        public void NoArgument_ShowsUsage_NoTable_SaysOff()
        {
            StringAssert.StartsWith("usage", _commands.Run(" "));
            var off = new MusicDevCommands(_music, null);
            StringAssert.StartsWith("music is off", off.Run("210"));
            StringAssert.StartsWith("music is off", off.Run("stop"));
            Assert.AreEqual(0, _music.Calls.Count);
        }
    }
}
