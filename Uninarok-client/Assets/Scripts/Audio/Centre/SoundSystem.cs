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
        static IMusicPlayer s_music;           // o player do jogo ou o vazio; nulo até o boot (SPEC-0016)
        static MusicPlayer s_gameMusic;
        static IAmbientPlayer s_ambient;       // o player do jogo ou o vazio; nulo até o boot (SPEC-0016)
        static AmbientPlayer s_gameAmbient;

        // Never null: an empty centre (resolves nothing, plays nothing) until boot completes or when it found no settings.
        public static ISoundCentre Centre => s_centre ??= new EmptyCentre();

        internal static SoundCentre Game => s_game;

        // Tabela do player de música do jogo; nula quando a música está desligada (SPEC-0016 FR-9).
        internal static MusicTable MusicTable => s_gameMusic?.Table;

        // SPEC-0016 plano 4.5. Nunca nulo: um player vazio até o boot ou quando falta tabela ou categoria de música.
        public static IMusicPlayer Music => s_music ??= new EmptyMusicPlayer();

        // SPEC-0016 plano 4.5. Nunca nulo: um player vazio até o boot ou quando falta categoria ou prefab de ambiente.
        public static IAmbientPlayer Ambient => s_ambient ??= new EmptyAmbientPlayer();

        // SPEC-0017 plano 4.4, D3: tabela e categoria vêm do SoundSettings; nulas com o centro vazio.
        public static WeaponHitSounds WeaponHits
        {
            get
            {
                var hits = s_game?.Settings.WeaponHits;
                return hits != null ? hits : null;   // referência não atribuída vira null de verdade
            }
        }

        public static SoundCategory UnitsCategory
        {
            get
            {
                var category = s_game?.Settings.DefaultCategory;
                return category != null ? category : null;
            }
        }

        // SPEC-0022 FR-19, plano 4.9: liga, desliga e ajusta os sons sobre o volume padrão de cada categoria (sem acumular).
        // A música tem os próprios controles (IMusicPlayer). Sem o centro do jogo, nada a fazer.
        public static void SetSfx(bool on, float volume)
        {
            if (s_game == null) return;
            var settings = s_game.Settings;
            if (settings.Categories == null) return;
            float scale = on ? Mathf.Clamp01(volume) : 0f;
            foreach (var entry in settings.Categories)
            {
                if (entry.Category != null && entry.Category != settings.MusicCategory)
                    s_game.SetCategoryVolume(entry.Category, entry.Volume * scale);
            }
        }

        static int s_missingWarned;   // bits por SoundChannel: categoria ausente já avisada

        // SPEC-0024 FR-12, plano 4.4: liga, desliga e ajusta um canal; cada canal é independente dos demais.
        // Sem o centro do jogo, nada a fazer. SetSfx fica até a troca do ChatBinder (T2.5).
        public static void SetChannel(SoundChannel channel, bool on, float volume01)
            => ApplyChannel(s_game, Music, Ambient, channel, on, volume01);

        // Zera os avisos de categoria ausente (testes).
        internal static void ResetChannelWarnings() => s_missingWarned = 0;

        internal static void ApplyChannel(SoundCentre centre, IMusicPlayer music, IAmbientPlayer ambient,
            SoundChannel channel, bool on, float volume01)
        {
            float volume = Mathf.Clamp01(volume01);
            switch (channel)
            {
                case SoundChannel.General:
                    centre?.SetMasterVolume(on ? volume : 0f);
                    break;
                case SoundChannel.Music:
                    if (music == null) break;
                    music.Enabled = on;
                    music.Volume = volume;
                    break;
                case SoundChannel.Ambient:
                    if (ambient != null) ambient.Volume = on ? volume : 0f;
                    break;
                case SoundChannel.Effects:
                    ApplyCategory(centre, channel, "effects", on, volume);
                    break;
                case SoundChannel.Units:
                    ApplyCategory(centre, channel, "units", on, volume);
                    break;
                case SoundChannel.Interface:
                    ApplyCategory(centre, channel, "ui", on, volume);
                    break;
            }
        }

        // A categoria sai de SoundSettings.Categories pelo Id; ausente: nada muda e um LogWarning no primeiro uso.
        static void ApplyCategory(SoundCentre centre, SoundChannel channel, string id, bool on, float volume)
        {
            if (centre == null) return;
            var categories = centre.Settings.Categories;
            if (categories != null)
            {
                foreach (var entry in categories)
                {
                    if (entry.Category == null || !string.Equals(entry.Category.Id, id, StringComparison.OrdinalIgnoreCase))
                        continue;
                    centre.SetCategoryVolume(entry.Category, entry.Volume * (on ? volume : 0f));
                    return;
                }
            }

            int bit = 1 << (int)channel;
            if ((s_missingWarned & bit) != 0) return;
            s_missingWarned |= bit;
            Debug.LogWarning("[Audio] SoundSettings has no category '" + id + "'; channel " + channel + " does nothing");
        }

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
            BootMusic(settings);
            BootAmbient(settings);
            if (settings.AlwaysPreload != null && settings.AlwaysPreload.Length > 0)
                s_game.Preload(settings.AlwaysPreload, PreloadScope.Session);   // asynchronous; never released
            if (settings.WeaponHits != null)
                s_game.Preload(settings.WeaponHits.Cues(), PreloadScope.Session);   // SPEC-0017 FR-4
        }

        // SPEC-0016 plano 4.1: sem tabela ou categoria, um aviso e a música fica vazia; os demais sons seguem.
        static void BootMusic(SoundSettings settings)
        {
            if (settings.MusicTable == null || settings.MusicCategory == null)
            {
                Debug.LogWarning("[Audio] SoundSettings has no MusicTable or MusicCategory; music is off");
                return;
            }

            try
            {
                s_gameMusic = new MusicPlayer(settings.MusicTable, settings.MusicCategory, settings.SourceUi, s_game,
                    new AddressablesMusicClipLoader(), new UnscaledClock(), s_root.transform,
                    settings.MusicFadeSeconds, settings.MuteMusicUnfocused);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Audio] could not build the music player: " + e.Message + "; music is off");
                return;
            }

            s_music = s_gameMusic;
            s_driver.Music = s_gameMusic;
        }

        // Solta a fonte e os handles da música.
        static void DisposeMusic()
        {
            var music = s_gameMusic;
            s_gameMusic = null;
            s_music = null;
            music?.Dispose();
        }

        // SPEC-0016 plano 4.1: sem categoria ou prefab, um aviso e o ambiente fica vazio; os demais sons seguem.
        static void BootAmbient(SoundSettings settings)
        {
            if (settings.AmbientCategory == null || settings.SourceAmbient == null)
            {
                Debug.LogWarning("[Audio] SoundSettings has no AmbientCategory or SourceAmbient; ambient is off");
                return;
            }

            try
            {
                s_gameAmbient = new AmbientPlayer(settings.AmbientCategory, settings.SourceAmbient, s_game,
                    new UnscaledClock(), s_root.transform, new System.Random(), settings.AmbientStartDelayMax);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Audio] could not build the ambient player: " + e.Message + "; ambient is off");
                return;
            }

            s_ambient = s_gameAmbient;
            s_driver.Ambient = s_gameAmbient;
        }

        // Devolve as fontes e solta o preload do ambiente; precisa vir antes do descarte do centro.
        static void DisposeAmbient()
        {
            var ambient = s_gameAmbient;
            s_gameAmbient = null;
            s_ambient = null;
            ambient?.Dispose();
        }

        // Disposes the players and the centre and destroys the root. Safe to call twice.
        internal static void Shutdown()
        {
            DisposeMusic();
            DisposeAmbient();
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
            DisposeMusic();
            DisposeAmbient();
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

        // Não toca nada e não conhece faixa nenhuma (SPEC-0016 plano 4.5).
        sealed class EmptyMusicPlayer : IMusicPlayer
        {
            public string CurrentTrack => null;
            public float Volume { get => 0f; set { } }
            public bool MuteWhenUnfocused { get => false; set { } }
            public bool Enabled { get => false; set { } }
            public bool PlayTrack(string nameOrNumber) => false;
            public void Play() { }
            public void Stop() { }
            public void EnterMap(string mapName) { }
            public void LeaveMap() { }
            public void CloseSession() { }
        }

        // Não toca nada (SPEC-0016 plano 4.5).
        sealed class EmptyAmbientPlayer : IAmbientPlayer
        {
            public float Volume { get => 0f; set { } }
            public void Begin(IReadOnlyList<AmbientSource> sources) { }
            public void End() { }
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
