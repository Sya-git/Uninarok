using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-5, FR-6, FR-7, FR-11, FR-12, plan 4.1; SPEC-0016 FR-2, FR-5, FR-6, plano 4.1.
    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Settings")]
    public sealed class SoundSettings : ScriptableObject
    {
        public SoundCatalog Catalog;                      // direct reference (both in audio-data)
        public AudioMixer MasterMixer;                    // Master.mixer; category mixers route into its Master group
        public string MasterVolumeParameter = "MasterVolume";
        [Range(0f, 1f)] public float MasterVolume = 1f;   // default master volume (FR-12)
        public CategoryVolume[] Categories;               // default category volumes (FR-5, FR-12)
        public FolderCategory[] FolderRule;               // { "effect" -> Effects } (FR-11)
        public SoundCategory DefaultCategory;             // Units
        public SoundCue[] AlwaysPreload;                  // FR-4 (4)
        public float LoadingDelayMs = 100f;               // FR-4 (3)
        [Min(1)] public int OnDemandCapacity = 32;        // FR-4 (6): size of the circular on-demand list
        public SoundPriorityRule Priority = SoundPriorityRule.Default;
        public SoundSpatialData Spatial = SoundSpatialData.Default;
        // Engine wiring (not rules): source prefabs and pool warm-up sizes.
        public AudioSource Source3D, SourceUi;
        public int Warm3D = 64, WarmUi = 8;
        // Música e ambiente (SPEC-0016). Sem tabela, categoria ou prefab, o player correspondente fica vazio.
        public MusicTable MusicTable;
        public SoundCategory MusicCategory, AmbientCategory;
        [Min(0f)] public float MusicFadeSeconds = 0.5f;      // 0 = sem fade
        public bool MuteMusicUnfocused;                    // desligado
        [Min(0f)] public float AmbientStartDelayMax = 4f;  // atraso inicial sorteado por fonte; 0 = juntas
        public AudioSource SourceAmbient;
        // Sons de acerto por tipo de arma (SPEC-0017 FR-4, plano 4.4, D3). Sem a tabela, os acertos não soam.
        public WeaponHitSounds WeaponHits;

        public event Action Changed;                      // raised by OnValidate (editor); the centre rebuilds

        void OnValidate()
        {
            Changed?.Invoke();
        }
    }

    [Serializable]
    public struct CategoryVolume
    {
        public SoundCategory Category;
        [Range(0f, 1f)] public float Volume;
    }

    [Serializable]
    public struct FolderCategory
    {
        public string Folder;             // first sub-folder under Assets/Audio, case-insensitive
        public SoundCategory Category;
    }

    [Serializable]
    public struct SoundPriorityRule
    {
        public int UiPriority;            // 0: the engine top
        public int OwnCharacterBoost;     // 64 steps more important
        public int MostImportantNonUi;    // 1: clamp so only UI reaches the top

        public static SoundPriorityRule Default => new SoundPriorityRule
        {
            UiPriority = 0,
            OwnCharacterBoost = 64,
            MostImportantNonUi = 1,
        };
    }

    [Serializable]
    public struct SoundSpatialData
    {
        public float BothEarsRadiusCells;     // 5
        public float FullPanCells;            // 16 (owner range 15..17)
        public float SilentCells;             // 20
        public AnimationCurve FallOff;        // normalised: x 0 = radius, 1 = silent; y volume 1 -> 0
        public AnimationCurve BlendShape;     // normalised: x 0 = radius, 1 = full pan; y spatial blend 0 -> 1
        public float CellSize;                // 0.5 engine units per cell

        public static SoundSpatialData Default => new SoundSpatialData
        {
            BothEarsRadiusCells = 5f,
            FullPanCells = 16f,
            SilentCells = 20f,
            FallOff = AnimationCurve.Linear(0f, 1f, 1f, 0f),
            BlendShape = AnimationCurve.Linear(0f, 0f, 1f, 1f),
            CellSize = 0.5f,
        };
    }
}
