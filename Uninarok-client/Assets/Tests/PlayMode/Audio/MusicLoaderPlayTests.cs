using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;

namespace Uninarok.Audio.PlayTests
{
    // SPEC-0016 FR-1, plano 4.3, 6. NeedsData: o loader real contra uma faixa de Audio/BGM pelo Addressables. Os mp3 são
    // Streaming sem preload, então a faixa parte de Unloaded e o loader tem de levá-la até Ready.
    [Category("NeedsData")]
    public sealed class MusicLoaderPlayTests
    {
        const string TablePath = "Assets/Data/Audio/MusicTable.asset";
        const string Map = "prontera";
        const float TimeoutSeconds = 10f;

        AddressablesMusicClipLoader _loader;
        AssetReferenceT<AudioClip> _track;

        [SetUp]
        public void SetUp()
        {
            _loader = new AddressablesMusicClipLoader();
        }

        [TearDown]
        public void TearDown()
        {
            if (_track != null) _loader.Release(_track);
            _track = null;
        }

        IEnumerator WaitReady()
        {
            float end = Time.realtimeSinceStartup + TimeoutSeconds;
            while (_loader.State(_track) != SoundLoadState.Ready)
            {
                Assert.AreNotEqual(SoundLoadState.Failed, _loader.State(_track), "load failed");
                var clip = _loader.Clip(_track);
                Assert.Less(Time.realtimeSinceStartup, end,
                    "timeout waiting for Ready; clip loadState " + (clip != null ? clip.loadState.ToString() : "no clip"));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator LoadAndRelease_OfABgmTrack_ByAddressables_FR1()
        {
            var table = AssetDatabase.LoadAssetAtPath<MusicTable>(TablePath);
            Assert.IsNotNull(table, "MusicTable at " + TablePath);
            Assert.IsTrue(table.TryForMap(Map, out int index), "music table has " + Map);
            _track = table.Tracks[index].Clip;
            string path = AssetDatabase.GUIDToAssetPath(_track.AssetGUID);
            StringAssert.StartsWith("Assets/Audio/BGM/", path);

            // Parte sem os dados de áudio, como no primeiro pedido do jogo: Ready não pode vir de uma carga anterior.
            var asset = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            asset.UnloadAudioData();
            yield return null;
            Assert.AreEqual(AudioDataLoadState.Unloaded, asset.loadState, "track starts without audio data");
            Assert.AreEqual(SoundLoadState.Unloaded, _loader.State(_track));

            _loader.Load(_track);
            yield return WaitReady();
            var loaded = _loader.Clip(_track);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(AudioDataLoadState.Loaded, loaded.loadState);
            Assert.AreEqual(AudioClipLoadType.Streaming, loaded.loadType);
            Assert.Greater(loaded.length, 0f);

            _loader.Release(_track);
            Assert.AreEqual(SoundLoadState.Unloaded, _loader.State(_track));
            Assert.IsNull(_loader.Clip(_track));
            Assert.DoesNotThrow(() => _loader.Release(_track), "a second Release is harmless");

            // Voltar a um mapa pede a mesma faixa outra vez.
            _loader.Load(_track);
            yield return WaitReady();
            Assert.IsNotNull(_loader.Clip(_track));
        }
    }
}
