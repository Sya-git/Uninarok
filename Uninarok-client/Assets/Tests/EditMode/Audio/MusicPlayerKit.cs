using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Audio;
using Uninarok.Audio.Testing;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.Tests
{
    // Base dos testes de música (SPEC-0016 plano 6): tabela de teste, loader falso e relógio manual.
    // prontera e izlude usam 210.mp3; prt_fild08 usa 12.mp3.
    public sealed class MusicPlayerKit : IDisposable
    {
        public const int Prontera = 0, Field = 1, Extra = 2;
        public const float Step = 0.05f;

        public readonly SoundCentreKit Sound = new SoundCentreKit();
        public readonly FakeMusicClipLoader Loader;
        public readonly MusicTable Table;
        public readonly SoundCategory Category;
        public bool Focused = true;
        public MusicPlayer Player;

        public MusicPlayerKit()
        {
            Loader = new FakeMusicClipLoader(Sound.Clock);

            Table = ScriptableObject.CreateInstance<MusicTable>();
            Table.Tracks = new[] { Track("210.mp3", 0.8f), Track("12.mp3", 0.5f), Track("01.mp3", 1f) };
            Table.Maps = new[] { "prontera", "prt_fild08", "izlude" };
            Table.MapTracks = new[] { Prontera, Field, Prontera };

            Category = ScriptableObject.CreateInstance<SoundCategory>();
            Category.Id = "music";
            Category.Output = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Settings/Audio/Mixers/Music.mixer")
                .FindMatchingGroups("Master")[0];
            Category.VolumeParameter = "MusicVolume";
        }

        public MusicPlayer Start(float fadeSeconds = 1f)
        {
            var centre = Sound.Start();
            Player = new MusicPlayer(Table, Category, Sound.Settings.SourceUi, centre, Loader, Sound.Clock,
                Sound.RootObject.transform, fadeSeconds, isFocused: () => Focused);
            Player.Tick();
            return Player;
        }

        public AudioSource Source => Player.Source;
        public float SourceVolume => Player.Source.volume;
        public AssetReferenceT<AudioClip> Reference(int track) => Table.Tracks[track].Clip;

        // Avança o relógio em frames de Step.
        public void Run(float seconds)
        {
            int frames = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < frames; i++) Frame(Step);
        }

        public void Frame(double seconds)
        {
            Sound.Clock.NowSeconds += seconds;
            Player.Tick();
        }

        // Entra no mapa e espera a faixa dele chegar ao volume cheio.
        public void Settle(string map)
        {
            Player.EnterMap(map);
            Run(2.5f);
        }

        public void AssertPlaying(int track)
        {
            Assert.AreEqual(Table.Tracks[track].File, Player.CurrentTrack);
            Assert.AreSame(Loader.Clip(Reference(track)), Source.clip);
        }

        public void AssertEmpty()
        {
            Assert.IsNull(Player.CurrentTrack);
            Assert.IsTrue(Source.clip == null);
            Assert.AreEqual(0f, SourceVolume);
        }

        public void Dispose()
        {
            Player?.Dispose();
            Object.DestroyImmediate(Table);
            Object.DestroyImmediate(Category);
            Sound.Dispose();
        }

        static MusicTrack Track(string file, float volume)
        {
            return new MusicTrack
            {
                File = file,
                Clip = new AssetReferenceT<AudioClip>(Guid.NewGuid().ToString("N")),
                Volume = volume,
            };
        }
    }
}
