using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T17.8 (FR-23): o Volume da noite só existe com noite, o peso sobe e desce em NightFadeSeconds e a troca de mapa zera.
    public class MapNightTests
    {
        VolumeProfile _profile;
        MapNight _night;

        [SetUp]
        public void SetUp()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _night = new MapNight(_profile);
        }

        [TearDown]
        public void TearDown()
        {
            _night.Reset();
            Object.DestroyImmediate(_profile);
        }

        [Test]
        public void NoVolume_WhileThereIsNoNight()
        {
            Assert.IsFalse(_night.HasVolume);
            _night.Tick(1f);
            Assert.IsFalse(_night.HasVolume);
            Assert.AreEqual(0f, _night.Weight);
        }

        [Test]
        public void NightOn_CreatesGlobalVolume_AndFadesInOverNightFadeSeconds()
        {
            _night.SetNight(true);
            Assert.IsTrue(_night.HasVolume);
            Assert.AreEqual(0f, _night.Weight);
            _night.Tick(MapNight.NightFadeSeconds * 0.5f);
            Assert.AreEqual(0.5f, _night.Weight, 1e-4f);
            _night.Tick(MapNight.NightFadeSeconds);
            Assert.AreEqual(1f, _night.Weight);
        }

        [Test]
        public void NightOff_FadesBackToZero_ThenDestroysVolume()
        {
            _night.SetNight(true);
            _night.Tick(MapNight.NightFadeSeconds * 2f);
            _night.SetNight(false);
            _night.Tick(MapNight.NightFadeSeconds * 0.5f);
            Assert.IsTrue(_night.HasVolume);
            Assert.AreEqual(0.5f, _night.Weight, 1e-4f);
            _night.Tick(MapNight.NightFadeSeconds);
            Assert.IsFalse(_night.HasVolume);
            Assert.AreEqual(0f, _night.Weight);
        }

        [Test]
        public void Reset_ClearsNightWithoutFade()
        {
            _night.SetNight(true);
            _night.Tick(MapNight.NightFadeSeconds);
            _night.Reset();
            Assert.IsFalse(_night.Night);
            Assert.IsFalse(_night.HasVolume);
            Assert.AreEqual(0f, _night.Weight);
        }
    }
}
