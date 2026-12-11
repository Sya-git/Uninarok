using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.Audio
{
    // SPEC-0016 FR-1, plano 4.3 e 5. Um handle do Addressables por faixa pedida, guardado aqui e solto no Release.
    // Não usa AssetReference.LoadAssetAsync, que prenderia o handle na referência da tabela. A falha não gera aviso
    // aqui: quem avisa é o MusicPlayer.
    public sealed class AddressablesMusicClipLoader : IMusicClipLoader
    {
        sealed class Held
        {
            public AsyncOperationHandle<AudioClip> Handle;
            public bool SafetyNetCalled;   // LoadAudioData() no máximo uma vez por carga
        }

        readonly Dictionary<AssetReferenceT<AudioClip>, Held> _held = new Dictionary<AssetReferenceT<AudioClip>, Held>();

        public void Load(AssetReferenceT<AudioClip> track)
        {
            if (track == null || _held.ContainsKey(track)) return;
            _held[track] = new Held { Handle = Addressables.LoadAssetAsync<AudioClip>(track.RuntimeKey) };
        }

        public SoundLoadState State(AssetReferenceT<AudioClip> track)
        {
            if (track == null) return SoundLoadState.Failed;
            if (!_held.TryGetValue(track, out var held) || !held.Handle.IsValid()) return SoundLoadState.Unloaded;
            var handle = held.Handle;
            if (!handle.IsDone) return SoundLoadState.Loading;
            if (handle.Status != AsyncOperationStatus.Succeeded) return SoundLoadState.Failed;
            var clip = handle.Result;
            if (clip == null) return SoundLoadState.Unloaded;   // destruído (bundle descarregado)
            switch (clip.loadState)
            {
                case AudioDataLoadState.Loaded:
                    return SoundLoadState.Ready;
                case AudioDataLoadState.Loading:
                    return SoundLoadState.Loading;
                case AudioDataLoadState.Failed:
                    return SoundLoadState.Failed;
                default:   // Unloaded: a faixa é importada sem preload, então os dados são pedidos aqui
                    if (!held.SafetyNetCalled)
                    {
                        held.SafetyNetCalled = true;
                        clip.LoadAudioData();
                    }
                    return SoundLoadState.Loading;
            }
        }

        public AudioClip Clip(AssetReferenceT<AudioClip> track)
        {
            if (track == null || !_held.TryGetValue(track, out var held)) return null;
            var handle = held.Handle;
            if (!handle.IsValid() || !handle.IsDone || handle.Status != AsyncOperationStatus.Succeeded) return null;
            return handle.Result;
        }

        public void Release(AssetReferenceT<AudioClip> track)
        {
            if (track == null || !_held.TryGetValue(track, out var held)) return;
            if (held.Handle.IsValid()) Addressables.Release(held.Handle);
            _held.Remove(track);
        }
    }
}
