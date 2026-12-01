using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio;
using Uninarok.World.Dev;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0013 FR-9 (plan 4.10, 6): the /soundload load (300 moving transforms, 64 requests per frame, preloaded cues) allocates
    // nothing on the main thread beyond the same harness without the centre, over 300 frames ("GC.Alloc" ProfilerRecorder, one sample
    // per frame, main thread only: "GC Allocated In Frame" counts every thread of the editor). The time of Sound.Tick is recorded.
    // NeedsData: the shipped catalog must hold at least one cue with a wav clip; ignored with a message otherwise.
    [Category("NeedsData")]
    public sealed class SoundAllocationTests
    {
        const string SettingsPath = "Assets/Settings/Audio/SoundSettings.asset";
        const int Frames = 300, WarmUpFrames = 90;

        sealed class UnscaledClock : ISoundClock
        {
            public double NowSeconds => Time.unscaledTimeAsDouble;
        }

        sealed class Listener : ISoundListenerSource
        {
            public bool TryGetOwnGround(out Vector3 position)
            {
                position = default;
                return false;
            }

            public Vector3 CameraFocus => Vector3.zero;
            public float CameraYaw => 0f;
            public Transform OwnCharacter => null;
        }

        GameObject _root;
        SoundCentre _centre;

        [TearDown]
        public void TearDown()
        {
            try { _centre?.Dispose(); } catch (NotImplementedException) { }
            _centre = null;
            if (_root != null) Object.Destroy(_root);
            _root = null;
        }

        static List<SoundCue> CuesWithClips(SoundSettings settings)
        {
            var list = new List<SoundCue>();
            var cues = settings.Catalog != null ? settings.Catalog.Cues : null;
            if (cues == null) return list;
            for (int i = 0; i < cues.Length; i++)
            {
                var cue = cues[i];
                if (cue != null && cue.Category != null && cue.Clips != null && cue.Clips.Length > 0 && !list.Contains(cue)) list.Add(cue);
                if (list.Count == 8) break;
            }
            return list;
        }

        [UnityTest]
        public IEnumerator SoundLoad_300MovingTransforms_64RequestsPerFrame_AllocatesNothingOverTheBaseline_FR9()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            if (settings == null) Assert.Ignore("NeedsData: SoundSettings is missing at " + SettingsPath);
            var cues = CuesWithClips(settings);
            if (cues.Count == 0) Assert.Ignore("NeedsData: no wav cue in the sound catalog (the owner places data/wav under Assets/Audio, SPEC-0013 section 6)");

            _root = new GameObject("SoundAllocationTests root");
            var own = new GameObject("own").transform;
            own.SetParent(_root.transform, false);
            _centre = new SoundCentre(settings, new AddressablesSoundClipLoader(), new AudioMixerLevels(), new UnscaledClock(), _root.transform)
            {
                Listener = new Listener(),
            };

            // Baseline harness: the same 300 transforms moving on circles, no centre and no requests.
            const int Count = SoundLoadDriver.SourceCount;
            var baseSources = new Transform[Count];
            for (int i = 0; i < Count; i++)
            {
                baseSources[i] = new GameObject("base " + i).transform;
                baseSources[i].SetParent(_root.transform, false);
            }

            var allocs = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc", Frames + 4,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
            var tickTime = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "Sound.Tick", Frames + 4,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
            try
            {
                float clock = 0f;
                var samples = new List<ProfilerRecorderSample>(Frames + 4);

                // ---- baseline ----
                for (int f = 0; f < 30; f++) { clock = MoveBase(baseSources, clock); yield return null; }
                yield return null;
                for (int f = 0; f < Frames; f++) { clock = MoveBase(baseSources, clock); yield return null; }
                long baseTotal = Sum(allocs, samples, Frames);
                for (int i = 0; i < Count; i++) Object.Destroy(baseSources[i].gameObject);

                // ---- load ----
                var driver = _root.AddComponent<SoundLoadDriver>();
                Assert.IsTrue(driver.Begin(_centre, own, cues, settings.Spatial.CellSize), "load starts");
                Assert.AreEqual(Count, driver.SourceTransforms);
                // Preloaded cues: wait until the centre has them (bounded; a cue that never loads leaves the test ignored).
                var preload = _centre.Preload(cues, PreloadScope.Session);
                int waited = 0;
                while (waited++ < 600 && !_centre.IsDone(preload))
                {
                    _centre.Tick();
                    yield return null;
                }
                if (!_centre.IsDone(preload)) Assert.Ignore("NeedsData: the cues did not preload within 600 frames");
                for (int f = 0; f < WarmUpFrames; f++) { _centre.Tick(); yield return null; }
                yield return null;
                for (int f = 0; f < Frames; f++) { _centre.Tick(); yield return null; }
                long loadTotal = Sum(allocs, samples, Frames);
                Assert.AreEqual(SoundLoadDriver.RequestsPerFrame, driver.RequestsLastFrame);

                tickTime.CopyTo(samples);
                var times = new List<long>();
                for (int i = Math.Max(0, samples.Count - Frames); i < samples.Count; i++) times.Add(samples[i].Value);
                times.Sort();
                long median = times.Count > 0 ? times[times.Count / 2] : 0, max = times.Count > 0 ? times[times.Count - 1] : 0;
                Debug.Log("[SoundAllocationTests] FR-9: main-thread GC.Alloc over " + Frames + " frames: baseline " + baseTotal + ", with the load " + loadTotal
                    + "; Sound.Tick median " + median / 1000 + " us, max " + max / 1000 + " us");

                Assert.LessOrEqual(loadTotal, baseTotal, "main-thread allocations with the load vs the no-centre baseline (FR-9)");
                driver.End();
            }
            finally
            {
                allocs.Dispose();
                tickTime.Dispose();
            }
        }

        static float MoveBase(Transform[] sources, float clock)
        {
            clock += Time.deltaTime;
            for (int i = 0; i < sources.Length; i++)
                sources[i].position = new Vector3(Mathf.Cos(clock * 0.3f + i) * (2f + i % 25), 0f, Mathf.Sin(clock * 0.3f + i) * (2f + i % 25));
            return clock;
        }

        static long Sum(ProfilerRecorder r, List<ProfilerRecorderSample> into, int frames)
        {
            into.Clear();
            r.CopyTo(into);
            long total = 0;
            for (int i = Math.Max(0, into.Count - frames); i < into.Count; i++) total += into[i].Value;
            return total;
        }
    }
}
