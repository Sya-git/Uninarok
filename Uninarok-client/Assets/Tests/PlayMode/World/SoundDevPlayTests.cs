using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Audio;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.World.Dev;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0013 FR-8, FR-7, plan 6: the dev commands against a real SoundCentre (fake loader, mixer levels and clock; no audio device needed),
    // the way the F8 list and the playing source see their effects.
    public sealed class SoundDevPlayTests
    {
        const string MixerFolder = "Assets/Settings/Audio/Mixers/";
        const float Cell = 0.5f;
        const string CueName = "dev_play_test";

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

        // The game's WorldSoundBackend over a centre of our own instead of SoundSystem.Game.
        sealed class Backend : ISoundDevBackend
        {
            readonly SoundCentre _centre;
            public Backend(SoundCentre centre) => _centre = centre;
            public bool HasCentre => true;
            public ISoundCentre Centre => _centre;
            public bool HasCharacter => false;
            public Transform OwnTransform => null;
            public bool HasMap => true;
            public bool InMap(int x, int y) => x >= 0 && y >= 0 && x < 100 && y < 100;
            public Vector3 CellCenter(int x, int y) => new Vector3(x * Cell, 0f, y * Cell);
            public int PriorityOf(SoundCue cue, bool ownCharacter) => SoundPriority.Of(SoundPriorityRule.Default, cue.Priority, false, ownCharacter);

            public bool TrySetVolume(string target, float volume)
            {
                if (string.Equals(target, "master", StringComparison.OrdinalIgnoreCase))
                {
                    _centre.SetMasterVolume(volume);
                    return true;
                }
                var category = _centre.FindCategory(target);
                if (category == null) return false;
                _centre.SetCategoryVolume(category, volume);
                return true;
            }

            public SoundSpatialData SpatialInForce => _centre.SpatialInForce;
            public bool SetSpatialOverride(in SoundSpatialData data) => _centre.SetSpatialOverride(data);
            public void ClearSpatialOverride() => _centre.ClearSpatialOverride();
        }

        readonly List<Object> _owned = new List<Object>();
        readonly ManualSoundClock _clock = new ManualSoundClock();
        readonly FakeSoundMixerLevels _mixers = new FakeSoundMixerLevels();
        GameObject _root;
        SoundCategory _effects, _units, _ui;
        SoundCue _cue;
        SoundCentre _centre;
        SoundDevCommands _commands;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("SoundDevPlayTests root");
            _owned.Add(_root);

            var settings = Make<SoundSettings>();
            settings.MasterMixer = Mixer("Master");
            _effects = Category("effects", "Effects", "EffectsVolume");
            _units = Category("units", "Units", "UnitsVolume");
            _ui = Category("ui", "Ui", "UiVolume");
            settings.Categories = new[]
            {
                new CategoryVolume { Category = _effects, Volume = 1f },
                new CategoryVolume { Category = _units, Volume = 1f },
                new CategoryVolume { Category = _ui, Volume = 1f },
            };
            settings.DefaultCategory = _units;
            settings.AlwaysPreload = new SoundCue[0];
            settings.Source3D = Source("Source3D", 1f);
            settings.SourceUi = Source("SourceUi", 0f);
            settings.Warm3D = 4;
            settings.WarmUi = 2;

            var loader = new FakeSoundClipLoader(_clock);
            _cue = Make<SoundCue>();
            _cue.name = CueName;
            _cue.Category = _units;
            _cue.BaseVolume = 1f;
            _cue.MaxCopies = 4;
            _cue.Priority = 128;
            _cue.Clips = new[] { new AssetReferenceT<AudioClip>("0123456789abcdef0123456789abcdef") };
            loader.SetDelay(_cue, 0);

            var catalog = Make<SoundCatalog>();
            catalog.Keys = new[] { CueName };
            catalog.Cues = new[] { _cue };
            // Rebuild is internal to Uninarok.Audio and OnEnable ran before the keys were set.
            typeof(SoundCatalog).GetMethod("Rebuild", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(catalog, null);
            settings.Catalog = catalog;

            _centre = new SoundCentre(settings, loader, _mixers, _clock, _root.transform, 1) { Listener = new Listener() };
            _commands = new SoundDevCommands(new Backend(_centre));
            _centre.Preload(new[] { _cue });
            _centre.Tick();
        }

        [TearDown]
        public void TearDown()
        {
            try { _centre?.Dispose(); } catch (NotImplementedException) { }
            for (int i = 0; i < _owned.Count; i++)
                if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
            _owned.Clear();
        }

        T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _owned.Add(o);
            return o;
        }

        static AudioMixer Mixer(string name)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerFolder + name + ".mixer");
            if (mixer == null) throw new InvalidOperationException("mixer asset missing: " + name);
            return mixer;
        }

        SoundCategory Category(string id, string mixer, string parameter)
        {
            var c = Make<SoundCategory>();
            c.Id = id;
            c.Output = Mixer(mixer).FindMatchingGroups("Master")[0];
            c.VolumeParameter = parameter;
            return c;
        }

        AudioSource Source(string name, float spatialBlend)
        {
            var go = new GameObject(name);
            _owned.Add(go);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            return source;
        }

        List<AudioSource> Active()
        {
            var list = new List<AudioSource>();
            _root.GetComponentsInChildren(false, list);
            return list;
        }

        // Plays at cell (10, 0): 5 engine units to the right of the listener at the origin; returns its source.
        AudioSource PlayAtTenCells()
        {
            Assert.AreEqual("playing " + CueName + " (priority 128)", _commands.Run("sound", CueName + " 10 0"));
            _centre.Tick();
            var active = Active();
            Assert.AreEqual(1, active.Count);
            return active[0];
        }

        static float BlendAt(AudioSource source, float cells) =>
            source.GetCustomCurve(AudioSourceCurveType.SpatialBlend).Evaluate(cells * Cell / source.maxDistance);

        static float RolloffAt(AudioSource source, float cells) =>
            source.GetCustomCurve(AudioSourceCurveType.CustomRolloff).Evaluate(cells * Cell / source.maxDistance);

        SoundDebugInfo OnlyVoice()
        {
            var list = new List<SoundDebugInfo>();
            _centre.FillDebug(list);
            Assert.AreEqual(1, list.Count);
            return list[0];
        }

        [Test]
        public void SoundAtCellTenToTheRight_ShowsInFillDebug_WithDistanceCurveValuesSourceSettingsAndPriority_FR8()
        {
            var source = PlayAtTenCells();
            var info = OnlyVoice();
            var curves = SoundSpatial.Build(SoundSpatialData.Default);

            Assert.AreEqual(CueName, info.CueName);
            Assert.AreEqual("point", info.Place);
            Assert.AreEqual(10f, info.DistanceCells, 1e-3f);
            Assert.AreEqual(SoundSpatial.VolumeAt(curves, 5f), info.VolumeAtDistance, 1e-3f);
            Assert.AreEqual(5f / 11f, info.BlendAtDistance, 0.01f);
            Assert.AreEqual(info.BlendAtDistance, info.SourceBlend, 0.01f);
            Assert.AreEqual(source.minDistance, info.MinDistance, 1e-4f);
            Assert.AreEqual(source.maxDistance, info.MaxDistance, 1e-4f);
            Assert.AreEqual(AudioRolloffMode.Custom, info.Rolloff);
            Assert.AreEqual(source.priority, info.Priority);
            Assert.AreEqual(128, info.Priority);
        }

        [Test]
        public void VolumeUnitsZero_WritesMinus80ToTheUnitsMixerOnly_AndAUnitsRequestTakesNoSource_FR8()
        {
            _mixers.Sets.Clear();

            Assert.AreEqual("volume units is 0", _commands.Run("volume", "units 0"));

            Assert.AreEqual(1, _mixers.Sets.Count, "only one mixer parameter is written");
            Assert.AreSame(_units.Output.audioMixer, _mixers.Sets[0].mixer);
            Assert.AreNotSame(_effects.Output.audioMixer, _mixers.Sets[0].mixer);
            Assert.AreEqual("UnitsVolume", _mixers.Sets[0].parameter);
            Assert.AreEqual(-80f, _mixers.Sets[0].decibels, 1e-4f);

            _commands.Run("sound", CueName + " 10 0");
            _centre.Tick();
            Assert.AreEqual(0, Active().Count);
            Assert.AreEqual(1, _centre.Counters.DroppedMuted);
        }

        [Test]
        public void SoundRange_5_10_20_MakesBlendOneAtTenCellsAtOnce_AndResetRestoresOnTheSameSource_FR8_FR7()
        {
            var source = PlayAtTenCells();
            float before = BlendAt(source, 10f);
            Assert.AreEqual(5f / 11f, before, 0.01f);

            StringAssert.Contains("full pan 10", _commands.Run("soundrange", "5 10 20"));
            Assert.AreEqual(1f, BlendAt(source, 10f), 0.01f, "read back from the playing source");
            Assert.AreEqual(1f, OnlyVoice().BlendAtDistance, 0.01f);
            Assert.AreSame(source, Active()[0]);
            Assert.AreEqual(1, Active().Count, "no new source");

            StringAssert.Contains("back to the settings", _commands.Run("soundrange", "reset"));
            Assert.AreEqual(before, BlendAt(source, 10f), 0.01f);
            Assert.AreEqual(5f / 11f, OnlyVoice().BlendAtDistance, 0.01f);
            Assert.AreSame(source, Active()[0]);
            Assert.AreEqual(1, Active().Count);
        }

        [Test]
        public void SoundBlendAndFalloff_ChangeThePlayingSourcesCurvesAtThePlansPoints_AndEditsAccumulate_FR8_FR7()
        {
            var source = PlayAtTenCells();
            Assert.AreEqual(0.3f, BlendAt(source, 8.3f), 0.01f, "linear blend, shape x 0.3");
            Assert.AreEqual(0.5f, RolloffAt(source, 12.5f), 0.01f, "linear fall-off, shape x 0.5");

            StringAssert.Contains("blend set (3 points)", _commands.Run("soundblend", "0:0 0.3:0.7 1:1"));
            Assert.AreEqual(0.7f, BlendAt(source, 8.3f), 0.01f);
            Assert.AreEqual(0.5f, RolloffAt(source, 12.5f), 0.01f, "the fall-off is untouched");

            StringAssert.Contains("fall-off set (3 points)", _commands.Run("soundfalloff", "0:1 0.5:0.2 1:0"));
            Assert.AreEqual(0.2f, RolloffAt(source, 12.5f), 0.01f);
            Assert.AreEqual(0.7f, BlendAt(source, 8.3f), 0.01f, "the blend keeps its shape");

            Assert.AreSame(source, Active()[0]);
            Assert.AreEqual(1, Active().Count, "no new source");

            // The debug list shows the new values at the source's 10 cells.
            var info = OnlyVoice();
            float blendX = (10f - 5f) / 11f;
            float expectedBlend = 0.7f + (blendX - 0.3f) / 0.7f * 0.3f;
            float fallX = (10f - 5f) / 15f;
            float expectedFall = 1f - fallX / 0.5f * 0.8f;
            Assert.AreEqual(expectedBlend, info.BlendAtDistance, 0.02f);
            Assert.AreEqual(info.BlendAtDistance, info.SourceBlend, 0.02f);
            Assert.AreEqual(expectedFall, info.VolumeAtDistance, 0.02f);

            // A later range edit keeps both shapes: blend 0.7 at shape x 0.3, now 5 + 0.3 * 5 = 6.5 cells.
            _commands.Run("soundrange", "5 10 20");
            Assert.AreEqual(0.7f, BlendAt(source, 6.5f), 0.01f);
            Assert.AreEqual(1f, BlendAt(source, 10f), 0.01f);
            Assert.AreEqual(3, _centre.SpatialInForce.FallOff.length);
            Assert.AreEqual(3, _centre.SpatialInForce.BlendShape.length);
            Assert.AreEqual(1, Active().Count, "no new source");
        }
    }
}
