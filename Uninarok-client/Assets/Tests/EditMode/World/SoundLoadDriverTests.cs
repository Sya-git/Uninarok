using NUnit.Framework;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.World.Dev;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0013 FR-9 (PLAN-0013 4.10): the synthetic load of /soundload, over the fake centre.
    public class SoundLoadDriverTests
    {
        GameObject _host;
        GameObject _ownGo;
        SoundLoadDriver _driver;
        FakeSoundCentre _fake;
        SoundCue _a, _b;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("host");
            _driver = _host.AddComponent<SoundLoadDriver>();
            _ownGo = new GameObject("own");
            _fake = new FakeSoundCentre();
            _a = ScriptableObject.CreateInstance<SoundCue>();
            _b = ScriptableObject.CreateInstance<SoundCue>();
        }

        [TearDown]
        public void TearDown()
        {
            _driver.End();
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_ownGo);
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
        }

        static int TransformCount() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

        [Test]
        public void On_PreloadsTheCues_AndCreates300Transforms_Off_RemovesThemAndReleases()
        {
            int before = TransformCount();
            Assert.IsTrue(_driver.Begin(_fake, _ownGo.transform, new[] { _a, _b }, 0.5f));
            Assert.IsTrue(_driver.Active);
            Assert.AreEqual(SoundLoadDriver.SourceCount, _driver.SourceTransforms);
            Assert.AreEqual(before + SoundLoadDriver.SourceCount + 1, TransformCount());   // the sources and their root
            Assert.AreEqual(SoundCallKind.Preload, _fake.Calls[0].Kind);

            Assert.IsTrue(_driver.End());
            Assert.IsFalse(_driver.Active);
            Assert.AreEqual(before, TransformCount(), "no leftover transform");
            Assert.AreEqual(SoundCallKind.Release, _fake.Calls[_fake.Calls.Count - 1].Kind);
            Assert.IsFalse(_driver.End(), "off twice does nothing");
        }

        [Test]
        public void Tick_Sends64RequestsPerFrame_MixingPlayAtAndPlayOn()
        {
            _driver.Begin(_fake, _ownGo.transform, new[] { _a, _b }, 0.5f);
            _fake.Clear();
            _driver.Tick(0.016f);
            Assert.AreEqual(SoundLoadDriver.RequestsPerFrame, _fake.Calls.Count);
            Assert.AreEqual(SoundLoadDriver.RequestsPerFrame, _driver.RequestsLastFrame);
            int at = 0, on = 0;
            for (int i = 0; i < _fake.Calls.Count; i++)
            {
                if (_fake.Calls[i].Kind == SoundCallKind.PlayAt) at++;
                else if (_fake.Calls[i].Kind == SoundCallKind.PlayOn) on++;
            }
            Assert.AreEqual(32, at);
            Assert.AreEqual(32, on);
        }

        [Test]
        public void Tick_MovesTheTransformsAroundTheOwnCharacter()
        {
            _ownGo.transform.position = new Vector3(10f, 0f, 20f);
            _driver.Begin(_fake, _ownGo.transform, new[] { _a }, 0.5f);
            _fake.Clear();
            _driver.Tick(1f);
            var first = _fake.Calls[1].Unit;   // request 1 is PlayOn of source 1
            float distance = Vector2.Distance(new Vector2(first.position.x, first.position.z), new Vector2(10f, 20f));
            Assert.AreEqual((2f + 1) * 0.5f, distance, 0.001f);
            var before = first.position;
            _driver.Tick(1f);
            Assert.AreNotEqual(before, first.position);
        }

        [Test]
        public void Begin_RefusesWithNoCues_OrWhenAlreadyOn()
        {
            Assert.IsFalse(_driver.Begin(_fake, _ownGo.transform, new SoundCue[0], 0.5f));
            Assert.IsFalse(_driver.Active);
            Assert.IsTrue(_driver.Begin(_fake, _ownGo.transform, new[] { _a }, 0.5f));
            Assert.IsFalse(_driver.Begin(_fake, _ownGo.transform, new[] { _a }, 0.5f));
        }

        [Test]
        public void OwnCharacterGone_StopsTheLoad()
        {
            _driver.Begin(_fake, _ownGo.transform, new[] { _a }, 0.5f);
            Object.DestroyImmediate(_ownGo);
            _driver.Tick(0.016f);
            Assert.IsFalse(_driver.Active);
            Assert.AreEqual(0, _driver.RequestsLastFrame);
        }

        [Test]
        public void SoundDebugView_ShowsTheRequestsPerFrame_OnlyWhileLoading()
        {
            var b = new System.Text.StringBuilder();
            SoundDebugView.Write(b, new System.Collections.Generic.List<SoundDebugInfo>(), new SoundDebugState(), new SoundCounters(), 64);
            StringAssert.Contains("64 requests per frame", b.ToString());
            b.Clear();
            SoundDebugView.Write(b, new System.Collections.Generic.List<SoundDebugInfo>(), new SoundDebugState(), new SoundCounters());
            StringAssert.DoesNotContain("requests per frame", b.ToString());
        }
    }
}
