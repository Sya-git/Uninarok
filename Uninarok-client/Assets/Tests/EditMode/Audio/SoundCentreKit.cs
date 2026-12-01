using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Audio;
using Uninarok.Audio.Testing;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.Tests
{
    // Test listener source: own character and camera focus set by hand.
    public sealed class TestListenerSource : ISoundListenerSource
    {
        public Transform Own;
        public Vector3 Focus;
        public float Yaw;

        public bool TryGetOwnGround(out Vector3 position)
        {
            position = Own != null ? Own.position : default;
            return Own != null;
        }

        public Vector3 CameraFocus => Focus;
        public float CameraYaw => Yaw;
        public Transform OwnCharacter => Own;
    }

    // Shared fixture of the centre tests (SPEC-0013 plan 6): in-test settings, the shipped mixers' groups,
    // fake loader, fake mixer levels and manual clock. Create it, adjust Settings, then Start().
    public sealed class SoundCentreKit : IDisposable
    {
        const string MixerFolder = "Assets/Settings/Audio/Mixers/";

        public readonly SoundSettings Settings;
        public readonly SoundCategory Effects, Units, Ui;
        public readonly ManualSoundClock Clock = new ManualSoundClock();
        public readonly FakeSoundClipLoader Loader;
        public readonly FakeSoundMixerLevels Mixers = new FakeSoundMixerLevels();
        public readonly TestListenerSource Listener = new TestListenerSource();
        public readonly GameObject RootObject = new GameObject("SoundCentreKit root");
        public SoundCentre Centre;

        readonly List<Object> _owned = new List<Object>();

        public SoundCentreKit()
        {
            Loader = new FakeSoundClipLoader(Clock);
            _owned.Add(RootObject);

            Settings = Make<SoundSettings>();
            Settings.MasterMixer = Mixer("Master");
            Effects = Category("effects", "Effects", "EffectsVolume");
            Units = Category("units", "Units", "UnitsVolume");
            Ui = Category("ui", "Ui", "UiVolume");
            Settings.Categories = new[]
            {
                new CategoryVolume { Category = Effects, Volume = 1f },
                new CategoryVolume { Category = Units, Volume = 1f },
                new CategoryVolume { Category = Ui, Volume = 1f },
            };
            Settings.DefaultCategory = Units;
            Settings.AlwaysPreload = new SoundCue[0];
            Settings.Source3D = Source("Source3D", 1f);
            Settings.SourceUi = Source("SourceUi", 0f);
            Settings.Warm3D = 4;
            Settings.WarmUi = 2;
        }

        public SoundCentre Start(int seed = 1)
        {
            Centre = new SoundCentre(Settings, Loader, Mixers, Clock, RootObject.transform, seed);
            Centre.Listener = Listener;
            return Centre;
        }

        public void Dispose()
        {
            try { Centre?.Dispose(); } catch (NotImplementedException) { }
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

        public SoundCue Cue(string name, SoundCategory category = null, int clips = 1, float baseVolume = 1f,
            int maxCopies = 4, int priority = 128, float pitchVariation = 0f, double loadSeconds = 0)
        {
            var cue = Make<SoundCue>();
            cue.name = name;
            cue.Category = category ?? Units;
            cue.BaseVolume = baseVolume;
            cue.MaxCopies = maxCopies;
            cue.Priority = priority;
            cue.PitchVariation = pitchVariation;
            cue.Clips = new AssetReferenceT<AudioClip>[clips];
            for (int i = 0; i < clips; i++)
                cue.Clips[i] = new AssetReferenceT<AudioClip>("0123456789abcdef0123456789abcdef");
            Loader.SetDelay(cue, loadSeconds);
            return cue;
        }

        public Transform Unit(string name, Vector3 position)
        {
            var go = new GameObject(name);
            _owned.Add(go);
            go.transform.position = position;
            return go.transform;
        }

        // Preloads the cues (Map scope) and ticks once, so the cues are Ready for the next request.
        public PreloadHandle Preload(params SoundCue[] cues)
        {
            var h = Centre.Preload(cues);
            Centre.Tick();
            return h;
        }

        // One frame: advance the clock, run the centre's tick.
        public void Frame(double seconds = 0.0)
        {
            Clock.NowSeconds += seconds;
            Centre.Tick();
        }

        // Sources the centre has in play right now (active under its root).
        public List<AudioSource> Active()
        {
            var list = new List<AudioSource>();
            RootObject.GetComponentsInChildren(false, list);
            return list;
        }

        // Every source under the root, active or pooled (pool CountAll).
        public int AllSources()
        {
            var list = new List<AudioSource>();
            RootObject.GetComponentsInChildren(true, list);
            return list.Count;
        }
    }
}
