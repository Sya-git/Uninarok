using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.Tests
{
    // SPEC-0016 FR-7, FR-8, plano 4.4, 6, D10.
    public sealed class AmbientPlayerTests
    {
        const float Step = 0.05f;

        SoundCentreKit _sound;
        SoundCategory _category;
        SoundCatalog _catalog;
        AudioSource _prefab;
        AmbientPlayer _player;
        SoundCue _water, _bird;

        [SetUp]
        public void SetUp()
        {
            _sound = new SoundCentreKit();

            _category = ScriptableObject.CreateInstance<SoundCategory>();
            _category.Id = "ambient";
            _category.Output = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Settings/Audio/Mixers/Ambient.mixer")
                .FindMatchingGroups("Master")[0];
            _category.VolumeParameter = "AmbientVolume";

            _water = _sound.Cue("water", baseVolume: 1f);
            _bird = _sound.Cue("bird", baseVolume: 0.5f);

            _catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _catalog.Keys = new[] { "water.wav", "bird.wav" };
            _catalog.Cues = new[] { _water, _bird };
            _catalog.Rebuild();
            _sound.Settings.Catalog = _catalog;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Settings/Audio/Prefabs/SoundSourceAmbient.prefab");
            _prefab = prefab.GetComponent<AudioSource>();
        }

        [TearDown]
        public void TearDown()
        {
            _player?.Dispose();
            _player = null;
            Object.DestroyImmediate(_category);
            Object.DestroyImmediate(_catalog);
            _sound.Dispose();
        }

        AmbientPlayer Start(float startDelayMax = 0f)
        {
            var centre = _sound.Start();
            _player = new AmbientPlayer(_category, _prefab, centre, _sound.Clock, _sound.RootObject.transform,
                new System.Random(1), startDelayMax);
            return _player;
        }

        static AmbientSource Source(string file, float volume = 1f, float range = 20f, float interval = 4f,
            Vector3 position = default)
        {
            return new AmbientSource(file, position, volume, range, interval);
        }

        void Begin(params AmbientSource[] sources) => _player.Begin(sources);

        // Um frame na ordem do driver: relógio, centro e depois o ambiente.
        void Frame(double seconds = Step)
        {
            _sound.Frame(seconds);
            _player.Tick();
        }

        // Instantes (desde o início) de cada Play da fonte.
        List<double> PlayTimes(int index, float seconds)
        {
            var times = new List<double>();
            double start = _sound.Clock.NowSeconds;
            int seen = _player.PlayCount(index);
            int frames = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < frames; i++)
            {
                Frame();
                if (_player.PlayCount(index) == seen) continue;
                seen = _player.PlayCount(index);
                times.Add(_sound.Clock.NowSeconds - start);
            }
            return times;
        }

        [Test]
        public void PeriodIsClipLengthPlusInterval()   // FR-7: 13 s com intervalo de 4 s recomeça a cada 17 s
        {
            _sound.Loader.SetClipSeconds(_water, 13.0);
            Start();
            Begin(Source("water.wav", interval: 4f));

            var times = PlayTimes(0, 52f);

            Assert.AreEqual(4, times.Count);
            for (int i = 1; i < times.Count; i++) Assert.AreEqual(17.0, times[i] - times[i - 1], Step + 1e-3);
        }

        [Test]
        public void ZeroStartDelayPlaysAllSourcesTogether()
        {
            Start(startDelayMax: 0f);
            Begin(Source("water.wav"), Source("water.wav"), Source("bird.wav"));

            Frame();

            for (int i = 0; i < 3; i++) Assert.AreEqual(1, _player.PlayCount(i), "source " + i);
        }

        [Test]
        public void StartDelayIsDrawnPerSourceWithinTheMaximum()   // D10
        {
            Start(startDelayMax: 4f);
            var sources = new AmbientSource[8];
            for (int i = 0; i < sources.Length; i++) sources[i] = Source("water.wav", interval: 100f);
            Begin(sources);

            var first = new double[sources.Length];
            double start = _sound.Clock.NowSeconds;
            for (int f = 0; f < 100; f++)
            {
                Frame();
                for (int i = 0; i < first.Length; i++)
                    if (first[i] == 0 && _player.PlayCount(i) > 0) first[i] = _sound.Clock.NowSeconds - start;
            }

            for (int i = 0; i < first.Length; i++)
            {
                Assert.Greater(first[i], 0.0, "source " + i + " never started");
                Assert.LessOrEqual(first[i], 4.0 + 2 * Step, "source " + i);
            }
            Assert.Greater(new HashSet<double>(first).Count, 1, "the sources must not start together");
        }

        [Test]
        public void FirstPlayWaitsForTheClipToLoad()
        {
            _sound.Loader.SetDelay(_water, 2.0);
            Start();
            Begin(Source("water.wav"));

            var times = PlayTimes(0, 3f);

            Assert.AreEqual(1, times.Count);
            Assert.AreEqual(2.0, times[0], Step + 1e-3);
            Assert.AreSame(_sound.Loader.Clip(_water, 0), _player.SourceAt(0).clip);
        }

        [Test]
        public void SourceIsConfiguredFromMarkerAndPrefab()   // FR-8
        {
            Start();
            Begin(Source("bird.wav", volume: 0.8f, range: 35f, position: new Vector3(3f, 7f, -2f)));

            var source = _player.SourceAt(0);
            Assert.AreEqual(new Vector3(3f, 0f, -2f), source.transform.position);
            Assert.AreEqual(35f, source.maxDistance);
            Assert.AreEqual(0.4f, source.volume, 1e-4f);   // marcador x cue
            Assert.AreSame(_category.Output, source.outputAudioMixerGroup);
            Assert.AreEqual(AudioRolloffMode.Linear, source.rolloffMode);
            Assert.AreEqual(0f, source.minDistance);
            Assert.AreEqual(0f, source.dopplerLevel);
            Assert.AreEqual(200, source.priority);
            Assert.IsFalse(source.loop);
            var blend = source.GetCustomCurve(AudioSourceCurveType.SpatialBlend);
            Assert.AreEqual(0f, blend.Evaluate(0f), 1e-4f);
            Assert.AreEqual(1f, blend.Evaluate(1f), 1e-4f);
        }

        [Test]
        public void VolumeAboveOneIsClamped()
        {
            Start();
            Begin(Source("water.wav", volume: 1.2f));

            Assert.AreEqual(1f, _player.SourceAt(0).volume);
        }

        [Test]
        public void VolumeIsTheAmbientCategoryVolumeAndLeavesSourcesAlone()
        {
            Start();
            Begin(Source("water.wav", volume: 0.8f));

            _player.Volume = 0.25f;

            Assert.AreEqual(0.25f, _player.Volume);
            Assert.AreEqual(0.25f, _sound.Centre.VolumeOf(_category));
            Assert.AreEqual(0.8f, _player.SourceAt(0).volume, 1e-4f);
        }

        [Test]
        public void EndStopsTheSourcesAndReleasesThePreload()   // FR-7
        {
            Start();
            Begin(Source("water.wav", interval: 0.1f), Source("bird.wav"));
            Frame();
            var source = _player.SourceAt(0);
            _sound.Centre.EndMapScope();   // o preload é Session: a troca de escopo do mapa não o solta
            Assert.AreEqual(0, _sound.Loader.UnloadCount(_water));

            _player.End();
            Frame(1.0);

            Assert.AreEqual(0, _player.SourceCount);
            Assert.IsFalse(source.gameObject.activeSelf);
            Assert.IsTrue(source.clip == null);
            Assert.AreEqual(1, _sound.Loader.UnloadCount(_water));
            Assert.AreEqual(1, _sound.Loader.UnloadCount(_bird));
        }

        [Test]
        public void BeginReplacesThePreviousSourcesAndReusesThePool()
        {
            Start();
            Begin(Source("water.wav"), Source("water.wav"));
            int created = _sound.AllSources();

            Begin(Source("bird.wav"));
            Frame();

            Assert.AreEqual(1, _player.SourceCount);
            Assert.AreEqual(created, _sound.AllSources());
            Assert.AreEqual(1, _sound.Loader.UnloadCount(_water));
            Assert.AreSame(_sound.Loader.Clip(_bird, 0), _player.SourceAt(0).clip);
        }

        [Test]
        public void UnknownFileIsIgnoredWithACatalogWarning()
        {
            Start();
            LogAssert.Expect(LogType.Warning, "[Audio] no sound for 'nada.wav'");

            Begin(Source("nada.wav"), Source("water.wav"));
            Frame();

            Assert.AreEqual(1, _player.SourceCount);
            Assert.AreEqual(1, _player.PlayCount(0));
        }
    }
}
