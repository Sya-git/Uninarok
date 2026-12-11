using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // T1.2: buscas da MusicTable (SPEC-0016 FR-1, FR-9).
    public class MusicTableTests
    {
        MusicTable _table;

        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<MusicTable>();
            _table.Tracks = new[]
            {
                new MusicTrack { File = "01.mp3", Volume = 1f },
                new MusicTrack { File = "12.mp3", Volume = 1f },
                new MusicTrack { File = "210.mp3", Volume = 1f },
                new MusicTrack { File = "Theme.mp3", Volume = 1f }
            };
            _table.Maps = new[] { "prontera", "prt_fild08" };
            _table.MapTracks = new[] { 2, 1 };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_table);
        }

        [TestCase("prontera", 2)]
        [TestCase("prt_fild08", 1)]
        [TestCase("PRONTERA", 2)]
        public void TryForMap_KnownMap_ReturnsItsTrack(string map, int expected)
        {
            Assert.IsTrue(_table.TryForMap(map, out int track));
            Assert.AreEqual(expected, track);
        }

        [TestCase("geffen")]
        [TestCase("")]
        [TestCase(null)]
        public void TryForMap_UnknownMap_ReturnsFalse(string map)
        {
            Assert.IsFalse(_table.TryForMap(map, out _));
        }

        [Test]
        public void TryForMap_IndexOutsideTracks_ReturnsFalse()
        {
            _table.MapTracks = new[] { 9, -1 };

            Assert.IsFalse(_table.TryForMap("prontera", out _));
            Assert.IsFalse(_table.TryForMap("prt_fild08", out _));
        }

        [TestCase("210.mp3", 2)]
        [TestCase("210", 2)]
        [TestCase("1", 0)]
        [TestCase("01", 0)]
        [TestCase("1.mp3", 0)]
        [TestCase("12", 1)]
        [TestCase("210.MP3", 2)]
        [TestCase("theme", 3)]
        [TestCase("THEME.MP3", 3)]
        public void TryResolve_NameOrNumber_ReturnsTheTrack(string nameOrNumber, int expected)
        {
            Assert.IsTrue(_table.TryResolve(nameOrNumber, out int track));
            Assert.AreEqual(expected, track);
        }

        [TestCase("2")]
        [TestCase("21")]
        [TestCase("+1")]
        [TestCase("them")]
        [TestCase(".mp3")]
        [TestCase("")]
        [TestCase(null)]
        public void TryResolve_Unknown_ReturnsFalse(string nameOrNumber)
        {
            Assert.IsFalse(_table.TryResolve(nameOrNumber, out _));
        }

        [Test]
        public void Lookups_EmptyTable_ReturnFalse()
        {
            var empty = ScriptableObject.CreateInstance<MusicTable>();

            Assert.IsFalse(empty.TryForMap("prontera", out _));
            Assert.IsFalse(empty.TryResolve("1", out _));

            Object.DestroyImmediate(empty);
        }
    }
}
