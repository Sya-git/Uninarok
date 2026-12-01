using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.Audio.PlayTests
{
    // SPEC-0013 FR-4, FR-11, plan 6. NeedsData: runs against the SoundCue assets generated from
    // owner-placed wavs; ignored with a message while there are none. The whole class is ignored
    // until T4.7 implements AddressablesSoundClipLoader.
    [Ignore("pending T4.7")]
    public sealed class AddressablesSoundClipLoaderPlayTests
    {
        const float TimeoutSeconds = 10f;

        AddressablesSoundClipLoader _loader;
        readonly List<SoundCue> _loaded = new List<SoundCue>();

        [SetUp]
        public void SetUp()
        {
            _loader = new AddressablesSoundClipLoader();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var cue in _loaded) _loader.Unload(cue);
            _loaded.Clear();
        }

        static List<SoundCue> AllCues()
        {
            var cues = new List<SoundCue>();
            foreach (var guid in AssetDatabase.FindAssets("t:SoundCue"))
            {
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(AssetDatabase.GUIDToAssetPath(guid));
                if (cue != null && cue.Clips != null && cue.Clips.Length > 0) cues.Add(cue);
            }
            return cues;
        }

        static SoundCue AnyCue()
        {
            var cues = AllCues();
            if (cues.Count == 0) Assert.Ignore("needs wavs: no SoundCue assets exist (owner places the wav tree)");
            return cues[0];
        }

        static SoundCue MultiClipCue()
        {
            foreach (var cue in AllCues())
                if (cue.Clips.Length > 1) return cue;
            return AnyCue();
        }

        // Two different cues that reference one wav (plan 6, shared wav case).
        static void SharedPair(out SoundCue a, out SoundCue b)
        {
            var owner = new Dictionary<string, SoundCue>();
            foreach (var cue in AllCues())
            {
                foreach (var clip in cue.Clips)
                {
                    var key = clip.RuntimeKey.ToString();
                    if (owner.TryGetValue(key, out var other) && other != cue)
                    {
                        a = other;
                        b = cue;
                        return;
                    }
                    owner[key] = cue;
                }
            }
            a = b = null;
            Assert.Ignore("needs wavs: no two cues share a wav");
        }

        void Load(SoundCue cue)
        {
            _loader.Load(cue);
            if (!_loaded.Contains(cue)) _loaded.Add(cue);
        }

        IEnumerator WaitFor(SoundCue cue, SoundLoadState wanted)
        {
            float end = Time.realtimeSinceStartup + TimeoutSeconds;
            while (_loader.State(cue) != wanted)
            {
                Assert.Less(Time.realtimeSinceStartup, end, "timeout waiting for " + wanted + " on " + cue.name);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator LoadingACue_LoadsNoAudioClip()   // FR-11
        {
            var cue = AnyCue();
            yield return null;
            int before = Resources.FindObjectsOfTypeAll<AudioClip>().Length;
            var again = AssetDatabase.LoadAssetAtPath<SoundCue>(AssetDatabase.GetAssetPath(cue));
            yield return null;
            Assert.AreEqual(before, Resources.FindObjectsOfTypeAll<AudioClip>().Length,
                "reading the cue asset must not load any of its clips");
            Assert.IsNotNull(again);
        }

        [UnityTest]
        public IEnumerator Load_IsReadyOnlyWhenEveryClipIsLoaded()   // FR-4
        {
            var cue = MultiClipCue();
            Load(cue);
            float end = Time.realtimeSinceStartup + TimeoutSeconds;
            while (_loader.State(cue) != SoundLoadState.Ready)
            {
                Assert.Less(Time.realtimeSinceStartup, end, "timeout");
                Assert.AreNotEqual(SoundLoadState.Failed, _loader.State(cue));
                yield return null;
            }
            for (int i = 0; i < cue.Clips.Length; i++)
            {
                var clip = _loader.Clip(cue, i);
                Assert.IsNotNull(clip, "clip " + i);
                Assert.AreEqual(AudioDataLoadState.Loaded, clip.loadState, "Ready needs every clip Loaded (clip " + i + ")");
            }
        }

        [UnityTest]
        public IEnumerator SecondLoad_OfAHeldCue_MakesNoNewHandle()   // FR-4
        {
            var cue = AnyCue();
            Load(cue);
            yield return WaitFor(cue, SoundLoadState.Ready);
            var clip = _loader.Clip(cue, 0);
            _loader.Load(cue);
            Assert.AreEqual(SoundLoadState.Ready, _loader.State(cue), "a held cue stays Ready, no reload");
            Assert.AreSame(clip, _loader.Clip(cue, 0));
        }

        [UnityTest]
        public IEnumerator Unload_ReportsUnloaded_AndStateThrowsNothing()   // FR-4
        {
            var cue = AnyCue();
            Load(cue);
            yield return WaitFor(cue, SoundLoadState.Ready);
            _loader.Unload(cue);
            SoundLoadState state = SoundLoadState.Ready;
            Assert.DoesNotThrow(() => state = _loader.State(cue));
            Assert.AreEqual(SoundLoadState.Unloaded, state);
            Assert.DoesNotThrow(() => _loader.Unload(cue), "a second Unload is harmless");
        }

        [UnityTest]
        public IEnumerator Load_AfterUnload_BecomesReadyAgain()   // FR-4
        {
            var cue = AnyCue();
            Load(cue);
            yield return WaitFor(cue, SoundLoadState.Ready);
            _loader.Unload(cue);
            Assert.AreEqual(SoundLoadState.Unloaded, _loader.State(cue));
            _loader.Load(cue);
            yield return WaitFor(cue, SoundLoadState.Ready);
            Assert.IsNotNull(_loader.Clip(cue, 0));
        }

        [UnityTest]
        public IEnumerator UnloadingOneCue_LeavesACueSharingItsWavReady()   // FR-4, FR-11
        {
            SharedPair(out var a, out var b);
            Load(a);
            Load(b);
            yield return WaitFor(a, SoundLoadState.Ready);
            yield return WaitFor(b, SoundLoadState.Ready);
            _loader.Unload(a);
            Assert.AreEqual(SoundLoadState.Unloaded, _loader.State(a));
            yield return null;
            Assert.AreEqual(SoundLoadState.Ready, _loader.State(b));
            Assert.IsNotNull(_loader.Clip(b, 0));
        }
    }
}
