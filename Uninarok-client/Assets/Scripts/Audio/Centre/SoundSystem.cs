using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-5, FR-7, FR-12, plan 4.6, D8. The game's sound centre: booted before the first scene, owned by one
    // hidden DontDestroyOnLoad root with the driver and the one AudioListener. Main thread only. Statics are reset on
    // entering play mode ([AutoStaticsCleanup]).
    [AutoStaticsCleanup]
    public static class SoundSystem
    {
        // Address of the settings asset (folder entry Assets/Settings/Audio in group audio-data, address = project path).
        public const string SettingsAddress = "Assets/Settings/Audio/SoundSettings.asset";
        public const string RootName = "[Uninarok Audio]";

        static ISoundCentre s_centre;          // the game centre or the empty one; null until boot
        static SoundCentre s_game;
        static SoundCentreDriver s_driver;
        static GameObject s_root;

        // Never null: an empty centre (resolves nothing, plays nothing) until boot completes or when it found no settings.
        public static ISoundCentre Centre => s_centre ??= new EmptyCentre();

        internal static SoundCentre Game => s_game;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BootFromAddressables() => Boot(LoadSettings());

        static SoundSettings LoadSettings()
        {
            try
            {
                var locations = Addressables.LoadResourceLocationsAsync(SettingsAddress, typeof(SoundSettings));
                locations.WaitForCompletion();
                bool found = locations.Status == AsyncOperationStatus.Succeeded
                    && locations.Result != null && locations.Result.Count > 0;
                Addressables.Release(locations);
                if (!found) return null;
                return Addressables.LoadAssetAsync<SoundSettings>(SettingsAddress).WaitForCompletion();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Audio] could not load the sound settings: " + e.Message);
                return null;
            }
        }

        // Builds the root, the listener, the driver and the centre. settings == null (or unusable): one warning, empty centre.
        internal static void Boot(SoundSettings settings)
        {
            Shutdown();

            s_root = new GameObject(RootName) { hideFlags = HideFlags.HideInHierarchy };
            if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(s_root);
            var listener = new GameObject("Listener");
            listener.transform.SetParent(s_root.transform, false);
            listener.AddComponent<AudioListener>();
            s_driver = s_root.AddComponent<SoundCentreDriver>();
            s_driver.ListenerTransform = listener.transform;

            if (settings == null)
            {
                Debug.LogWarning("[Audio] no SoundSettings at '" + SettingsAddress + "'; sound is off");
                s_centre = new EmptyCentre();
                return;
            }

            try
            {
                s_game = new SoundCentre(settings, new AddressablesSoundClipLoader(), new AudioMixerLevels(),
                    new UnscaledClock(), s_root.transform);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Audio] could not build the sound centre: " + e.Message + "; sound is off");
                s_centre = new EmptyCentre();
                return;
            }

            s_centre = s_game;
            s_driver.Centre = s_game;
            if (settings.AlwaysPreload != null && settings.AlwaysPreload.Length > 0)
                s_game.Preload(settings.AlwaysPreload, PreloadScope.Session);   // asynchronous; never released
        }

        // Disposes the centre and destroys the root. Safe to call twice.
        internal static void Shutdown()
        {
            var game = s_game;
            var root = s_root;
            s_game = null;
            s_centre = null;
            s_driver = null;
            s_root = null;
            game?.Dispose();
            if (root != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
        }

        internal static void DriverDestroyed(SoundCentreDriver driver)
        {
            if (!ReferenceEquals(driver, s_driver)) return;
            var game = s_game;
            s_game = null;
            s_centre = null;
            s_driver = null;
            s_root = null;
            game?.Dispose();
        }

        sealed class UnscaledClock : ISoundClock
        {
            public double NowSeconds => Time.unscaledTimeAsDouble;
        }

        // Plays nothing, resolves nothing, logs nothing (plan 4.6 boot).
        sealed class EmptyCentre : ISoundCentre
        {
            public bool TryResolve(string name, out SoundCue cue) { cue = null; return false; }
            public void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f) { }
            public void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f) { }
            public void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f) { }
            public SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public void Stop(SoundHandle handle) { }
            public bool IsPlaying(SoundHandle handle) => false;
            public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map) => default;
            public bool IsDone(PreloadHandle handle) => true;
            public Awaitable WaitAsync(PreloadHandle handle)
            {
                var source = new AwaitableCompletionSource();
                source.SetResult();
                return source.Awaitable;
            }
            public void Release(PreloadHandle handle) { }
        }
    }
}
