using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Audio.Testing;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.PlayTests
{
    // SPEC-0016 FR-1, FR-7, §5, plano 5, 6: com a música no volume cheio e as fontes de ambiente repetindo, o tick do
    // centro, da música e do ambiente (a ordem do SoundCentreDriver) não aloca em nenhum frame. Usa o SoundSettings, a
    // tabela, o catálogo e os loaders reais; o relógio é manual para que as repetições aconteçam dentro da medição.
    // NeedsData: precisa dos mp3 e dos wavs do dono.
    [Category("NeedsData")]
    public sealed class MusicAmbientAllocationTests
    {
        const string SettingsPath = "Assets/Settings/Audio/SoundSettings.asset";
        const string Map = "prontera";
        const int AmbientCount = 8, WarmUpFrames = 90, Frames = 300;
        const double ClockStep = 0.25;
        const float TimeoutSeconds = 20f;

        GameObject _root;
        SoundCentre _centre;
        MusicPlayer _music;
        AmbientPlayer _ambient;

        [TearDown]
        public void TearDown()
        {
            _music?.Dispose();
            _ambient?.Dispose();
            _centre?.Dispose();
            _music = null;
            _ambient = null;
            _centre = null;
            if (_root != null) Object.Destroy(_root);
            _root = null;
        }

        static List<AmbientSource> Sources(SoundCatalog catalog)
        {
            var sources = new List<AmbientSource>();
            var used = new HashSet<SoundCue>();
            for (int i = 0; i < catalog.Keys.Length && sources.Count < AmbientCount; i++)
            {
                var cue = catalog.Cues[i];
                if (cue == null || cue.Category == null || cue.Clips == null || cue.Clips.Length == 0 || !used.Add(cue)) continue;
                sources.Add(new AmbientSource(catalog.Keys[i], new Vector3(sources.Count, 0f, 0f), 1f, 20f, 0f));
            }
            return sources;
        }

        [UnityTest]
        public IEnumerator Tick_WithMusicAndAmbientPlaying_AllocatesNothing_FR1_FR7()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            Assert.IsNotNull(settings, "SoundSettings at " + SettingsPath);
            var sources = Sources(settings.Catalog);
            if (sources.Count == 0) Assert.Ignore("NeedsData: no wav cue in the sound catalog");
            Assert.IsTrue(settings.MusicTable.TryForMap(Map, out int track), "music table has " + Map);
            float trackVolume = settings.MusicTable.Tracks[track].Volume;

            _root = new GameObject("MusicAmbientAllocationTests root");
            var clock = new ManualSoundClock();
            _centre = new SoundCentre(settings, new AddressablesSoundClipLoader(), new AudioMixerLevels(), clock, _root.transform);
            _music = new MusicPlayer(settings.MusicTable, settings.MusicCategory, settings.SourceUi, _centre,
                new AddressablesMusicClipLoader(), clock, _root.transform, settings.MusicFadeSeconds);
            _ambient = new AmbientPlayer(settings.AmbientCategory, settings.SourceAmbient, _centre, clock, _root.transform,
                new System.Random(1), 0f);
            _music.EnterMap(Map);
            _ambient.Begin(sources);
            Assert.AreEqual(sources.Count, _ambient.SourceCount, "every ambient source resolved");

            TestDelegate tick = () =>
            {
                _centre.Tick();
                _music.Tick();
                _ambient.Tick();
            };

            float end = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!AllPlaying(trackVolume))
            {
                Assert.Less(Time.realtimeSinceStartup, end, "timeout: music " + _music.CurrentTrack
                    + " at volume " + _music.Source.volume + ", not every ambient source started");
                clock.NowSeconds += ClockStep;
                tick();
                yield return null;
            }
            for (int f = 0; f < WarmUpFrames; f++)
            {
                clock.NowSeconds += ClockStep;
                tick();
                yield return null;
            }

            // Controle: a medição enxerga uma alocação.
            Assert.That(() => { System.GC.KeepAlive(new byte[64]); }, Is.AllocatingGCMemory());

            int playsBefore = TotalPlays();
            for (int f = 0; f < Frames; f++)
            {
                clock.NowSeconds += ClockStep;
                Assert.That(tick, Is.Not.AllocatingGCMemory(), "allocation in frame " + f);
                yield return null;
            }

            Assert.Greater(TotalPlays(), playsBefore, "ambient sources repeated during the measurement");
            Assert.IsTrue(AllPlaying(trackVolume), "music still playing at the track volume");
        }

        bool AllPlaying(float trackVolume)
        {
            if (_music.CurrentTrack == null || !Mathf.Approximately(_music.Source.volume, trackVolume)) return false;
            for (int i = 0; i < _ambient.SourceCount; i++)
                if (_ambient.PlayCount(i) == 0) return false;
            return true;
        }

        int TotalPlays()
        {
            int total = 0;
            for (int i = 0; i < _ambient.SourceCount; i++) total += _ambient.PlayCount(i);
            return total;
        }
    }
}
