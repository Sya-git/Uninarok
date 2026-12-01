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
