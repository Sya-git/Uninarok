using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Uninarok.Audio
{
    // SPEC-0016 FR-1, plano 4.3. Carrega uma faixa de cada vez que o player pede; quem libera é o player.
    public interface IMusicClipLoader
    {
        void Load(AssetReferenceT<AudioClip> track);                // nunca bloqueia
        SoundLoadState State(AssetReferenceT<AudioClip> track);     // consultado por frame, sem alocar
        AudioClip Clip(AssetReferenceT<AudioClip> track);           // válido quando Ready
        void Release(AssetReferenceT<AudioClip> track);
    }
}
