# PLAN-0013: Audio

| Implements | [spec.md](spec.md) (SPEC-0013; spec approved by the owner 2026-12-01; plan written ahead of approval at the owner's request, 2026-11-30) | Status | Implemented | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

> This file defines **how**. Requirement IDs (`FR-n`) refer to `spec.md`. Conventions reused: the importer family's menu root, report style and "expected conditions are warnings" rule from [PLAN-0002](../0002-ro-import-foundation/plan.md) (§4.9, §4.11); Addressables groups with project-path addresses from PLAN-0008 D13 and `RoCatalogAddressables` (`Assets/Editor/RoImport/Editor/Catalog/RoCatalogAddressables.cs`); the camera (`RoCamera.Yaw`, `RoCamera.Target`) from [PLAN-0009](../0009-unit-display/plan.md) §4.7; `WorldBootstrap.MapChanged`, `WorldPresenter.ViewOf`, the dev command line and the dev-tools attachment from [PLAN-0010](../0010-world-session/plan.md) §4.12; the handle, driver, `[AutoStaticsCleanup]` and debug-list patterns from [PLAN-0012](../0012-effects/plan.md) §4.5, §4.8. No normative reference document exists for this topic; the engine verification results measured (Unity 6000.7.0b7, editor play mode, 2026-11-30) are recorded with their numbers in §6 ("Verified in the editor"); the checks not covered there (§6 table: by-ear, profiler, build and player checks) are recorded in `docs/specs/0013-audio/evidence/engine-checks.md` when done and, where they change a value, as a decision in §8.

## 1. Constraints and assumptions

Satisfies FR-1, FR-2, FR-4, FR-6, FR-7, FR-9, FR-10 (constraints every section relies on).

- **Engine first (owner guidance 2026-11-30).** Everything the engine provides is used, not rebuilt: `AudioSource` 3D sound settings (min and max distance, `AudioRolloffMode.Custom` with a custom rolloff curve, a custom spatial blend curve over distance, spread left at 0, doppler level 0), the one `AudioListener`, the engine's audio mixers for master and category volume (`AudioSource.outputAudioMixerGroup`, `AudioMixer.outputAudioMixerGroup` routing, exposed parameters set with `AudioMixer.SetFloat`), the engine's voice system (`AudioSource.priority`, project real/virtual voices), `AudioImporter` settings applied by an `AssetPostprocessor`, Addressables for lazy clips, `ScriptableObject`s for cues and settings, `UnityEngine.Pool.ObjectPool<T>` for sources, `AudioClip.loadState` for background loading, `Awaitable`/`AwaitableCompletionSource` for awaiting a preload. Our code computes no pan, spatial blend, distance volume or voice ranking per source (spec §3).
- **No new package.** `Packages/manifest.json` is unchanged. Addressables 4.2.0 is already used (PLAN-0008/0012). Randomness uses `System.Random` (one instance per centre, seedable for tests).
- **Project audio settings** (`ProjectSettings/AudioManager.asset`, read 2026-11-30): `m_RealVoiceCount: 32`, `m_VirtualVoiceCount: 512` (the engine default), `Default Speaker Mode: 2` (stereo), `Doppler Factor: 1`. The voice counts are the owner's values (spec §6: 32 real voices, virtual voices at the engine default) and live only there (FR-6); the file holds them (verified, §6). No code of this plan reads, sets or checks a voice count; the engine's culling with these counts is verified in editor play mode (§6, V8, V9). Doppler stays global; our sources set `dopplerLevel = 0`.
- **Working data state (Glob, 2026-11-30).** `Assets/Audio/` holds only `BGM/` (SPEC-0016). `.gitattributes` already routes `*.wav` (and `*.mp3`) through LFS (`*.wav filter=lfs`, verified, §6). No wav is placed yet; the owner places the client's `data/wav` tree by hand (spec §6). Every `NeedsData` test is ignored with a message until wavs exist.
- **Listener today.** `RoCameraRig.Create` (`Assets/Scripts/CameraRig/RoCameraRig.cs`, line 20: `output.AddComponent<AudioListener>()`) and `RoCameraRig.prefab` (the `AudioListener` component on `Main Camera`) put a listener on the output camera. FR-7 (1) and SPEC-0009's FR-12 revision (2026-11-30: the camera carries no listener) remove both; the code change is executed by a task of this plan (§7), with its test, and the audio centre owns the one listener (D7).
- **Importer rule of SPEC-0002.** PLAN-0002 §3 and `RoArchitectureTests.NoTypeHooksIntoImport_OrRunsOnLoad` forbid `AssetPostprocessor`/`[InitializeOnLoad]` in `Uninarok.RoImport.Core`, `Uninarok.RoImport.Editor` and `Assembly-CSharp-Editor`. FR-1 explicitly asks for Unity's own import with folder rules, so the audio postprocessor lives in its own editor assembly `Uninarok.Audio.Editor` (§3), outside that list; the RoImport rule is untouched (D3).
- **RO files only through the engine or GRF** (project rule): no code or test parses wav bytes. Clip length and channel count come from Unity's import (`AudioClip.length`, `AudioImporter`); test fixtures are wavs **written** by a test helper, never parsed.
- **Units.** 1 GAT cell = 0.5 engine units today (`MapData.CellSize`, `AuthoredSampler.GatCell = 0.5f`); the sound settings keep their own `CellSize` (FR-7 (4)), default 0.5, checked against the map (V7).
- **Threads.** Unity API on the main thread only (§5). The engine decodes clips with `loadInBackground` on its own threads; we only poll `AudioClip.loadState` on the main thread.
- **Dev-only code** (FR-8): commands and the debug list in `Uninarok.World.Dev` (assembly-level `defineConstraints: UNITY_EDITOR || DEVELOPMENT_BUILD`); dev-only members of the runtime assembly (`FillDebug`, the live spatial override) inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- **Spec issues:** none open. For a mono clip the spread has no effect (§6, verified in the editor), so FR-7, FR-8, FR-10 and FR-12 name the engine's spatial blend over distance and this plan builds a spatial blend curve (§4.8, D9).

## 2. Architecture

Satisfies FR-1 to FR-12.

```mermaid
flowchart TB
  subgraph IMP["Editor (Uninarok.Audio.Editor)"]
    WAV["Assets/Audio/**.wav<br/>(owner places; BGM excluded)"] --> PP["SoundImportPostprocessor<br/>OnPreprocessAudio: FR-2 settings<br/>OnPostprocessAudio: length check"]
    RULES["SoundImportRules.asset<br/>(threshold, quality)"] -. custom dependency .-> PP
    PP --> SYNC["SoundCueSync<br/>(cues, Addressables entries)"]
    SYNC --> CUE["SoundCue &lt;name&gt;.wav.asset<br/>(beside the wav; owner edits kept)"]
    SYNC --> AA["Addressables: audio (wavs),<br/>audio-data (cues, catalog, settings, prefabs)"]
    CUE --> CB["SoundCatalogBuilder"] --> CAT["SoundCatalog.asset<br/>(key → cue)"]
    REP["SoundImportReport<br/>Tools/Ragnarok/Audio/…"] -.-> WAV
    REP -.-> CAT
    MISS["Library/Uninarok/sound-missing-names.txt"] -.-> REP
  end

  subgraph RUN["Run time (Uninarok.Audio)"]
    SET["SoundSettings.asset<br/>(categories, default volumes, preload set,<br/>delay, on-demand size, priority rule,<br/>spatial data, prefabs)"] --> CEN
    CAT --> CEN["SoundCentre : ISoundCentre"]
    CEN --> CT["SoundCueTable<br/>(holds, playing, load state)"]
    CT --> OD["SoundOnDemandList<br/>(circular, default 32)"]
    CT --> LD["ISoundClipLoader<br/>AddressablesSoundClipLoader"]
    CEN --> BUF["request buffer (dedupe per frame,<br/>fire and forget only)"]
    CEN --> POOL["ObjectPool&lt;AudioSource&gt;<br/>3D prefab, UI prefab"]
    CEN --> MIXV["ISoundMixerLevels<br/>SetFloat(exposed parameter, dB)"]
    POOL -- "outputAudioMixerGroup" --> CMIX["Effects / Units / Ui .mixer"]
    MIXV --> CMIX
    MIXV --> MMIX["Master.mixer"]
    CMIX -- "mixer output routed" --> MMIX
    SP["SoundSpatial.Build<br/>(rolloff + spatial blend curves,<br/>min/max distance)"] --> POOL
    SET --> SP
    LIS["AudioListener (owned)<br/>pose from ISoundListenerSource"] --> CEN
    DRV["SoundCentreDriver<br/>LateUpdate order 960"] --> CEN
  end

  subgraph GLUE["Uninarok.Audio.World"]
    WSB["WorldSoundBinding<br/>own ground pos / camera focus, yaw;<br/>MapChanged(null) → EndMapScope"]
  end
  WSB --> LIS
  WSB --> CEN

  DEV["World.Dev (dev guard)<br/>/sound, /volume, /soundrange, /soundfalloff,<br/>/soundblend, /soundpreload, /soundload, F8 list"] --> CEN
  FAKE["Uninarok.Audio.Testing<br/>FakeSoundCentre (consumer tests)"] -. implements .-> IF["ISoundCentre / ISoundLookup"]
  CEN -. implements .-> IF
```

**Flow of a wav placed by the owner** (`Assets/Audio/effect/ef_fire.wav`): Unity imports it; `OnPreprocessAudio` applies FR-2's settings for the bucket stored in the importer's `userData` (first import: the long bucket); `OnPostprocessAudio` reads `clip.length` and, if the bucket is wrong, records the length and queues one re-import (§4.3); `OnPostprocessAllAssets` queues the path for `SoundCueSync`, which (on `EditorApplication.delayCall`, batched) creates `ef_fire.wav.asset` if missing, adds Addressables entries if missing, and rebuilds `SoundCatalog.asset` when the cue set changed.

**Flow of a play** (`centre.PlayOn(cue, unitTransform)` from a consumer in `LateUpdate`, fire and forget): the request goes into the frame buffer (merged with an earlier request for the same cue this frame, FR-6 (b)); at `SoundCentreDriver.LateUpdate` (order 960, after the camera and the unit views) the centre places the listener, flushes the buffer: drop if the given volume is 0, if the stored master or category volume is 0, if the place is at or beyond the silent distance, or if the cue already plays its maximum copies; if the cue's clips are loaded (checked on this play, D19) it takes a pooled 3D source routed to the category's mixer group, sets clip, volume, pitch, priority and position, and plays; if not, it starts the load (the cue enters the on-demand list, D10) and parks the request until the loading delay; then it moves followed sources to their unit's ground position and returns finished one-shots to the pool. The engine does pan (its amount set by the spatial blend curve over distance), fall-off, master and category mixing, and voice culling.

## 3. Assemblies and file layout

Satisfies FR-1, FR-5, FR-7 (camera rig listener), FR-8, FR-10, FR-11, FR-12.

| Assembly | Path | References | Contents |
|---|---|---|---|
| `Uninarok.Audio` (new, runtime, all platforms, `autoReferenced: true`) | `Assets/Scripts/Audio/` | `Unity.Addressables`, `Unity.ResourceManager` (nothing of World, Units, CameraRig, Effects or any editor assembly; checked by `AudioArchitectureTests`) | `Data/SoundCue.cs`, `Data/SoundCategory.cs`, `Data/SoundSettings.cs` (with `SoundSpatialData`, `SoundPriorityRule`, `CategoryVolume`, `FolderCategory`), `Data/SoundCatalog.cs`; `Catalog/SoundKey.cs` (`SoundKey`, `SoundKeyComparer`), `Catalog/ISoundLookup.cs`; `Centre/ISoundCentre.cs`, `SoundHandle.cs`, `PreloadHandle.cs`, `PreloadScope.cs`, `SoundCentre.cs`, `SoundCentreDriver.cs`, `SoundSystem.cs`, `SoundPriority.cs`, `SoundRequestBuffer.cs`, `SoundCueTable.cs`, `SoundOnDemandList.cs`, `SoundVoices.cs` (pools, active voices); `Mixing/SoundMixerLevel.cs` (0..1 → dB mapping), `Mixing/ISoundMixerLevels.cs`, `Mixing/AudioMixerLevels.cs` (`AudioMixer.SetFloat` adapter); `ISoundClipLoader.cs`, `AddressablesSoundClipLoader.cs`, `ISoundClock.cs`, `ISoundListenerSource.cs`, `SoundListenerRule.cs`, `SoundCounters.cs`, `SoundDebugInfo.cs` (dev guard); `Spatial/SoundSpatial.cs`, `Spatial/SoundSpatialCurves.cs`, `Spatial/SoundSourceConfig.cs`; `AssemblyInfo.cs` (`InternalsVisibleTo`: `Uninarok.Audio.Tests`, `Uninarok.Audio.PlayTests`, `Uninarok.Audio.Testing`, `Uninarok.Audio.Editor`, `Uninarok.World.Dev`) |
| `Uninarok.Audio.Editor` (new, `includePlatforms: [Editor]`) | `Assets/Scripts/Audio/Editor/` | `Uninarok.Audio`, `Unity.Addressables`, `Unity.Addressables.Editor`, `Unity.ResourceManager` (no RoImport assembly, no GRF DLL) | `SoundImportRules.cs` (ScriptableObject + pure `Choose`), `SoundImportPostprocessor.cs`, `SoundCuePlan.cs` (pure: which cues to make, keep, report), `SoundCueSync.cs`, `SoundCatalogBuilder.cs`, `SoundCatalogEditor.cs` (editor-time catalog access), `SoundAddressables.cs` (`Ensure`, idempotent), `SoundMissingNames.cs` (the Library store, `[InitializeOnLoadMethod]` hook), `SoundImportReport.cs`, `SoundMenu.cs`, `SoundSettingsEditor.cs` (inspector: validation message and built-curve preview) |
| `Uninarok.Audio.Testing` (new, `includePlatforms: [Editor]`, `defineConstraints: [UNITY_INCLUDE_TESTS]`) | `Assets/Scripts/Audio/Testing/` | `Uninarok.Audio`, `Unity.Addressables`, `Unity.ResourceManager` (the fake loader and the test kit use Addressables types) | `FakeSoundCentre.cs`, `SoundCall.cs`, `FakeSoundClipLoader.cs`, `FakeSoundMixerLevels.cs`, `ManualSoundClock.cs`, `WavFixture.cs` (writes synthetic PCM wavs for import tests; never reads) |
| `Uninarok.Audio.World` (new, runtime) | `Assets/Scripts/Audio/World/` | `Uninarok.Audio`, `Uninarok.World`, `Uninarok.World.View`, `Uninarok.CameraRig`, `Uninarok.Units`, `Uninarok.Map` | `WorldSoundBinding.cs` (listener source and map-change hook, attached at `AfterSceneLoad` like `WorldDevTools`) |
| `Uninarok.World.Dev` (changed, dev guard) | `Assets/Scripts/World/Dev/` | + `Uninarok.Audio` | `SoundDevCommands.cs`, `SoundCommand.cs` (parse), `SoundDebugView.cs` (F8), `SoundLoadDriver.cs` (FR-9 synthetic load); `WorldDevTools.Attach` adds them |
| `Uninarok.CameraRig` (changed; SPEC-0009 FR-12 revision, executed here) | `Assets/Scripts/CameraRig/RoCameraRig.cs`, `RoCameraRig.prefab` | — | line 20 `output.AddComponent<AudioListener>()` removed and the prefab's `AudioListener` component deleted (D7); test `RoCameraRigListenerTests` in `Assets/Tests/EditMode/CameraRig/` |
| Tests | `Assets/Tests/EditMode/Audio/` (new `Uninarok.Audio.Tests`: Editor, `UNITY_INCLUDE_TESTS`; refs Audio, Audio.Editor, Audio.Testing, Addressables, Addressables.Editor, ResourceManager); `Assets/Tests/PlayMode/Audio/` (new `Uninarok.Audio.PlayTests`: `UNITY_INCLUDE_TESTS`, `UNITY_EDITOR`; refs Audio, Audio.Testing, Addressables, ResourceManager, Addressables.Editor); `Uninarok.World.Tests` and `Uninarok.World.PlayTests` gain `Uninarok.Audio`, `Uninarok.Audio.Testing` | — | §6 |

Data assets:

| Asset | Path | Kind | Addressables |
|---|---|---|---|
| Sound settings | `Assets/Settings/Audio/SoundSettings.asset` | hand-made | `audio-data` (folder entry `Assets/Settings/Audio`) |
| Categories | `Assets/Settings/Audio/Categories/Effects.asset`, `Units.asset`, `Ui.asset` | hand-made `SoundCategory` | same folder entry |
| Source prefabs | `Assets/Settings/Audio/Prefabs/SoundSource3D.prefab`, `SoundSourceUi.prefab` | hand-made | same folder entry |
| Mixers | `Assets/Settings/Audio/Mixers/Master.mixer` (exposed `MasterVolume`), `Effects.mixer`, `Units.mixer`, `Ui.mixer` (exposed `EffectsVolume`, `UnitsVolume`, `UiVolume` on their Master group; each mixer's output routed to `Master.mixer`'s Master group) | hand-made (D2) | same folder entry |
| Catalog | `Assets/Data/Audio/SoundCatalog.asset` | generated by `SoundCatalogBuilder` (never hand-edited) | `audio-data` (folder entry `Assets/Data/Audio`) |
| Sound cues | `Assets/Audio/<sub-folder>/<name>.wav.asset`, beside the wav (extension kept, as PLAN-0012's `firewall.str.asset`) | generated once, then owner-edited | `audio-data`, one entry per cue, address = project path |
| Wavs | `Assets/Audio/**.wav` except `Assets/Audio/BGM/**` | owner-placed | `audio`, one entry per wav, address = project path |
| Import rules | `Assets/Editor/Audio/SoundImportRules.asset` | hand-made, editor only | none |
| Missing names | `Library/Uninarok/sound-missing-names.txt` | written by the editor, not committed | none |

Addressables groups (D4): `audio` (wavs; `BundledAssetGroupSchema` with `BundleMode = PackSeparately`, local build and load paths, include in build) and `audio-data` (cues, catalog, settings, categories, prefabs; `PackTogether`, local). Neither is under `Assets/Audio/BGM`.

## 4. Component contracts

### 4.1 Data: `SoundCue`, `SoundCategory`, `SoundSettings`

Satisfies FR-4, FR-5, FR-6, FR-7, FR-11, FR-12.

```csharp
namespace Uninarok.Audio
{
    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Cue")]
    public sealed class SoundCue : ScriptableObject
    {
        public AssetReferenceT<AudioClip>[] Clips;   // lazy: loading the cue loads no clip (FR-11)
        [Range(0f, 1f)] public float BaseVolume = 1f;
        [Range(0f, 0.5f)] public float PitchVariation;            // ± fraction; 0.05 → pitch in [0.95, 1.05]
        public SoundCategory Category;                            // generated: by folder rule (FR-11, FR-12)
        [Range(0, 256)] public int Priority = 128;                // engine scale, 0 most important; 128 = engine default
        [Min(1)] public int MaxCopies = 4;
    }

    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Category")]
    public sealed class SoundCategory : ScriptableObject
    {
        public string Id;                                         // "effects", "units", "ui"; /volume matches Id, case-insensitive
        public AudioMixerGroup Output;                            // the category mixer's Master group; every source of the category routes here (FR-5)
        public string VolumeParameter;                            // exposed parameter of Output.audioMixer: "EffectsVolume", "UnitsVolume", "UiVolume"
    }

    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Settings")]
    public sealed class SoundSettings : ScriptableObject
    {
        public SoundCatalog Catalog;                              // direct reference (both in audio-data)
        public AudioMixer MasterMixer;                            // Master.mixer; category mixers route into its Master group (D2)
        public string MasterVolumeParameter = "MasterVolume";
        [Range(0f, 1f)] public float MasterVolume = 1f;           // default master volume (FR-12)
        public CategoryVolume[] Categories;                       // default category volumes { Effects 1, Units 1, Ui 1 } (FR-5, FR-12)
        public FolderCategory[] FolderRule;                       // { "effect" → Effects } (FR-11)
        public SoundCategory DefaultCategory;                     // Units
        public SoundCue[] AlwaysPreload;                          // default: the UI cues the owner lists (FR-4 (4))
        public float LoadingDelayMs = 100f;                       // FR-4 (3)
        [Min(1)] public int OnDemandCapacity = 32;                // FR-4 (6): size of the circular on-demand list
        public SoundPriorityRule Priority = SoundPriorityRule.Default;
        public SoundSpatialData Spatial = SoundSpatialData.Default;
        // Engine wiring (not rules): source prefabs and pool warm-up sizes.
        public AudioSource Source3D, SourceUi;
        public int Warm3D = 64, WarmUi = 8;
        public event Action Changed;                               // raised by OnValidate (editor); the centre rebuilds
    }

    [Serializable] public struct CategoryVolume { public SoundCategory Category; [Range(0f, 1f)] public float Volume; }
    [Serializable] public struct FolderCategory { public string Folder; public SoundCategory Category; }   // first sub-folder under Assets/Audio, case-insensitive

    [Serializable] public struct SoundPriorityRule
    {
        public int UiPriority;            // 0: the engine's top
        public int OwnCharacterBoost;     // 64 steps more important
        public int MostImportantNonUi;    // 1: clamp so only UI reaches the top
        public static SoundPriorityRule Default => new SoundPriorityRule { UiPriority = 0, OwnCharacterBoost = 64, MostImportantNonUi = 1 };
    }

    [Serializable] public struct SoundSpatialData
    {
        public float BothEarsRadiusCells;     // 5
        public float FullPanCells;            // 16 (owner range 15..17)
        public float SilentCells;             // 20
        public AnimationCurve FallOff;        // normalised: x 0 = radius, 1 = silent; y volume 1 → 0
        public AnimationCurve BlendShape;     // normalised: x 0 = radius, 1 = full pan; y spatial blend 0 (2D, both ears) → 1 (fully 3D, one ear at the side)
        public float CellSize;                // 0.5 engine units per cell
        public static SoundSpatialData Default { get; }   // the values above; linear FallOff and BlendShape
    }
}
```

- Every default above is the spec's default. There is no spread field: spread stays 0 on the 3D prefab (it has no effect on a mono clip, §6 "Verified in the editor"; D9). The source prefabs are engine wiring; they hold no new rule.
- `SoundSettings` is loaded once at boot (§4.6); `Changed` exists so an edit in play mode in the editor rebuilds the spatial curves and volumes (FR-12 "no code change"). In players the asset never changes.
- The category volumes, the master volume and the always-preload set are **starting values**: the runtime holds its own copies (`SetMasterVolume`, `SetCategoryVolume`, session preloads), so code and dev tools never write the asset (spec §3: no saving between sessions). The stored copies are what FR-6 (d) checks; the mixers are only ever written, never read back (§4.7).
- A category without `Output` (an asset a consumer adds and has not wired) routes to the master mixer's Master group (so the master still applies; its own volume is then only our stored value, used by FR-6 (d)) and logs one warning per category per session; `SoundMixerRoutingTests` keep the three shipped categories wired.

### 4.2 Catalog: `SoundKey`, `SoundCatalog`, `ISoundLookup`

Satisfies FR-3, FR-10.

```csharp
public interface ISoundLookup { bool TryResolve(string name, out SoundCue cue); }

public static class SoundKey
{
    public static bool TryFromAssetPath(string assetPath, out string key);   // "Assets/Audio/Effect/EF_Fire.wav.asset" → "effect/ef_fire"; false for BGM or outside the root
    public static readonly SoundKeyComparer Comparer;                          // IEqualityComparer<string>, allocation-free
}

public sealed class SoundCatalog : ScriptableObject, ISoundLookup
{
    public string[] Keys;           // canonical, sorted ordinally
    public SoundCue[] Cues;         // parallel, direct references
    public bool TryResolve(string name, out SoundCue cue);
    public static event Action<string> MissingNameRecorded;   // first miss of a name in this session
    internal int MissingCount { get; }
}
```

- **Canonical form**, applied on the fly by `SoundKeyComparer` (no string is built): characters read with `'\'` → `'/'`, `char.ToLowerInvariant`, leading separators skipped, a trailing `.wav` (any case) ignored. `Equals` walks both strings in canonical form; `GetHashCode` is FNV-1a over the canonical characters. So `poring_attack.wav`, `PORING_ATTACK`, `\poring_attack.WAV` and `effect\ef_fire.wav` vs `Effect/EF_FIRE` meet in one entry. Korean names are compared as UTF-16 code units as the client data decodes them (SPEC-0002 decoding; NFC, R5).
- `TryResolve` builds a `Dictionary<string, int>(SoundKey.Comparer)` on first use (`OnEnable`, allocation once), then `TryGetValue` allocates nothing (1,000 lookups test, FR-3).
- **Unknown name:** returns false, `cue = null`; the first time a name is missed in a session (a `HashSet<string>` with the same comparer; allocation only on that first miss) it logs one `Debug.LogWarning("[Audio] no sound for '<name>'")` and raises `MissingNameRecorded`. In the editor (edit and play mode) `SoundMissingNames` listens (`[InitializeOnLoadMethod]`) and appends the name, once, to `Library/Uninarok/sound-missing-names.txt`; the FR-1 report lists that file (D11).
- **Editor import time** (FR-3): `SoundCatalogEditor.Load()` returns the catalog asset through `AssetDatabase.LoadAssetAtPath` (no scene, no play mode); if `SoundCueSync` has a pending rebuild it runs it first, so a consumer importer called right after wavs were added sees them. The cue it returns is an asset reference a consumer can serialize; it stays valid after a domain reload (test).
- **Run time:** the catalog comes with `SoundSettings.Catalog`; consumers use `SoundSystem.Centre` (an `ISoundLookup`) when their data loads or a packet arrives, never per play.
- Code we write (UI, dev tools apart from typed text) holds `SoundCue` references, never names.

### 4.3 Import: `SoundImportRules`, `SoundImportPostprocessor`

Satisfies FR-1, FR-2.

```csharp
public enum SoundBucket : byte { Short, Long }
public sealed class SoundImportRules : ScriptableObject
{
    public float ShortUnderSeconds = 1f;           // FR-2 threshold
    [Range(0f, 1f)] public float LongQuality = 0.7f;
    public SoundBucket Choose(float lengthSeconds);              // pure: < threshold → Short
    public void Apply(AudioImporter importer, SoundBucket bucket);   // writes the settings below (preloadAudioData through the sample settings, never the obsolete AudioImporter.preloadAudioData)
    public Hash128 RulesHash { get; }                             // registered as custom dependency "Uninarok/SoundImportRules"
    public static SoundImportRules Load();                        // the one asset at Assets/Editor/Audio/; defaults if absent (one warning)
}
sealed class SoundImportPostprocessor : AssetPostprocessor
{
    public override uint GetVersion();   // bumped when Apply changes
    void OnPreprocessAudio();
    void OnPostprocessAudio(AudioClip clip);
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom);
}
```

- **Scope:** paths under `Assets/Audio/` ending `.wav` (case-insensitive), excluding `Assets/Audio/BGM/` (FR-1); everything else is ignored by the postprocessor.
- **Settings (FR-2)** written in `OnPreprocessAudio` on **every** import (so a hand change is put back on the next import, FR-1): `forceToMono = true`; `loadInBackground = true`; default sample settings `sampleRateSetting = PreserveSampleRate` (never raised) and `preloadAudioData = true` (a per-platform field of `AudioImporterSampleSettings`, written in `defaultSampleSettings`; `AudioImporter.preloadAudioData` is obsolete and never used), so the engine starts loading the clip's data itself when the Addressables load completes (measured, §6 V18: at handle completion a PCM clip is `Loaded`, a Vorbis clip `Loading`; the loader still polls `loadState`, §4.5); Short → `loadType = DecompressOnLoad`, `compressionFormat = PCM`; Long → `loadType = CompressedInMemory`, `compressionFormat = Vorbis`, `quality = LongQuality`; never `Streaming`. No platform overrides (any found are cleared). `context.DependsOnCustomDependency("Uninarok/SoundImportRules")`, so changing the threshold (the rules inspector re-registers the hash with `AssetDatabase.RegisterCustomDependency` on save) re-imports every wav by itself.
- **Length is known only after import.** The bucket used in preprocess comes from the importer's `userData` (`len=<seconds>`); with none (first import) the Long bucket is used. The length check runs in `OnPostprocessAllAssets` (as built: audio import runs in a separate process, so state queued by `OnPostprocessAudio` never reaches the main domain): for each imported wav it reads the `AudioClip` length, compares `Choose(length)` with the bucket just applied and, if they differ, writes `len=` into `userData` and queues the path, which is re-imported once (`AssetDatabase.ImportAsset`, inside `StartAssetEditing`/`StopAssetEditing` on `delayCall`). A re-import whose bucket already matches queues nothing, so the loop ends after at most two imports per wav (D5). V13 checks that preprocess changes persist to the `.meta`.
- **Stereo sources** (FR-2): `forceToMono` makes the engine mix them down on import; nothing reads or reports the source channel count, and no wav bytes are read.
- **Unreadable or unsupported** (FR-1): a `.wav` whose `AudioClip` fails to load after import, or has length 0, is listed once as unreadable (the engine's own import log stays as it is); any other file type under `Assets/Audio/` (not `.meta`, not a cue `.asset`, not under BGM) is listed once as unsupported. Neither stops the rest.

### 4.4 Cues, Addressables entries and the catalog: `SoundCuePlan`, `SoundCueSync`, `SoundAddressables`, `SoundCatalogBuilder`

Satisfies FR-1, FR-3, FR-11, FR-12.

```csharp
public readonly struct SoundCuePlanResult { public IReadOnlyList<string> Make, Keep, Orphans; }   // wav paths to make a cue for; cues kept; cues whose wav is gone
public static class SoundCuePlan { public static SoundCuePlanResult Decide(IEnumerable<string> wavPaths, IEnumerable<string> cuePaths); }   // pure, ordinal order
public static class SoundCueSync
{
    public static SoundSyncResult Run(IEnumerable<string> wavPaths = null);   // null = every wav under Assets/Audio (not BGM)
    internal static void Queue(string path);                                  // from the postprocessor; flushed on delayCall
    internal static bool RebuildPending { get; }
}
public static class SoundAddressables
{
    public const string ClipGroup = "audio", DataGroup = "audio-data";
    public static int Ensure(AddressableAssetSettings settings, IEnumerable<string> wavPaths, IEnumerable<string> cuePaths);   // only missing groups/entries; returns changes (0 on a second run)
}
public static class SoundCatalogBuilder
{
    public static SoundCatalogBuildResult Build(IEnumerable<(string cuePath, SoundCue cue)> cues);   // pure: keys, sorted, duplicates (first ordinal path wins, others reported)
    public static bool Write(SoundCatalogBuildResult result);                                         // rewrites SoundCatalog.asset only when keys or cues changed
}
```

- **Cue path** = wav path + `.asset` (`Assets/Audio/effect/ef_fire.wav.asset`). A new cue: `Clips = { AssetReferenceT<AudioClip>(wav GUID) }`, `BaseVolume 1`, `PitchVariation 0`, `Category` from `SoundSettings.FolderRule` by the first sub-folder under `Assets/Audio` (`effect` → Effects, a root wav or any other folder → `DefaultCategory` Units), `Priority 128`, `MaxCopies 4`.
- **Owner edits kept** (FR-1, FR-11): `SoundCueSync` creates only cues that do not exist; it never writes an existing cue. A cue deleted by the owner is made again with defaults on the next sync (the `deleted` list of `OnPostprocessAllAssets` queues its wav, and `Sync Sounds` checks all). A cue whose wav is gone is kept and reported ("cues without a wav"), never deleted.
- **Entries:** each wav gets an entry in `audio`, each cue an entry in `audio-data` (address = project path), only when missing; groups are created with `BundledAssetGroupSchema` + `ContentUpdateGroupSchema` like `RoCatalogAddressables.Ensure`, then `audio` set to `PackSeparately` (D4). Folder entries `Assets/Settings/Audio` and `Assets/Data/Audio` go to `audio-data`.
- **Catalog** rebuilt (on `delayCall`, coalesced) whenever cues were created, deleted or moved: keys from `SoundKey.TryFromAssetPath(cuePath)` (the cue's path stands for its wav's, minus `.wav.asset`), sorted; a duplicate key (two files differing only by case or slash) keeps the ordinal-first path and is listed in the report. BGM never appears (FR-1).

### 4.5 Loading and preload: `ISoundClipLoader`, `AddressablesSoundClipLoader`, `SoundCueTable`, `PreloadHandle`

Satisfies FR-4, FR-11.

```csharp
public enum SoundLoadState : byte { Unloaded, Loading, Ready, Failed }
public interface ISoundClipLoader
{
    void Load(SoundCue cue);                     // starts every clip of the cue; never blocks
    SoundLoadState State(SoundCue cue);          // polled; allocation-free; Ready only while every clip is still loaded (D19)
    AudioClip Clip(SoundCue cue, int index);     // valid when Ready
    void Unload(SoundCue cue);
}
internal sealed class SoundOnDemandList          // FR-4 (6): fixed ring of cue rows, no allocation after construction
{
    public SoundOnDemandList(int capacity);      // SoundSettings.OnDemandCapacity
    public int Count { get; }  public int Capacity { get; }
    public bool Contains(int row);
    public bool Add(int row, out int evicted);   // full → evicts the oldest (returned), then adds; false if already present
    public bool Remove(int row);                 // a cue preloaded later leaves the list
    public void Clear(List<int> evictedInto);    // EndMapScope
}
public interface ISoundClock { double NowSeconds { get; } }   // game: Time.unscaledTimeAsDouble

public enum PreloadScope : byte { Map, Session }
public readonly struct PreloadHandle : IEquatable<PreloadHandle> { internal readonly int Slot, Generation; public bool IsValid => Generation != 0; }
```

- **`AddressablesSoundClipLoader`**: **exactly one handle per clip of a cue, owned by the loader**: per cue an `AsyncOperationHandle<AudioClip>[]` from `Addressables.LoadAssetAsync<AudioClip>(cue.Clips[i].RuntimeKey)` (not `AssetReference.LoadAssetAsync`, which refuses a second load on one reference), made once by `Load` and released once by `Unload`. Requesters never get or release Addressables handles: the reference count is our own (`SoundCueTable`: holds, on-demand entry, playing voices), and the table calls `Load` on the cue's first reason to be loaded and `Unload` when its count reaches 0, never per requester (D19; verified, §6: two loads of one key give two handles on one operation, and releasing one while the other is alive leaves **both** `IsValid()`, so per-requester handles could not tell a released cue from a held one). `Load` on a cue the loader already holds does nothing. `Unload` calls `Addressables.Release` once per stored handle (only if `IsValid()`) and then clears the stored handles (`default`), so the loader's own state, not the handle, says "released"; with `PackSeparately` the wav's bundle and clip memory go with it (D4). A later `Load` makes new handles (the old ones stay invalid, verified). **Every access** to a handle's `Status`, `IsDone` or `Result` is guarded by `IsValid()` first: on an invalid handle they throw (verified, §6). `State` = `Ready` when every handle `IsValid()`, `IsDone` with `Succeeded`, its `Result` is not a destroyed object (Unity `!= null`) **and** `clip.loadState == AudioDataLoadState.Loaded` (`loadInBackground` decodes off the main thread, V14). The loader never assumes `Loaded` at handle completion: it polls `clip.loadState` each `State` call, `Loading` → reports `Loading` (not ready), `Loaded` → counts as ready (measured, §6 V18: with `preloadAudioData = true` a PCM clip is `Loaded` at handle completion, a Vorbis clip `Loading` for up to about 0.02 s); a succeeded clip whose `loadState` is `Unloaded` (what a clip imported with `preloadAudioData = false` shows, V18) gets one `clip.LoadAudioData()` call from the loader (once per load; kept only as a safety net for the engine's own preload, not a second load path; measured: it returns true and the clip is `Loaded` after about 0.29 s for PCM on first load, 0.03 s for Vorbis) and reports `Loading`; `Failed` if any handle failed or a clip's state is `Failed` (one warning per cue per session); `Unloaded` if the loader holds no handles for the cue, a handle is no longer valid, or its clip was destroyed (D19, V15). The handle check plus the destroyed-clip check covers both play mode scripts: in "Use Asset Database" the clip object survives a full release (verified), in a packed build the bundle unload destroys it (not measured; the `== null` check covers it).
- **`SoundCueTable`** (one row per cue seen; `Dictionary<SoundCue, int>` into a row array that grows only at warm-up): `Holds` (preload requests), `OnDemand` (in the on-demand list), `Playing` (all active voices), `Copies` (active fire-and-forget voices, FR-6 (c)), `Always` (in the session set), `State`. A cue loads when it gains its first hold or enters the on-demand list, and unloads when `Holds == 0 && !OnDemand && Playing == 0` (FR-4 (1)); a cue still playing unloads when its last voice ends.
- **Preload** (`ISoundCentre.Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = Map)`): takes a pooled slot, copies the cues into the slot's own `List<int>` of rows (capacity grows at warm-up), adds one hold per distinct cue, and counts `Remaining` = cues not `Ready`. Each frame the centre advances `Loading` rows; when a row turns `Ready` it decrements `Remaining` of the slots that wait on it (each row keeps a small waiting list). `IsDone(h)` reads `Remaining == 0` (no allocation). `WaitAsync(h)` returns an `Awaitable` from an `AwaitableCompletionSource` created on that call and completed when done (allocation at the request only). `Release(h)` removes the holds and invalidates the handle; releasing twice is ignored. Releasing is the requester's job (FR-4 (1)): the centre never releases a request on its own except at `EndMapScope` for `Map` requests; a consumer whose content goes away mid-map (a summoned unit that dies) releases its own handle, and the cues it held that nothing else holds unload (when their last voice ends).
- **Scopes** (FR-4 (2), (4), (5)): a `Map` request belongs to the current map scope; `Session` requests (the settings' always-preload set at boot, and a consumer's resident set such as SPEC-0017's hit cues) live until the centre is disposed. `EndMapScope()` releases every `Map` slot, empties the on-demand list, stops handle-bearing loops (FR-5), and so unloads every cue outside the session set that is not playing; one-shots still playing keep their cue until they end.
- **Play with no preload** (FR-4 (3), (6); D10): a play of a cue that no preload holds and that is not `Ready` puts the cue in the on-demand list (if not already there) and starts its load; the request is parked with a deadline `now + LoadingDelayMs`. Each frame a parked request plays when its cue turns `Ready` before the deadline; past the deadline (or on `Failed`) it is dropped and `Counters.DroppedLoads` rises. Nothing waits synchronously on a loader. A cue held by a preload but not yet `Ready` is parked the same way without entering the list. A parked request is polled with the table's read-only `State(cue)` (D22); when it is resumed, the copy limit is checked again and parked requests of one cue resumed in one frame start one voice (D23); `EndMapScope` drops the parked requests whose cue it unloaded.
- **On-demand list** (FR-4 (6), D10): `SoundOnDemandList`, a ring of `OnDemandCapacity` rows. Adding to a full list evicts the oldest entry first: its `OnDemand` flag clears and it unloads now, or when its last voice ends if a one-shot still plays it (an evicted cue still loading for a parked request unloads and that request is dropped, `DroppedLoads`). Order is by entry (first in, first out); playing a cue already in the list does not move it. A cue in the list that then gets a preload request leaves the list (the request now owns it), so a preloaded cue is never in it; cues of the always-preload set never enter it. `EndMapScope` clears it.
- **Validity on every play** (FR-4 (6), D19): before a voice starts, the flush asks `loader.State(cue)`; a row the table believes `Ready` whose loader reports `Unloaded` (handles released and cleared, a handle invalid, clip destroyed) is reset to `Unloaded` and goes through the no-preload path above (loaded again: load count 2), so a request never plays from a released clip.
- **Clips are never loaded by loading a cue** (FR-11): the cue holds only `AssetReferenceT`s; V12 checks that the `audio-data` bundle has no dependency on `audio` bundles (Addressables "Check Bundle Dupe Dependencies" analyse rule plus the build layout report).

### 4.6 Centre: `ISoundCentre`, `SoundCentre`, `SoundSystem`, `SoundCentreDriver`

Satisfies FR-4, FR-5, FR-6, FR-9, FR-10, FR-11, FR-12.

```csharp
public readonly struct SoundHandle : IEquatable<SoundHandle> { internal readonly int Slot, Generation; public bool IsValid => Generation != 0; }

public interface ISoundCentre : ISoundLookup
{
    // Fire and forget (FR-5): one-shots, no handle; merged per frame and limited by the cue's copies (FR-6 (b), (c)).
    void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f);
    void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f);
    void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f);
    // Handle-bearing (FR-5): loops or sounds the caller must stop; never merged, not counted in the cue's copies. No consumer today.
    SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f);
    SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f);
    SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f);
    void Stop(SoundHandle handle);
    bool IsPlaying(SoundHandle handle);
    PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map);
    bool IsDone(PreloadHandle handle);
    Awaitable WaitAsync(PreloadHandle handle);
    void Release(PreloadHandle handle);
}

public sealed class SoundCentre : ISoundCentre, IDisposable
{
    public SoundCentre(SoundSettings settings, ISoundClipLoader loader, ISoundMixerLevels mixers, ISoundClock clock, Transform root, int randomSeed = 0);
    public ISoundListenerSource Listener { get; set; }        // null: listener at the origin, yaw 0
    public float MasterVolume { get; }  public void SetMasterVolume(float v);              // stored, clamped 0..1, written to the master mixer
    public float VolumeOf(SoundCategory c); public void SetCategoryVolume(SoundCategory c, float v);   // stored, written to that category's mixer only
    public AudioMixerGroup MasterGroup { get; }               // Master.mixer's Master group; SPEC-0016 may route music here
    public event Action VolumesChanged;
    public void EndMapScope();
    public void Tick();                                       // the driver calls it once per frame
    public SoundCounters Counters { get; }                    // DroppedLoads, DroppedCopies, DroppedSilent, DroppedZeroVolume, DroppedMuted, LoadFailures
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void FillDebug(List<SoundDebugInfo> into);
    public bool SetSpatialOverride(in SoundSpatialData data); // session only; validated; the whole spatial data in force: distances, FallOff, BlendShape, CellSize (FR-8)
    public SoundSpatialData SpatialInForce { get; }           // the override if set, else the settings' (validated) data; the dev commands edit a copy of it
    public void ClearSpatialOverride();
#endif
}

[AutoStaticsCleanup] public static class SoundSystem
{
    public static ISoundCentre Centre { get; }                // never null: an empty centre until boot completes
    internal static SoundCentre Game { get; }
}
```

- **Boot** (`SoundSystem`, `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`): creates the hidden `DontDestroyOnLoad` root `[Uninarok Audio]` with `SoundCentreDriver` (`[DefaultExecutionOrder(960)]`, after `WorldBootstrap` 10, `RoCamera` 50, `CinemachineBrain` 100, `UnitSystemDriver` 900, `EffectSystemDriver` 950) and the listener child (`AudioListener`, §4.8). It loads `SoundSettings` by its address with `Addressables.LoadAssetAsync(...).WaitForCompletion()` (one small local bundle, before the first scene; D8), builds the centre (with `AudioMixerLevels` over `MasterMixer` and the categories' mixers), writes the default master and category volumes to the mixers on its first `Tick` (at run time, once the mixers are loaded: `SetFloat` returns false in edit mode, verified in the editor, §6; never from `Awake` or an editor step, and nothing writes the volumes into the mixer assets), and issues the `Session` preload of `AlwaysPreload` (asynchronous). A missing settings asset logs one warning and leaves an empty centre (resolves nothing, plays nothing, logs no error). So a UI cue plays at the title screen with no map (FR-5).
- **Fire-and-forget request** (`PlayAt`/`PlayOn`/`PlayUi`): `cue == null` → nothing. Otherwise the request (cue, category = argument or `cue.Category`, place kind, position or transform, volume scale) goes into `SoundRequestBuffer`, a preallocated array keyed by cue (`Dictionary<SoundCue, int>` cleared each frame, no allocation after warm-up). A second request for the same cue in the same frame merges (FR-6 (b)): volume = the higher given volume; place = the one nearest the listener (ground distance; a UI place counts as distance 0). Nothing is returned, so no caller can stop a one-shot (D18).
- **Handle-bearing request** (`StartAt`/`StartOn`/`StartUi`): `cue == null` → invalid handle. Otherwise a voice slot is reserved and its handle returned at once; the request goes into a separate preallocated list of the buffer, flushed in the same pass but never merged and never subject to the copy limit (FR-6 (b), (c)). `Stop` on a handle still in the buffer cancels it; `Stop` on a playing one stops and pools its source; `IsPlaying` is false for a dropped, stopped or finished one. Handle-bearing loops stop at `EndMapScope` (FR-5). No consumer of this spec uses them (spec §3).
- **Flush** (in `Tick`, after placing the listener), per merged fire-and-forget request and per handle-bearing request:
  1. given volume `g = clamp01(cue.BaseVolume) × clamp01(volume)` (FR-5: cue base × request; master and category are the mixers'); `g == 0` → drop, `DroppedZeroVolume`.
  2. stored master volume or the stored volume of the request's category is 0 (our values, never read from a mixer) → drop, `DroppedMuted` (FR-6 (d)).
  3. 3D place: ground distance (x, z) from the listener ≥ `SilentCells × CellSize` → drop, `DroppedSilent` (FR-6 (d)).
  4. fire and forget only: `Copies(cue) ≥ cue.MaxCopies` → drop, `DroppedCopies` (FR-6 (c)).
  5. `loader.State(cue)` is `Ready` (checked on this play, §4.5 validity) → start a voice; else the FR-4 (3) path (§4.5).
- **Start a voice:** `ObjectPool<AudioSource>.Get()` from the 3D or UI pool; set `outputAudioMixerGroup = category.Output` (FR-5 routing; set per play because pooled sources serve every category, a field write), `clip` (clip index `random.Next(count)`), `volume = g`, `pitch = 1 + random in [−PitchVariation, +PitchVariation]` (FR-11), `priority = SoundPriority.Of(...)` (§4.7), `loop` (handle-bearing only; one-shots never loop), `transform.position` (3D: x, 0, z, §4.8); `Play()`. Nothing else is set per play: the 3D configuration lives on the pooled source (§4.8). The voice record (slot, generation, cue row, category, place, unit transform, given volume, start time, end time = start + clip.length / pitch for a one-shot) goes into a preallocated active array.
- **Per frame after the flush:** parked requests (§4.5); followed voices: if the unit transform is destroyed or `!activeInHierarchy` the voice stops following and stays where it is (FR-5), else its position is set to the unit's (x, 0, z); one-shots past their end time (the clock's time, so it holds with audio disabled and for virtual voices: a virtual voice keeps running and resumes, not restarted, when the engine makes it real again, verified §6 V8, so its end time does not move) are stopped and returned to the pool, `Playing` (and `Copies` for fire and forget) decremented, the cue unloaded if no hold remains and it is not in the on-demand list. Nothing else runs per frame (FR-9).
- **Volumes** (FR-5, FR-12): runtime master and per-category values start from the settings' defaults; `SetMasterVolume(v)` stores `v` and calls `mixers.Set(MasterMixer, MasterVolumeParameter, SoundMixerLevel.ToDecibels(v))`; `SetCategoryVolume(c, v)` stores `v` and sets only `c.Output.audioMixer`'s `c.VolumeParameter` the same way; then `VolumesChanged` is raised. Active voices are not touched: the mixers apply the change to everything already playing. An unknown category volume is 1.
- **Pools** (FR-6 (e)): two `UnityEngine.Pool.ObjectPool<AudioSource>` (`createFunc` = `Object.Instantiate(prefab, root)`, + spatial configuration for the 3D pool only (the UI prefab stays at spatial blend 0 with no custom curve), `actionOnGet`/`actionOnRelease` enable/disable the GameObject, `collectionCheck: false`, `maxSize` 512 / 32); warmed at boot by `Warm3D`/`WarmUi` gets and releases. After warm-up a play creates nothing unless more voices than ever before are active at once.
- **Errors:** no exception escapes `Tick` for expected conditions; a destroyed pooled source (scene teardown) is replaced through the pool with one warning.
- **Profiler markers:** `Sound.Tick`, `Sound.Flush`, `Sound.Follow` (FR-9).

### 4.7 Mixer levels and priority: `SoundMixerLevel`, `ISoundMixerLevels`, `SoundPriority`

Satisfies FR-5, FR-6, FR-8, FR-12.

```csharp
public static class SoundMixerLevel
{
    public const float SilentDecibels = -80f;                 // the mixer's floor
    public static float ToDecibels(float volume);             // ≤ 0 → -80; else max(-80, 20·log10(min(volume, 1))); 1 → 0 dB, 0.5 → -6.02 dB
}
public interface ISoundMixerLevels { bool Set(AudioMixer mixer, string exposedParameter, float decibels); }   // false: parameter not exposed
public sealed class AudioMixerLevels : ISoundMixerLevels { /* mixer.SetFloat; one warning per parameter on false */ }
public static class SoundPriority
{
    public static int Of(in SoundPriorityRule rule, int cuePriority, bool ui, bool ownCharacter);
    // ui → rule.UiPriority; ownCharacter → clamp(cuePriority − OwnCharacterBoost, MostImportantNonUi, 256);
    // otherwise clamp(cuePriority, MostImportantNonUi, 256)
}
```

- **Mixer layout** (D2): four mixer assets. `Master.mixer` has one Master group with the exposed `MasterVolume` (attenuation, dB). `Effects.mixer`, `Units.mixer`, `Ui.mixer` each have a Master group with their exposed category volume, and each mixer's own output (`AudioMixer.outputAudioMixerGroup`, the engine's "routing target", set in the Audio Mixer window and saved in the asset) is `Master.mixer`'s Master group. A source routed to `Units.mixer` is so heard at units × master. A category a consumer adds brings its own mixer routed the same way. The chain across separate assets works in editor play mode and the routing persists after save and reimport (§6 "Verified in the editor": master −20 dB → ×0.1, effects −20 dB → ×0.1, both → ×0.01), and it works in a development player build (Windows x64; §6 V16: routing kept, `SetFloat` true at run time, effects −20 dB → ×0.1, master −20 dB → ×0.1, both → −40 dB, −80 dB silent). Only the mixers loaded through Addressables in a player is not measured (the probe's mixers were referenced by its scene): a low residual risk the owner's acceptance of the first development build (task T11.9) covers by observation; the one-asset fallback of D2 is decided only if that fails.
- **Creating the four mixer assets** (D20): the engine has no public API to create a mixer or expose a parameter. The task that adds them runs a one-off editor script through Unity-MCP, not committed: `AudioMixerController.CreateMixerControllerAtPath(path)` (internal, by reflection) per asset; for the Master group's volume an `AudioGroupParameterPath` passed to `AudioMixerController.AddExposedParameter`, then the exposed name set through a `SerializedObject` on `m_ExposedParameters[i].name` (`MasterVolume`, `EffectsVolume`, `UnitsVolume`, `UiVolume`); each category mixer's `outputAudioMixerGroup` (public setter) set to `Master.mixer`'s Master group; `AssetDatabase.SaveAssets`. These calls worked in 6000.7.0b7 (§6). If any of them fails on the editor in use, the owner creates the same assets by hand in the Audio Mixer window (the fallback, same result). The committed assets are what `SoundMixerRoutingTests` check, whichever way they were made.
- **Mapping** (FR-5, FR-12): data volumes are 0..1, the mixer parameters are attenuation in dB; `ToDecibels` is the one mapping, 0 = silent (−80 dB). Nothing in the runtime reads a mixer back (`GetFloat` is never used): FR-6 (d) checks our stored values, and the debug list shows the stored values and the dB written.
- **Offline** the centre takes `FakeSoundMixerLevels` (records mixer, parameter, dB); the game passes `AudioMixerLevels`. So the mapping and "setting units writes only the units mixer" are tested without audio (FR-10). `AudioMixerLevels` itself cannot be tested offline: `AudioMixer.SetFloat` and `GetFloat` return false in edit mode (§6), so its test is an editor PlayMode test (`AudioMixerLevelsPlayTests`).
- "UI" = a request made with `PlayUi`/`StartUi` (place UI, D12). "Own character" = `PlayOn`/`StartOn` whose transform is `Listener.OwnCharacter` (the centre knows that unit through its listener source; the request carries no field). A sound placed with `PlayAt` is never raised, even at the own character's cell (FR-6 (a): no directed sounds).
- With the defaults, a cue of priority 128 on the own character gets 64, on a monster 128; a cue of priority 30 on the own character gets 1, still below UI's 0 (FR-6 acceptance).
- The engine honours these numbers with the project's 32 real / 512 virtual voices (verified, §6 V8, V9): of 64 looping sources exactly 32 are real, the 32 lowest priority numbers; priority 0 and 64 stayed real and audible among sources of priority 100..255; at equal priority the nearest (most audible) are real.
- Spatial attenuation is **not** part of the given volume; the engine applies it.

### 4.8 Spatial: `SoundSpatial`, `SoundSpatialCurves`, `SoundSourceConfig`, listener

Satisfies FR-7, FR-9, FR-12.

```csharp
public sealed class SoundSpatialCurves
{
    public float MinDistance, MaxDistance;     // engine units
    public AnimationCurve Rolloff, Blend;      // x = distance / MaxDistance (engine convention, verified §6); Blend y 0 (2D) .. 1 (3D)
}
public static class SoundSpatial
{
    public static bool Validate(in SoundSpatialData d, out string reason);           // radius < full pan ≤ silent, all > 0, CellSize > 0
    public static SoundSpatialData OrDefaults(in SoundSpatialData d);                // invalid → one warning, Default
    public static SoundSpatialCurves Build(in SoundSpatialData d);                   // allocates; called only on load or change
    public static float VolumeAt(SoundSpatialCurves c, float distanceUnits);         // for tests and the debug list only
    public static float BlendAt(SoundSpatialCurves c, float distanceUnits);          // idem
}
public static class SoundSourceConfig { public static void Apply(AudioSource source, SoundSpatialCurves c); }   // MinDistance, MaxDistance, SetCustomCurve(CustomRolloff / SpatialBlend)
public interface ISoundListenerSource
{
    bool TryGetOwnGround(out Vector3 position);   // own character's ground position
    Vector3 CameraFocus { get; }                   // RoCamera.Target
    float CameraYaw { get; }                       // RoCamera.Yaw, degrees, 0 = +Z
    Transform OwnCharacter { get; }                // for the priority rule
}
public static class SoundListenerRule { public static Pose Pose(ISoundListenerSource s); }   // (x, 0, z) of own or focus; rotation Euler(0, yaw, 0)
```

**Mapping of the spec's distances to the engine's 3D Sound Settings** (r = both-ears radius, p = full-pan distance, s = silent distance, all × `CellSize`; defaults r 2.5 u, p 8 u, s 10 u):

| Spec (FR-7) | AudioSource property | Value built | Verify |
|---|---|---|---|
| a place or unit is 3D (pan and fall-off by the engine) | `SetCustomCurve(AudioSourceCurveType.SpatialBlend, …)` on the 3D prefab's sources | the curve of the next two rows; `spatialBlend` property 1 on the prefab (unused while the custom curve is set) | verified (§6) |
| UI fully 2D | `spatialBlend` | 0 (UI prefab, no custom curve) | — |
| centred in both ears inside r | same spatial blend curve | (0, 0), (r/s, 0) | verified: pan 0.00 at 5 cells (§6) |
| rising to one ear at p, one ear beyond | same spatial blend curve | `BlendShape` keys remapped from [0, 1] to [r/s, p/s] (tangents scaled by s / (p − r)), first key forced to (r/s, 0), last to (p/s, 1); then (1, 1) | verified with defaults 5/16/20 and a linear shape: pan 0.14 at 8, 0.35 at 10, 0.76 at 13, 1.00 at 16 cells (§6); feel between r and p by ear (V1) |
| both-ears radius = full volume | the rolloff curve below, flat (1) to r/s; `minDistance` set to r anyway | r | verified: with `Custom` rolloff `minDistance` does not change the level (right ear 0.1577 / 0.1566 / 0.1569 for `minDistance` 1 / 5 / 10 at 10 cells, §6); the curve alone decides, `minDistance` only matters for non-custom modes |
| silent distance, volume zero | `maxDistance` | s | verified (§6) |
| fall-off between r and s | `rolloffMode = Custom`, `SetCustomCurve(CustomRolloff, …)` | keys: (0, 1), (r/s, 1), then the settings' `FallOff` keys remapped from [0, 1] to [r/s, 1] (tangents scaled by 1 / (1 − r/s)), last key forced to (1, 0) | verified: x is distance / max distance, level 0.0012 at 19.5 cells and 0 at 21 (§6); heard level while the blend is below 1: measured within about 0 to 17 % of the curve alone (§6, V17), accepted (R13) |
| spread | `spread` | 0 (prefab; never set by code) | verified: no effect on a mono clip (§6) |
| no doppler | `dopplerLevel` | 0 (prefab) | — |
| no reverb zones | `reverbZoneMix` 0, `bypassReverbZones` true (prefab) | — | — |

With the defaults (cell size 0.5): r/s = 0.25, p/s = 0.8; the blend curve is (0, 0), (0.25, 0), linear to (0.8, 1), (1, 1).

- **Prefabs** hold only the fixed engine settings (`playOnAwake` false, `spatialBlend`, `spread` 0, `dopplerLevel`, `rolloffMode = Custom`, reverb off, `priority` 128 placeholder); the distances and the two curves (rolloff, spatial blend) come from `SoundSettings` through `SoundSourceConfig.Apply`, called **once** when the pool creates a source and **once per source** when the settings (or the dev override) change, idle and playing sources alike (D6). Never per play, never per frame (FR-7 (3)).
- **Validation** (FR-7 (5), FR-12): `r < p ≤ s`, all positive, `CellSize > 0`; otherwise `OrDefaults` logs one warning and the defaults are used. A radius of 18 with full pan 16 is refused.
- **Height** (spec §3, D13): the listener and every 3D source live at y = 0 in audio space: positions passed in are flattened to (x, 0, z), followed units are copied as (x, 0, z) each frame, and the listener is placed at (x, 0, z). So the engine's distance is the ground distance, and terrain height never changes volume or pan. The flattening is required, not cosmetic: a source at height +8 above the listener plane at 10 cells pans 0.51 instead of 0.35 and is quieter (§6, V4).
- **Listener** (FR-7 (1), (6)): the scene's one `AudioListener` is the centre's (child of `[Uninarok Audio]`; the camera rig carries none, §7), posed each `Tick` from `SoundListenerRule.Pose` on the own character: its ground position (x, 0, z), and while there is no own character the camera's focus point (`RoCamera.Target`), so it follows the focus; rotation `Quaternion.Euler(0, CameraYaw, 0)`: the camera's yaw only, its up always `Vector3.up` whatever the camera's tilt (no pitch or roll ever reaches it). A yaw of 180° swaps the sides and sources straight ahead or behind stay centred (§6); a 45° listener pitch did not change the lateral pan in the measurement, but up = world up is kept as FR-7 (1) states it, so no camera state can reach the listener's pitch. Without a source (title screen) it stays at the origin with yaw 0; UI sounds are 2D and unaffected.

### 4.9 World glue: `WorldSoundBinding`

Satisfies FR-4, FR-5, FR-7.

- `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` finds `WorldBootstrap` (as `WorldDevTools.Boot`) and attaches a `WorldSoundBinding` component to its GameObject (no scene edit, D14). It implements `ISoundListenerSource`: own transform from `world.Presenter.ViewOf(world.Session.Model.OwnId)` (cached per frame, refreshed when the presenter's own view changes), `CameraFocus = world.CameraRig.Target`, `CameraYaw = world.CameraRig.Yaw`. It sets `SoundSystem.Game.Listener = this` and clears it on destroy.
- **Map change:** `world.MapChanged += map => { if (map == null) centre.EndMapScope(); }`. `WorldBootstrap.LeaveMap` raises `MapChanged(null)` before any new map loads (warp, map-server move, disconnect), so preloads made while the next map loads land in the new scope. The first entry from the title raises no null event: requests made at the title (only UI and session sounds in practice) live until the first leave.
- **Cell size check:** on `MapChanged(map != null)`, if `map.CellSize` differs from the centre's `CellSize`, one warning per session (the settings value stays in force: it is data, FR-7 (4); V7).

### 4.10 Dev tools: commands, F8 list, synthetic load

Satisfies FR-8, FR-9.

- **Normative reference:** the syntax of every command and the F8 key is `docs/devtools-commands.md` (shared by all specs; section 1.6 and the F8 row), updated in the same task as the code (T10.3 for the commands, T10.4 for the key). The text below is the design; where the two differ, fix the one that is wrong in that task.
- `SoundDevCommands.Register(DevCommandLine line, WorldBootstrap world)` from `WorldDevTools.Attach`. Parsing is pure and test-first (`SoundCommand.TryParse`, from the end as `EffectCommand`: two trailing integers are a cell, the rest is the name, quotes allowed):
  - `/sound <name>` → `TryResolve` then `PlayOn(own transform)`; `/sound <name> <x> <y>` → `PlayAt(world.Map.CellCenter(x, y))`; messages: unknown name (also the FR-3 warning), no character, no map, outside the map, "playing <key> (priority n)".
  - `/volume <category|master> <0..1>` → `SetCategoryVolume` / `SetMasterVolume`: sets that mixer's volume for the session (the asset is not written).
  - Live spatial edits (FR-8: the FR-7 distances, the spatial-blend shape and the fall-off curve, for the session, the settings asset never written): `/soundrange <radius> <fullpan> <silent>`, `/soundfalloff linear|<x:y> <x:y> …` and `/soundblend linear|<x:y> <x:y> …` each take a copy of `SpatialInForce`, replace only their part (the three distances, `FallOff`, `BlendShape`), and pass it to `SetSpatialOverride` (validated; refused with the reason, the data in force kept); so edits accumulate in one override. `/soundrange reset` → `ClearSpatialOverride` (back to the settings' distances, fall-off and blend shape). Shape arguments (both commands, one parser `SoundCommand.TryParseShape`): `linear` = keys (0, 0) to (1, 1) for the blend and (0, 1) to (1, 0) for the fall-off; otherwise at least two `x:y` points, x in [0, 1] strictly increasing, y in [0, 1], keys with linear tangents; anything else is refused with the reason. The build still forces the end keys (§4.8), so a shape whose ends differ is accepted and shown with its forced ends. An edit rebuilds the rolloff and spatial blend curves once and re-applies them to every pooled 3D source, playing ones included (FR-7 (3), FR-8, D6).
  - `/soundpreload <name> …` and `/soundrelease` (the handles the dev tools opened; spec §5 hook); `/soundload on|off` (FR-9).
- **`SoundDebugView`** (F8; F9 to F11 are taken; canvas text rebuilt 4 times a second like `EffectDebugView`) reads `SoundCentre.FillDebug`: per voice cue name, category, place (point, unit name, UI), ground distance in cells, given volume, `VolumeAt`/`BlendAt` at that distance on the curves in force (the dev override's when one is set, so a `/soundrange`, `/soundfalloff` or `/soundblend` edit shows at once), the source's `minDistance`, `maxDistance`, `rolloffMode`, spatial blend value read back from `GetCustomCurve(SpatialBlend)` at that distance, `priority`, `isVirtual` where the engine exposes it, fire and forget or handle, age; then the counters, open preload requests (scope, cue count, done), loaded cues, the on-demand list (entries oldest first, fill n / capacity), the master and category volumes (stored value and the dB written to each mixer), and resident sound memory (`Profiler.GetRuntimeMemorySizeLong` per loaded clip; available in editor and development builds).
- **`SoundLoadDriver`** (FR-9): `on` creates 300 hidden transforms moving on circles around the own character (no unit or sprite) and, each frame, 64 requests mixing `PlayAt` and `PlayOn` of a fixed cue list (preloaded first); `off` destroys them. Its own work is outside the `Sound.*` markers.
- Release builds: `Uninarok.World.Dev` does not exist and the runtime's dev members are compiled out; `AudioArchitectureTests` checks that the runtime assembly's public surface has no `FillDebug`/`SetSpatialOverride`/`SpatialInForce` under the release define (reflection over a build with `DEVELOPMENT_BUILD` off is a manual check, T-list).

### 4.11 Fake centre and test helpers: `Uninarok.Audio.Testing`

Satisfies FR-10.

```csharp
public enum SoundCallKind : byte { PlayAt, PlayOn, PlayUi, StartAt, StartOn, StartUi, Stop, Preload, Release }
public readonly struct SoundCall
{
    public readonly SoundCallKind Kind; public readonly SoundCue Cue; public readonly SoundCategory Category;   // category resolved (argument or cue's)
    public readonly Vector3 Position; public readonly Transform Unit; public readonly float Volume;
    public readonly bool HasHandle, Loop; public readonly SoundHandle Handle;   // HasHandle: a Start* call (and its Stop); Play* calls are fire and forget
    public readonly PreloadHandle Preload; public readonly PreloadScope Scope; public readonly SoundCue[] Cues;   // Preload: copy of the set
}
public sealed class FakeSoundCentre : ISoundCentre
{
    public readonly List<SoundCall> Calls = new List<SoundCall>();       // in order
    public readonly Dictionary<string, SoundCue> Names = new Dictionary<string, SoundCue>(SoundKey.Comparer);   // the test's table
    public bool PreloadsDone = true;                                     // IsDone answer; WaitAsync completes when true
    public void Clear();
}
public sealed class FakeSoundClipLoader : ISoundClipLoader { public void SetDelay(SoundCue cue, double seconds); public int LoadCount(SoundCue cue); public int UnloadCount(SoundCue cue); }   // with ManualSoundClock; clips from AudioClip.Create
public sealed class ManualSoundClock : ISoundClock { public double NowSeconds { get; set; } }
public sealed class FakeSoundMixerLevels : ISoundMixerLevels { public readonly List<(AudioMixer mixer, string parameter, float decibels)> Sets; }   // records, in order; answers true
```

- The fake plays nothing, loads nothing and needs no audio, scene or clip; it lives in an editor-only assembly so no consumer runtime code can reference it. Consumer test assemblies (SPEC-0014, 0015, 0017) add `Uninarok.Audio.Testing` to their references.

## 5. Threading and lifecycle

Satisfies FR-4, FR-9, FR-10.

- Main thread only. Addressables completions arrive on the main thread; the centre polls `State` instead of using callbacks (no per-frame delegate allocation). Clip decoding is the engine's (`loadInBackground`).
- Frame order: consumers request during `Update`/`LateUpdate` (≤ 950) → `SoundCentreDriver.LateUpdate` (960): listener pose, flush, parked loads, follow, end one-shots. A request made after 960 (IMGUI, the dev command line's `OnGUI`) is flushed in the next frame.
- Lifetimes: the centre, pools and listener live under one `DontDestroyOnLoad` root from boot to quit; `SoundSystem` statics reset with `[AutoStaticsCleanup]` (entering play mode with domain reload off); `Dispose` stops every voice, releases every handle and loader handle. Map scope: §4.5, §4.9.
- Editor: the postprocessor runs inside Unity's import; cue creation, entries and the catalog rebuild run on `EditorApplication.delayCall`, batched, outside the import callback.
- No audio device / audio disabled: sources are created, configured and routed to their mixer group, `Play()` is a no-op for the engine, end times come from our clock, mixer writes go through `ISoundMixerLevels` (a `false` from `SetFloat` gives one warning per parameter, never an error), nothing logs an error (V10, FR-10).

## 6. Test plan

Satisfies FR-1 to FR-12. EditMode NUnit unless marked PlayMode. `NeedsData` = needs owner-placed wavs under `Assets/Audio` (ignored with a message otherwise). Import tests use synthetic wavs written by `WavFixture` into a temporary `Assets/Audio/__soundtests/` folder deleted in `TearDown`.

| Test class | FR | Checks | Data |
|---|---|---|---|
| `SoundKeyTests` | 3 | `poring_attack.wav`, `PORING_ATTACK`, `\poring_attack.WAV` equal; `effect\` + name equals `Effect/<name>`; Korean name round trip; `TryFromAssetPath` for root, sub-folder, BGM (false), outside the root (false); 1,000 lookups through `SoundCatalog.TryResolve` allocate 0 B (`GC.GetAllocatedBytesForCurrentThread`) | — |
| `SoundCatalogBuilderTests` | 1, 3 | keys sorted; duplicate key → first ordinal path wins, the other reported; BGM never present; rewrite only on change | — |
| `SoundCatalogLookupTests` | 3 | `spore_move.wav` asked 50 times → one warning (`LogAssert`), no cue, one `MissingNameRecorded`, one line in the Library file; editor lookup with no scene open returns a cue that a temp asset serializes and still references after a domain reload (`[UnityTest]`, `WaitForDomainReload`) | — |
| `SoundImportRuleTests` | 2 | `Choose` at 0.99 s / 1.0 s; `Apply` sets mono, preserve rate, PCM + decompress on load for Short, Vorbis + compressed in memory for Long, never streaming, `preloadAudioData = true` (set and read through the sample settings, not the obsolete importer property) and `loadInBackground` true | — |
| `SoundImportPostprocessTests` | 1, 2 | a dropped synthetic wav gets the FR-2 settings (`preloadAudioData` true read through the sample settings), a cue with defaults (category by folder), an `audio` entry and a catalog key, by itself; a hand-changed load type is put back on re-import; owner-edited `BaseVolume` survives a re-import and `SoundCueSync.Run()`; a deleted cue is made again with defaults; a corrupt `.wav` is listed once and the rest completes; a file under `Assets/Audio/BGM/__soundtests/` gets no cue, entry or key; changing the threshold moves a 1.5 s fixture between buckets | — |
| `SoundCuePlanTests` | 1 | make only missing; keep existing; orphans listed; ordinal order | — |
| `SoundImportReportTests` | 1, 2 | counts per folder, cues made and kept, size before and after, bucket counts and memory, unreadable/unsupported once each, cues without a wav, missing names once; same state → same text | — |
| `SoundAddressablesTests` | 1 | `Ensure` creates the two groups and missing entries; second run 0 changes; `audio` is `PackSeparately`, local, included in build | — |
| `SoundPreloadTests` (fake loader, manual clock) | 4 | two requests on one cue load it once; releasing one keeps it, both unload it; `IsDone` only after the last cue; polling `IsDone` 1,000 times allocates 0 B; preloaded cue plays in the frame asked; un-preloaded 50 ms load plays, 200 ms dropped and `DroppedLoads` +1; no synchronous wait (loader never asked to complete); `EndMapScope` leaves only the session set (not reloaded: `LoadCount` 1) and playing one-shots, which unload when they end, and the on-demand list empty; `WaitAsync` completes; on-demand list of 3 (`OnDemandCapacity` 3): a 4th cue played without preload unloads the oldest on-demand cue, a 5th the next; the oldest asked again after its unload loads again (`LoadCount` 2) and plays within the delay, never from a released clip; an evicted cue still playing a one-shot unloads only when it ends; a preloaded cue never enters the list, and a listed cue that gets preloaded leaves it; a loader reporting a `Ready` cue as `Unloaded` (released behind the table's back) makes the next play reload it; a "summoned unit" preload released mid-map unloads the cues it held that no other request holds and keeps a cue shared with another request | — |
| `SoundCentrePlayTests` (fake mixer levels) | 5, 6, 11, 12 | given volume per request kind = cue base × request (no master, category or spatial factor); each source's `outputAudioMixerGroup` is its category's `Output` (argument or cue's); UI source `spatialBlend` 0, place/unit 1 at (x, 0, z), unit moved → source moved, unit deactivated → source stays; base 0.5 → given half; `SetCategoryVolume(units, v)` writes `ToDecibels(v)` to the units parameter and no other, `SetMasterVolume` only the master; stored master 0 → no source for any request, `DroppedMuted` +1; units 0 → a units request takes no source and an effects request does; UI cue with no listener source and no map plays; fire-and-forget calls return nothing (`void`, compile-time); a handle-bearing loop stops on its handle and on `EndMapScope`; two `StartAt` of one cue in a frame each get a source and do not count toward its copies; priority: UI 0, `PlayOn` the own character 64 vs monster 128, `PlayAt` at the own character's position not raised, own near the top stays ≥ 1, rule edit changes values; 30 fire-and-forget requests in a frame → one source at the nearest place; 5th fire-and-forget copy of a max-4 cue dropped and counted; 25 cells away → no source; 3 clips × 30 plays (seed) use all three; pitch ±0.05 within [0.95, 1.05]; settings default units volume 0.5 → units parameter set to `ToDecibels(0.5)` at start; on-demand list size 2 → a 3rd cue unloads the oldest; delay 300 ms lets the 200 ms load play; removing a cue from `AlwaysPreload` leaves it unloaded at start | — |
| `SoundMixerLevelTests` | 5, 10, 12 | `ToDecibels`: 0 → −80, negative → −80, 1 → 0, 0.5 → −6.02 (±0.01), 0.0001 → −80, above 1 → 0; monotonic over 0..1 | — |
| `SoundMixerRoutingTests` | 5, 10 | the shipped assets: `Effects`, `Units`, `Ui` categories each have an `Output` whose `audioMixer` exposes their `VolumeParameter`; each category mixer's `outputAudioMixerGroup` is `Master.mixer`'s Master group; `Master.mixer` exposes `MasterVolume`; a source the centre starts (fake loader, real settings) has `outputAudioMixerGroup` equal to its category's `Output` | — |
| `AudioMixerLevelsPlayTests` (PlayMode, editor) | 5, 12 | with the shipped mixers loaded at run time: `AudioMixerLevels.Set` returns true for `MasterVolume`, `EffectsVolume`, `UnitsVolume`, `UiVolume`, and the test (not the runtime) reads each value back with `GetFloat` equal to the dB written; an unknown parameter returns false with one warning; the centre's first `Tick` writes the settings' default volumes (units 0.5 → −6.02 dB read back). Edit mode cannot cover this (`SetFloat`/`GetFloat` return false there, §6) | — |
| `RoCameraRigListenerTests` (CameraRig EditMode) | 7 | `RoCameraRig.Create` builds a rig with no `AudioListener` in its hierarchy; `RoCameraRig.prefab` has none | — |
| `SoundListenerPlayTests` (PlayMode, World) | 7 | after boot and with the camera rig in the scene, `FindObjectsByType<AudioListener>(FindObjectsInactive.Include)` returns exactly one, the centre's; posed at the own character's (x, 0, z) with the camera yaw and `up == Vector3.up` for camera tilts 30° and 60° | — |
| `SoundPoolTests` | 6 | 1,000 plays in turn after warm-up instantiate nothing (pool `CountAll` stable) | — |
| `SoundSpatialTests` | 7, 8, 12 | with defaults: volume 1 and spatial blend 0 from 0 to 5 cells, blend rising between 5 and 16 (0.5 at 10.5 cells with the linear shape), blend 1 at 16 cells and beyond, volume decreasing from 5 to 20 and 0 at 20; built blend keys (0, 0), (0.25, 0), (0.8, 1), (1, 1); `MinDistance` 2.5, `MaxDistance` 10 at cell size 0.5; full pan 15 and 17, another fall-off, another blend shape, cell size 1 change the curves (a data differing only in `BlendShape` changes only the blend curve, one differing only in `FallOff` only the rolloff: the settings and the dev override go through the same `Build`); with a dev override set, `SpatialInForce` returns it and `ClearSpatialOverride` returns the settings' data, and an invalid override is refused with the data in force kept; radius 18 / full pan 16 refused with one warning, defaults kept; `Apply` on a 3D pool source sets min, max, custom rolloff and spatial blend curves that read back equal, and leaves `spread` 0; a UI pool source gets no custom curve | — |
| `SoundListenerRuleTests` | 7 | own ground position with yaw only (pitch of a given camera ignored, y = 0, pose up = `Vector3.up` for any tilt); camera focus when there is no own character, following the focus as it moves | — |
| `FakeSoundCentreSampleTests` | 10 | a sample consumer plays a cue on a unit and preloads a set: the fake records (cue, place, category) and the preload and its release, in order, with no audio, scene or clip | — |
| `SoundAudioDisabledTests` | 10 | the centre boots, plays, preloads and ends one-shots with `LogAssert.NoUnexpectedReceived`; run once with Project Settings › Audio › Disable Unity Audio on (manual setup of the run, evidence) | — |
| `AudioArchitectureTests` | 8, 10 | `Uninarok.Audio` references no World, Units, CameraRig, Effects or editor assembly; `Uninarok.Audio.Testing` and `.Editor` are editor only; no own pan code (no use of `panStereo` in the runtime) and no mixer read-back (no `AudioMixer.GetFloat` in the runtime); the RoImport hook test still passes (no hook in RoImport assemblies) | — |
| `SoundCommandParseTests` (World EditMode) | 8 | `/sound a.wav`, `/sound "a b.wav" 10 20`, `/volume units 0`, `/volume master 0.5`, bad values, `/soundrange 5 10 20`, `/soundrange reset`, `/soundfalloff 0:1 1:0`, `/soundfalloff linear`, `/soundblend linear`, `/soundblend 0:0 0.3:0.7 1:1`; refused shapes (one point, x not increasing, x or y outside [0, 1], not a number) with the reason | — |
| `SoundDevPlayTests` (PlayMode, World) | 8 | `/sound` at a cell 10 to the right shows in `FillDebug` with distance, curve values, source settings and priority; `/volume units 0` writes −80 dB to the units mixer only and a units request then takes no source; `/soundrange 5 10 20` makes `BlendAt(10 cells)` 1 at once, read back from the playing source's `GetCustomCurve(SpatialBlend)`; `/soundrange reset` restores the settings' curves on the same source; then, with the default distances and linear shapes, `/soundblend 0:0 0.3:0.7 1:1` changes the playing source's blend at 8.3 cells (shape x 0.3) from 0.3 to 0.7 and `/soundfalloff 0:1 0.5:0.2 1:0` its rolloff at 12.5 cells (shape x 0.5) from 0.5 to 0.2, both read back from `GetCustomCurve` with no new source, and the debug list shows the new values; edits accumulate: a `/soundrange 5 10 20` after them keeps both shapes (blend 0.7 at shape x 0.3, now 6.5 cells) | — |
| `AddressablesSoundClipLoaderPlayTests` (PlayMode) | 4, 11 | loading a cue through Addressables loads no `AudioClip` (`Resources.FindObjectsOfTypeAll<AudioClip>` unchanged); `Load` → `Ready` only once every clip's `loadState` is `Loaded` (`Loading` reads as not ready; `Unloaded` goes through the one `LoadAudioData()` safety net); a second `Load` of the same cue makes no new handle; `Unload` releases once, and `State` then reports `Unloaded` with no exception (no handle read after release); `Load` after `Unload` gives `Ready` again; a cue sharing its wav with another loaded cue: unloading one leaves the other `Ready` | NeedsData |
| `SoundAllocationTests` (PlayMode) | 9 | FR-9 load (64 requests per frame, 300 moving transforms, preloaded cues): `ProfilerRecorder` `GC.Alloc` over the whole frame minus a baseline without the centre = 0 B over 300 frames; time of `Sound.Tick` recorded | NeedsData |
| `SoundCellSizeTests` | 7 | `SoundSettings.Spatial.CellSize` equals prt_fild08's `MapData.CellSize` | NeedsData (map) |

**Test-first tasks:** `SoundKey`/`SoundKeyComparer`, `SoundCatalogBuilder`, `SoundCuePlan`, `SoundImportRules.Choose`, `SoundMixerLevel`, `SoundPriority`, `SoundOnDemandList`, the camera rig's listener removal (`RoCameraRigListenerTests` first), `SoundSpatial` (validate, build, sample), `SoundListenerRule`, `SoundRequestBuffer` (merge), `SoundCueTable`/preload with the fake loader, `SoundCommand.TryParse`, the fake centre's sample test.

**Verified in the editor** (Unity 6000.7.0b7, editor play mode, 2026-11-30; probe: a mono clip on a 3D source, `AudioListener.GetOutputData(buffer, 0/1)` left and right RMS, pan = (R − L) / (R + L); the probe harness is deleted, these numbers are the record):

- **Spread vs spatial blend (V1, V2).** For a mono clip, `spread` has no effect: with spatial blend 1 the pan is one ear at every distance tried (2 to 19.5 cells), whatever the spread. The both-ears-near, one-ear-far behaviour comes from the custom spatial blend curve over normalised distance (x = distance / maxDistance): 0 up to r/s, rising to 1 at p/s. With the defaults 5 / 16 / 20 cells, a source straight to the side pans 0.00 at 5 cells, 0.14 at 8, 0.35 at 10, 0.76 at 13, 1.00 (one ear) at 16. Sources straight ahead or behind stay centred.
- **Listener (V3).** A listener yaw of 180° swaps the sides. A 45° listener pitch did not change the lateral pan; the listener keeps up = world up anyway (§4.8, FR-7 (1)).
- **Rolloff (V5).** The custom rolloff curve's x is normalised 0..1 (distance / maxDistance) and the level reaches about 0 at max distance: 0.0012 of full at 19.5 cells, 0 at 21 cells.
- **Level while the blend is below 1 (V17, R13).** With a mono clip, the defaults 5 / 16 / 20 and the linear `BlendShape`, the total heard power between 5 and 16 cells stays within about 0 to 17 % (about 1.4 dB) of the fall-off curve alone: at 13 cells sqrt(L² + R²) = 0.186 with the blend curve vs 0.159 fully 3D (blend 1); at 8 cells 0.331 vs 0.317. The engine does not drop the distance attenuation while the blend is below 1; the 2D part is attenuated too, only slightly louder in total.
- **Height (V4).** Height changes pan and level: a source at height +8 at 10 cells to the side pans 0.51 (0.35 on the ground plane) and is quieter. Flattening listener and sources to y = 0 is required (D13).
- **Mixer chain (V16 (a), editor part).** In editor play mode, across separate mixer assets: `Master.mixer` at −20 dB alone → level × 0.1; `Effects.mixer` at −20 dB alone → × 0.1; both → × 0.01 (−40 dB). A mixer's routing (`outputAudioMixerGroup` to another asset's group) persists after save and reimport.
- **Mixer chain in a development player (V16 (a), (c)).** Windows x64, CoreCLR, Development build; a test scene whose probe references two mixer assets (`Effects.mixer` routed to `Master.mixer`); build time about 4 min. In the player the routing is preserved (`effects.outputAudioMixerGroup` = Master/Master) and `SetFloat` returns true at run time. Levels: EffectsVol −20 dB → 0.02503 (× 0.1); MasterVol −20 dB alone → 0.02522 (−20 dB); both −20 → 0.00253 (−40 dB); EffectsVol −80 dB → 0.00000 (silent). The first read at 0.5 s after start read zero (player audio start-up); later reads are consistent, so a probe or test waits before measuring. Not measured: the mixers loaded through Addressables (here the scene referenced them) and the audio-disabled case (V16 (b)).
- **WAV `loadState` through Addressables (V18).** Editor play mode, "Use Asset Database"; a client wav (`se_scream01.wav`: mono, 22050 Hz, 1.381 s, so on the long side of FR-2's 1 s threshold) imported with `forceToMono`, preserve sample rate, `loadInBackground` true, in two variants (DecompressOnLoad/PCM and CompressedInMemory/Vorbis). `preloadAudioData` is a per-platform field of the sample settings (`AudioImporter.preloadAudioData` is obsolete). With `preloadAudioData = false` both variants are `Unloaded` when the Addressables handle completes; `LoadAudioData()` returns true and the clip is `Loaded` after about 0.29 s (PCM, first load) and 0.03 s (Vorbis). With `preloadAudioData = true` the PCM clip is `Loaded` the moment the handle completes and the Vorbis clip is `Loading`, `Loaded` within 0.02 s. Both play (`isPlaying`) afterwards. All wavs under the client data are mono at 22050 or 11025 Hz, and the five sampled were all longer than 1 s. Hence §4.3 (`preloadAudioData = true` in the sample settings) and §4.5 (poll `loadState`; `LoadAudioData()` only as the safety net for `Unloaded`).
- **Mixer parameters (V16 (b), part).** `AudioMixer.SetFloat`/`GetFloat` return false in edit mode; volumes can only be written at run time once the mixer is loaded, so the centre applies its initial volumes on its first `Tick` and `AudioMixerLevels` is tested in editor play mode (`AudioMixerLevelsPlayTests`), not offline. Mixer assets and exposed parameters can be created from editor code through internal APIs (`AudioMixerController.CreateMixerControllerAtPath`, `AudioGroupParameterPath` + `AddExposedParameter`, rename through `SerializedObject` on `m_ExposedParameters[i].name`); creating the exposed parameters by script worked (D20).
- **Project files.** `ProjectSettings/AudioManager.asset` has `m_RealVoiceCount: 32` and `m_VirtualVoiceCount: 512` (the owner's values, §1); `.gitattributes` has `*.wav filter=lfs` (and `*.mp3`), so wavs and cues' clips go to LFS (§7).
- **Voice culling (V8).** 64 simultaneous looping 3D sources (mono 440 Hz) with the project's counts: exactly 32 real and 32 virtual. The real ones are the 32 lowest priority numbers (the priority-0 and priority-64 sources among them); with equal priority the 32 nearest (most audible) are real. After stopping 10 real sources the engine promotes virtual ones (real back to 32, virtual 22); a virtual source keeps running and resumes where it is, it is not restarted.
- **Priority order (V9).** Priority 0 (UI-like) and priority 64 (own character raise) stayed real and audible among 64 sources whose other priorities are 100..255.
- **`minDistance` with `Custom` rolloff (V5, R2).** `minDistance` has no effect on the level: right-ear level 0.1577 / 0.1566 / 0.1569 for `minDistance` 1 / 5 / 10 at 10 cells. The custom curve alone decides; `minDistance` matters only for non-custom modes, and is still set to the both-ears radius (§4.8).
- **Addressables handles (V15)**, "Use Asset Database" play mode script, an mp3 loaded by key: `LoadAssetAsync` twice for one key gives two handles on one operation (same clip); `Release` of one while the other reference is alive leaves **both** handles `IsValid() == true`; a handle turns invalid only when the last reference is released; the clip object stays alive after that in this mode; reading `Result` or `Status` on an invalid handle **throws**; a new load after the full release returns a new valid handle and the old one stays invalid; the clip's `loadState` right after the load is `Unloaded` (that mp3 was not imported with `preloadAudioData = true`; for wavs with FR-2's import see V18). Hence §4.5: one handle per clip of a cue, our own reference count, one release when it reaches 0, every handle access guarded by `IsValid()`, `loadState` polled (with one `LoadAudioData` call if `Unloaded`). The "Use Existing Build" script (bundle unload destroys the clip) was not measured: it would build the whole Addressables content (about 45,000 effect files); the loader's `IsValid()` check plus the destroyed-clip (`== null`) check covers both scripts.

**Engine checks not covered above (no offline test can cover these).** Results go to `evidence/engine-checks.md`; V16's player part was measured in a development build (above); its one unmeasured case (mixers loaded through Addressables) is observed in the owner's acceptance of the first development build (task T11.9). Building a player changes `ProjectSettings` and URP assets as a side effect; those changes are reverted, not committed, unless a task asks for them. "Measured" = an editor PlayMode probe that reads `AudioListener.GetOutputData(buffer, 0/1)` and compares left/right RMS (needs an audio device; not part of the offline suite); "by ear" = owner.

| # | Check | How | Gates |
|---|---|---|---|
| V1 | Spatial blend curve gives centred-to-one-ear for a mono clip. **Done** (measured, above); remaining: the owner's by-ear judgement of the feel between 5 and 16 cells (the pan law in that band) with the default linear `BlendShape` | by ear | `BlendShape` default (data, FR-12) |
| V2 | A forced-mono clip is panned by the 3D position. **Done** (measured, above: one ear at blend 1, spread ignored) | — | §4.8 mapping |
| V3 | Listener yaw-only: a 180° yaw swaps L/R. **Done** (measured, above); remaining: by ear in game with the real camera rig, tilting the camera changes nothing (the listener never receives it) | by ear | §4.8 listener |
| V4 | Height flattening. **Done**: height changes pan and level (measured, above), so flattening is required; remaining: the debug list's ground distance equals the engine's on prt_fild08 | debug list | D13 |
| V5 | Custom rolloff: x = distance / maxDistance, level 0 at and beyond max distance; `minDistance` has no effect on a custom curve. **Done** (measured, above) | — | §4.8 |
| V6 | Live curve rebuild: after `/soundrange`, `/soundfalloff` or `/soundblend`, playing sources follow at once (by ear and in the debug list); steady frames after the edit allocate 0 B | profiler | FR-7 (3), FR-8 |
| V7 | Cell size: 1 cell = 0.5 u (`MapData.CellSize`, adjacent `CellCenter` distance) | debug list on prt_fild08 | FR-7 (4) |
| V8 | Voice culling with the configured 32 real voices: 64 sources → 32 real, 32 virtual, lowest priority numbers real, nearest at equal priority; a virtual source keeps running and resumes (not restarted) when promoted. **Done** (measured, above) | — | FR-6, spec §6 |
| V9 | `AudioSource.priority` order (0 most important) holds with 512 virtual voices: priority 0 and 64 stay real among 100..255. **Done** (measured, above) | — | FR-6 |
| V10 | Audio disabled / no device: `Play()` on a source logs nothing; `AudioClip.Create` works for the fake loader | EditMode run with audio disabled | FR-10 |
| V11 | Doppler 0 and reverb off on the prefab have no audible effect when the listener moves | by ear | prefab |
| V12 | `audio` and `audio-data` are local content built with the player; the `audio-data` bundle has no dependency on `audio` bundles (loading a cue pulls no clip) | Addressables build layout + analyse rule | FR-11, spec §6 |
| V13 | `OnPreprocessAudio` settings persist in the `.meta` and a hand change is reverted on the next import | inspect `.meta` | FR-1 |
| V14 | First play of a cue not preloaded: no main-thread stall over 1 ms (Addressables load, background decode) | profiler, packed play mode | FR-4 |
| V15 | What a released cue looks like: a handle turns invalid only when the last reference to its operation is released (a release with another reference alive leaves both valid); reading `Result`/`Status` on an invalid handle throws; in "Use Asset Database" the clip survives; `loadState` is `Unloaded` right after the load. **Done** (measured, above) for "Use Asset Database". "Use Existing Build" (clip destroyed by the bundle unload) not measured (it needs the whole Addressables content built, about 45,000 effect files); not needed: the one-handle-per-clip loader with `IsValid()` plus `== null` covers both scripts (§4.5, D19) | — | FR-4 (6), D19 |
| V16 | Mixers. (a) **Done** (measured, above): the cross-asset chain multiplies (master × category) and the routing persists after save and reimport in the editor, and in a development player (Windows x64) the routing is preserved and the chain multiplies (effects −20 → ×0.1, master −20 → −20 dB, both → −40 dB). Remaining, low (R3): the same with the mixers loaded through Addressables (the measured player had them referenced by the scene), observed in the owner's acceptance of the first development build (task T11.9: master at 0 silences a units source, units at 0 leaves effects audible); the D2 fallback is decided only if it fails there (§8 entry first). (b) **Done** in part: `SetFloat` returns false in edit mode and true at run time in the editor and in the player; not measured: its return and effect with audio disabled (no effect on our logic: our stored values decide, R6). (c) **Done** (measured in the player): −80 dB is silent (0.00000). A probe reading levels in a player waits past audio start-up (the first read at 0.5 s was zero) | (a) remaining: owner's acceptance of the first development build (by ear; F8 list) | D2, FR-5, FR-12 |
| V17 | Heard level while the spatial blend is below 1 (between r and p). **Measured** (above): the attenuation is not removed; the total power stays within about 0 to 17 % (about 1.4 dB) of the `FallOff` curve alone between 5 and 16 cells (13 cells: 0.186 vs 0.159; 8 cells: 0.331 vs 0.317). Remaining: the owner's by-ear check that the level between 5 and 16 cells follows the fall-off without an audible bump, and a repeat of the measurement (8, 10, 13 cells) if the defaults, `BlendShape` or `FallOff` change much (`/soundblend`, `/soundfalloff` in the editor) | measured RMS (blend curve on vs blend 1) + by ear | R13 |
| V18 | `AudioClip.loadState` of a wav at Addressables handle completion, by `preloadAudioData` and load type. **Done** (measured, above): `false` → `Unloaded` (PCM and Vorbis), `LoadAudioData()` → `Loaded` after about 0.29 s (PCM, first load) / 0.03 s (Vorbis); `true` → PCM `Loaded` at completion, Vorbis `Loading` then `Loaded` within 0.02 s; both play afterwards | — | §4.3 (`preloadAudioData = true` in the sample settings), §4.5 (poll `loadState`, `LoadAudioData()` safety net), D4 |

**Manual checks (evidence, owner):** spec §5 by-ear checks with `/sound` and the F8 list saved; preload and unload across a warp (F8 list before and after); the FR-9 load capture (0 B, `Sound.Tick` time, real voice count); the import report and missing names saved; a development build has the commands, a release build has neither commands nor `Uninarok.World.Dev`.

## 7. Migration and compatibility

Satisfies FR-1, FR-6, FR-7.

- **Camera rig** (SPEC-0009 FR-12 revision of 2026-11-30, executed by its own task of this plan, not by a SPEC-0009 task): `RoCameraRig.Create` no longer adds `AudioListener` (line 20 removed); `RoCameraRig.prefab` loses the component. No code reads it (Grep 2026-11-30). `RoCameraRigListenerTests` (no listener on the rig) and `SoundListenerPlayTests` (exactly one listener in play mode, the centre's) guard it (D7).
- **Project settings:** `AudioManager.asset` unchanged; it already holds the owner's voice counts (32 real, 512 virtual; verified, §6). `Packages/manifest.json` unchanged (the audio mixer is built into the engine).
- **Mixers:** four new mixer assets under `Assets/Settings/Audio/Mixers/` (§3, D2), in `audio-data` with the settings.
- **Addressables:** new groups `audio` and `audio-data`; existing groups untouched. `RoCatalogAddressables.Layout` is not extended (audio has its own `SoundAddressables.Ensure`).
- **Assemblies:** new `Uninarok.Audio`, `.Editor`, `.Testing`, `.World`; `Uninarok.World.Dev`, `Uninarok.World.Tests`, `Uninarok.World.PlayTests` gain references. No SPEC-0007/0008/0009/0011 behaviour changes (only the listener component, above).
- **SPEC-0016:** may share the master by routing its music output (its own mixer's output, or its sources) to `SoundSystem.Game.MasterGroup`; the master volume then applies to music through the mixer, and `/volume master` covers it. Nothing here assumes its design.
- **Consumers (SPEC-0014, 0015, 0017):** use `ISoundLookup` at import (`SoundCatalogEditor.Load()`), `ISoundCentre` at run time (`SoundSystem.Centre`), and `FakeSoundCentre` in tests.
- Wavs are committed under the repo's existing LFS rule (`.gitattributes`: `*.wav filter=lfs`, verified, §6); cues are small YAML assets, committed as text. `.gitattributes` is unchanged.

## 8. Decisions

| # | Decision | Alternatives rejected |
|---|---|---|
| D1 | Engine 3D sound configured from data; our code only places sources and the listener | Our own pan and distance volume per source (spec §3 forbids it; per-frame cost) |
| D2 | Volume by the engine's mixers, one asset per volume: `Master.mixer` and `Effects.mixer`, `Units.mixer`, `Ui.mixer`, each category mixer's output routed into `Master.mixer`'s Master group, so master × category is done by the engine across assets. The engine allows it: an `AudioSource` outputs to an `AudioMixerGroup` (`AudioSource.outputAudioMixerGroup`), and an `AudioMixer` has its own routing target (`AudioMixer.outputAudioMixerGroup`, "Routing target", `UnityEngine.AudioModule.xml`), which may be a group of another mixer asset. Each source carries cue base × request in `AudioSource.volume`; our code writes mixer levels through exposed parameters with one 0..1 → dB mapping (0 = −80 dB), at run time only (`SetFloat` is false in edit mode), and checks only its stored values (FR-6 (d)). Verified in editor play mode: −20 dB master × −20 dB effects = −40 dB (× 0.01), routing persists after save and reimport; measured in a development player (Windows x64): routing preserved, `SetFloat` true, the same products, −80 dB silent (§6, V16). The mixers and `SoundSettings` stay in `audio-data`; only their load through Addressables in a player is not measured (low, R3), observed in the owner's acceptance of the first development build (T11.9) | **Fallback, decided only if T11.9 shows the Addressables-loaded chain failing:** one `Audio.mixer` asset with a Master group and Effects, Units, Ui child groups (a mixer per category met as groups of one asset). **Rejected:** separate category mixers not chained, with the master applied by our own scaling of every source's volume (a second volume path in our code, re-set on every master change, and SPEC-0016 could not share the master); the source-volume product master × category × base × request with no mixer (FR-5 now asks for the engine's mixers) |
| D3 | `AssetPostprocessor` in a new `Uninarok.Audio.Editor` assembly | In `Uninarok.RoImport.Editor` (PLAN-0002 FR-3 and `RoArchitectureTests` forbid hooks there); a menu-only importer with no hook (FR-1 asks for "no manual step"); per-folder Presets (cannot choose by length, cannot make cues) |
| D4 | Wavs in group `audio`, `PackSeparately`; every wav imported with `preloadAudioData = true` in its sample settings (with `loadInBackground` true), so the engine loads the data with the Addressables load; the loader polls `AudioClip.loadState` (`Loading` not ready, `Loaded` ready) and never assumes `Loaded` at handle completion, with one `LoadAudioData()` only as a safety net for `Unloaded`. Measured (§6, V18): with `true` a PCM clip is `Loaded` at completion and a Vorbis clip `Loading` (then `Loaded` within 0.02 s); with `false` both are `Unloaded`. Cues, catalog and settings in `audio-data` | One packed bundle for all wavs (Addressables frees bundle memory only when the whole bundle unloads, so FR-4's unload would not free clips); `preloadAudioData` off with `LoadAudioData` on every load (measured: the clip is `Unloaded` at completion and a PCM clip needs about 0.29 s more on first load, a second load step in our code that eats into FR-4 (3)'s loading delay); treating handle completion as ready (a Vorbis clip is still `Loading` then, measured); setting the obsolete `AudioImporter.preloadAudioData` |
| D5 | Two-pass import for the length rule (`userData` keeps the measured length; at most one re-import) | Reading the length from the wav header (hand-parsing RO file bytes, forbidden); a fixed bucket per folder (not FR-2's rule) |
| D6 | Curves and distances applied to pooled sources at creation and on settings change, from `SoundSettings` | Baking the curves into the prefab by an editor step (two sources of truth; the dev override needs a runtime apply anyway); per-play configuration (cost, FR-7 (3)) |
| D7 | The centre owns the only `AudioListener` (present from boot, also at the title), posed on the own character (camera focus without one), camera yaw, up = world up; the camera rig's listener is removed from code and prefab by a task of this plan (SPEC-0009 FR-12 revision) | Keeping the listener on the camera (wrong place and turns with tilt); disabling the camera's listener at run time from the glue (hidden coupling; the prefab would still carry it); parenting the listener to the own character's view (carries height and is lost when the view is pooled or the character changes) |
| D8 | `SoundSettings` loaded synchronously at boot (`WaitForCompletion`, before the first scene); cues and catalog come with it | Asynchronous boot with a "not ready" centre (every consumer would have to handle requests before readiness) |
| D9 | Both ears near, one ear far, by the engine's **spatial blend** custom curve over normalised distance on every 3D source: 0 (2D, centred) up to r/s, rising by the settings' `BlendShape` to 1 (fully 3D) at p/s, 1 beyond; spread stays 0 and is never set. Measured in the editor with 5 / 16 / 20: pan 0.00 at 5 cells, 0.14 at 8, 0.35 at 10, 0.76 at 13, 1.00 at 16 (§6) | A spread curve over distance, open inside r and closing to 0° at p (no effect on a mono clip: one ear at every distance from 2 to 19.5 cells at blend 1, measured; every wav is mono, FR-2); computing a pan per source ourselves with `panStereo` (spec §3 forbids own pan maths; per-frame cost) |
| D10 | Cues loaded by a play with no preload enter a bounded circular on-demand list (`OnDemandCapacity`, default 32), first in first out; a full list unloads its oldest entry (after its last one-shot ends); `EndMapScope` empties it; preloaded and always-preload cues never enter it | An implicit hold until map change (unbounded within a map); unloading right after the play ends (each later play would load again and likely miss the delay); keeping it for the session (unbounded memory); least-recently-played order (FR-4 (6) names the oldest entry; reordering on every play adds work per play) |
| D11 | Missing names recorded in a `Library` file by an editor hook on `SoundCatalog.MissingNameRecorded` | A committed asset (merge noise, written during play); in-memory only (lost before the report runs) |
| D12 | "UI sound" for the priority rule = `PlayUi`/`StartUi` (the place), not the category | By category (a UI-category cue played in the world would outrank everything) |
| D13 | Audio space flattened to y = 0 for listener and sources (required: measured, a source at height +8 at 10 cells pans 0.51 instead of 0.35 and is quieter, §6) | Real heights (terrain changes volume and pan; spec §3 says height is not part of the rules); parenting sources to units (carries height; a pooled unit view would drag a source) |
| D14 | World glue in its own assembly `Uninarok.Audio.World`, attached at `AfterSceneLoad` | Audio referencing World (consumers in Units would make a cycle); editing `WorldBootstrap` or the Bootstrap scene |
| D15 | `ISoundCentre` extends `ISoundLookup`; one fake implements both | Separate contracts (FR-10 asks for one contract); editor importers depending on the full centre |
| D16 | Requests buffered per frame and flushed at order 960 (dedupe needs the whole frame) | Playing at once on request (FR-6 (b) dedupe impossible) |
| D17 | `System.Random` per centre for clip and pitch choice | `UnityEngine.Random` (global state shared with others; not seedable per centre); `Unity.Mathematics.Random` (only a transitive package today) |
| D18 | Two request families: `PlayAt`/`PlayOn`/`PlayUi` return `void` (fire and forget, merged, copy-limited); `StartAt`/`StartOn`/`StartUi` return a `SoundHandle` (loops, stoppable; never merged, not counted in copies) | One `Play*` returning a handle for all (merged one-shots would share a handle, so stopping one would stop others; every caller would pay for a handle it never uses); a `loop` flag on the fire-and-forget calls (a loop with no handle could only stop at map change) |
| D19 | The loader holds exactly one Addressables handle per clip of a cue and releases it once when our own count for the cue (holds, on-demand entry, playing voices; `SoundCueTable`) reaches 0, then clears it; requesters never touch Addressables handles. A cue's loaded state is re-checked by the loader on every play: handles present, each `IsValid()` (checked before any `Status`/`Result` read, which throw on an invalid handle), its clip not destroyed, `loadState` `Loaded` (polled, `Loading` is not ready; V18); a failed check resets the row and reloads through the no-preload path. Basis (V15, verified §6): two loads of one key share one operation and a release with another reference alive leaves both handles valid; the clip survives in "Use Asset Database"; the destroyed-clip check covers the packed script (not measured) | One Addressables handle per requester, released per requester (a released handle stays `IsValid()` while another requester's reference lives, so validity could not tell released from held, and a missed or double release unbalances Addressables' count); trusting the table's own `Ready` flag (an eviction racing a parked request would play a released clip); only the clip null check (in "Use Asset Database" a released clip object survives, V15); measuring "Use Existing Build" before planning (builds the whole Addressables content, about 45,000 effect files, for a case the two checks already cover) |
| D20 | The four mixer assets are created once by a one-off editor script run through Unity-MCP and not committed (internal `AudioMixerController.CreateMixerControllerAtPath`, `AudioGroupParameterPath` + `AddExposedParameter`, exposed-name rename through `SerializedObject`, public `AudioMixer.outputAudioMixerGroup` for the routing; worked in 6000.7.0b7, §6); if it fails on the editor in use, the owner creates them by hand in the Audio Mixer window. The committed assets are guarded by `SoundMixerRoutingTests` | A committed editor menu calling the internal APIs (reflection on internal types breaks silently on an engine update, for a step run once); owner-only manual creation as the plan (slower and error-prone for four assets and four names; kept as the fallback) |
| D21 | One session override holding the whole `SoundSpatialData` (distances, `FallOff`, `BlendShape`, cell size), edited part by part by `/soundrange`, `/soundfalloff` and `/soundblend` from a copy of the data in force and cleared by `/soundrange reset`; the blend shape and the fall-off share one shape syntax (`linear` or `x:y` points) and one parser (FR-8: distances, spatial-blend shape and fall-off curve editable live) | Keeping the settings' `BlendShape` under the override (FR-8 asks for the shape live; tuning the pan law, R1, would need an asset edit and a domain reload per try); one `/soundspatial` command taking every part at once (long lines to change one part); writing the edits into the settings asset (FR-8: session only, settings unchanged) |
| D22 | (T4.5 audit, 2026-12-01) **Was wrong:** §4.5 counted a preload's `Remaining` down only when a row turns `Ready`, so a cue whose load fails (a corrupt or missing wav) left its handle never done and a consumer awaiting it (a map's content during loading) hung for ever; a released request's pending `WaitAsync` and its rows' waiting entries were not specified. **Changed** (`SoundCueTable` only): a row turning `Ready` **or `Failed`** counts as finished for every request waiting on it (FR-4 acceptance: done when the last cue "finishes"; the failure is still the loader's one warning and the centre's drop on play); waiting entries carry the slot's generation, so a released slot reused by a new request is never counted down by an old entry; `Release` (and `EndMapScope`) completes the request's pending awaiters; `IsDone` of a released or invalid handle is true (nothing left to wait for); `WaitAsync` completions run only after the table is consistent, because a continuation may call back into it synchronously. The table also exposes a read-only `State(cue)` for parked requests, which never loads or lists a cue (so a cue evicted while loading stays unloaded and its parked request is dropped, §4.5), and `VoiceStarted`/`VoiceEnded` take a `fireAndForget` flag for `Copies` | Counting only `Ready` (hangs on a failed load); failing the awaiter with an exception (every consumer would need a try/catch for an expected condition) |
| D23 | (T5.5 audit, 2026-12-01) **Was wrong:** the flush checked the copy limit (rule 4) only when a request was asked; requests parked for a loading cue in several frames each passed it while `Copies` was 0 and all started in the frame the cue turned `Ready`, so more than `MaxCopies` copies could play at once (FR-6 (c)), stacked on the same frame; and parked requests of a cue unloaded by `EndMapScope` were left waiting, so a reload in the next map could play the old map's request. **Changed** (`SoundCentre` only): a resumed parked request checks `Copies(cue) < MaxCopies` again (`DroppedCopies` otherwise) and merges into a fire-and-forget voice of the same cue already started in that frame (FR-6 (b), not counted); it plays only while `now ≤ deadline` and the loader confirms `Ready`; `EndMapScope` drops (`DroppedLoads`) the parked requests whose cue it left `Unloaded`. Rules 2 and 3 (muted, silent) stay at the time asked, as FR-6 (d) says. `LoadFailures` counts each load the table sees turn `Failed` | Checking every rule only when asked (exceeds the copy limit); re-checking muted and silent distance at resume (FR-6 (d) judges them when asked); merging parked requests at park time (a later request would inherit an earlier deadline) |

## 9. Risks

| Risk | Mitigation |
|---|---|
| R1 Resolved in part: spread is rejected for mono clips and the spatial blend curve gives centred inside r and one ear at p (measured, §6, D9). Remaining: the pan law between r and p (0.14 at 8, 0.35 at 10, 0.76 at 13 cells with the linear shape) may not feel right by ear | `BlendShape` is data (FR-12), so the owner tunes the rise with no code change; V1 by ear; if no shape feels right, **human decision** (accept the engine's pan law) |
| R2 **Closed.** With `Custom` rolloff the engine ignores `minDistance` for the level (measured, §6: 0.1577 / 0.1566 / 0.1569 for 1 / 5 / 10 at 10 cells) | The curve is built flat (1) to r/s, so full volume inside r comes from the curve alone; `minDistance` is still set to r (harmless, and right if a non-custom mode is ever used) |
| R3 **Closed, measured and accepted.** The cross-asset chain works in the editor (multiplies, routing persists after save and reimport) and in a development player (routing preserved, `SetFloat` true, products as in the editor, −80 dB silent; §6, V16). Remaining, low: the chain with the mixers loaded through Addressables in a player (the measured player referenced them from its scene) | The mixers and `SoundSettings` stay in `audio-data`; the owner's acceptance of the first development build (task T11.9: master at 0 silences a units source, units at 0 leaves effects audible) observes it; no fallback decision is needed unless that fails (then D2's one-asset fallback, §8 entry first); `SoundMixerRoutingTests` keep the routing from silently breaking |
| R4 A pooled unit view reused for another unit in the same frame keeps a followed sound attached | The follow stops on deactivation; reuse within one frame is rare; SPEC-0017 can stop a unit's loops on vanish |
| R5 Unicode normalisation of Korean file names (NFC vs NFD) between the file system and decoded client data | `SoundKeyTests` include a Korean name; the report lists asked-and-missing names, so a mismatch is visible |
| R6 `AudioMixer.SetFloat` quirks: it returns false in edit mode (verified, §6), a parameter once set leaves snapshot control, and with audio disabled the call's effect cannot be observed | Levels written at run time only, on the first `Tick` and on each change; no snapshots are used; FR-6 (d) and the debug list rely on our stored values, never on `GetFloat`; offline tests use `FakeSoundMixerLevels`, and `AudioMixerLevels` is covered by `AudioMixerLevelsPlayTests` in editor play mode; the audio-disabled case (V16 (b)) is not measured and changes no logic: our stored values decide, and a `false` return gives one warning |
| R7 A scene or test that builds the camera rig without the audio boot has no listener (Unity's "no audio listener" warning), or a stray listener reappears (a prefab variant, a scene camera) | The centre's listener exists from `BeforeSceneLoad` in every play session; `SoundListenerPlayTests` asserts exactly one listener with the rig present; `RoCameraRigListenerTests` fails if the rig gains one again; EditMode tests play no audio |
| R8 Two-pass import doubles the first import time of ~2,500 wavs | Once only; later imports match the stored length |
| R9 2,500 bundles in `audio` (one per wav) | Local bundles only; V12 measures catalog size and load time; fallback: pack by sub-folder with `UnloadAudioData` on release (§8 entry first) |
| R10 FR-6 (d) drops a handle-bearing loop requested beyond the silent distance, or while the master or its category volume is 0: it never starts when the listener approaches or the volume is raised again (its handle reports not playing) | Spec-conform; `IsPlaying` lets a caller see it; noted for the future map-sound spec and the server sound packet's owner |
| R11 `WaitForCompletion` at boot stalls the first frame | Settings, categories, catalog and cue SOs only (no clip); measured in V14's capture |
| R12 A map with more than `OnDemandCapacity` distinct un-preloaded cues in heavy use evicts and reloads them in turn (dropped plays past the loading delay) | The size is data (FR-12); the F8 list shows the fill and `DroppedLoads`; consumers preload what they show (FR-4 (2)) |
| R13 **Accepted, small.** While the spatial blend is below 1 (between r and p) the sound is heard slightly louder than the `FallOff` curve alone: measured (§6, V17; mono clip, defaults 5 / 16 / 20, linear shape) within about 0 to 17 % (about 1.4 dB) of the curve, e.g. 0.186 vs 0.159 at 13 cells and 0.331 vs 0.317 at 8 cells; the engine keeps the attenuation while blend < 1 (at r the blend is 0 and the level 1 either way; from p on the blend is 1 and the curve holds exactly) | Accepted as the engine's fall-off; the built curves (FR-7's offline checks) are unaffected; V17 stays as a by-ear and measured check (repeat it if the defaults or shapes change much). **Fallback** if the owner hears a bump: pre-compensate the rolloff curve where the blend is below 1 (a build-time curve change in `SoundSpatial.Build`, still no per-source maths; §8 entry first) |
| R14 The mixer assets are made with internal editor APIs (D20) that a later engine version may change | Run once, script not committed; the assets themselves use only the public format; the owner's manual creation is the fallback |

## 10. Traceability

| FR | Plan sections |
|---|---|
| FR-1 | 1, 2, 3, 4.3, 4.4, 4.2 (missing names), 6 (`SoundImportPostprocessTests`, `SoundCuePlanTests`, `SoundCatalogBuilderTests`, `SoundImportReportTests`, `SoundAddressablesTests`, V13), 7, D3, D4, D5, D11, R8 |
| FR-2 | 1, 4.3 (settings, `preloadAudioData` in the sample settings, engine mono mix-down), 6 (`SoundImportRuleTests`, `SoundImportPostprocessTests`, `SoundImportReportTests`, V18), D4, D5 |
| FR-3 | 2, 4.2, 4.4, 4.10 (typed names), 6 (`SoundKeyTests`, `SoundCatalogLookupTests`, `SoundCatalogBuilderTests`), D11, D15, R5 |
| FR-4 | 2, 4.1 (`OnDemandCapacity`), 4.5 (preload, release by the requester, on-demand list, validity), 4.6, 4.9, 5, 6 (`SoundPreloadTests`, `AddressablesSoundClipLoaderPlayTests`, V14, V15, V18), D4, D8, D10, D19, R11, R12 |
| FR-5 | 2, 3 (mixers), 4.1 (category output, default volumes), 4.6 (fire-and-forget and handle-bearing requests, routing, volumes), 4.7 (mixer layout, creation, mapping), 4.8 (UI 2D, follow), 4.9, 6 (`SoundCentrePlayTests`, `SoundMixerLevelTests`, `SoundMixerRoutingTests`, `AudioMixerLevelsPlayTests`, mixer results verified in the editor, V16), 7 (mixers, SPEC-0016), D2, D12, D18, D20, R3, R4, R6, R14 |
| FR-6 | 1 (voice counts in project settings), 4.5 (copies), 4.6 (flush drops, merge for fire and forget only), 4.7 (priority, own character by unit identity), 6 (`SoundCentrePlayTests`, `SoundPoolTests`, V8, V9), D12, D16, D18, R10 |
| FR-7 | 1, 2, 3 (camera rig), 4.1 (`SoundSpatialData` with `BlendShape`), 4.6 (3D pool configuration), 4.8 (spatial blend and rolloff curves, flattening, listener), 4.9, 6 (`SoundSpatialTests`, `SoundListenerRuleTests`, `SoundListenerPlayTests`, `RoCameraRigListenerTests`, `SoundCellSizeTests`, spatial results verified in the editor, V1 to V7, V11, V17), 7 (camera rig), D1, D6, D7, D9, D13, R1, R2, R7, R13 |
| FR-8 | 2 (dev commands), 3, 4.6 (dev members: `SetSpatialOverride` carrying distances, `FallOff` and `BlendShape`, `SpatialInForce`), 4.7 (stored volumes), 4.10 (`/volume` on the mixers, `/soundrange`, `/soundfalloff` and `/soundblend` rebuilding the rolloff and blend curves on playing sources, shape parser, debug list with blend and fall-off values on the curves in force, on-demand fill and mixer volumes), 6 (`SoundCommandParseTests`, `SoundDevPlayTests`, `SoundSpatialTests` override cases, V6, manual), D6, D9, D21 |
| FR-9 | 1, 4.6 (per-frame work, markers), 4.8, 4.10 (`SoundLoadDriver`), 5, 6 (`SoundAllocationTests`, `SoundKeyTests` allocation case, `SoundPreloadTests` polling case, manual capture) |
| FR-10 | 1, 3, 4.7 (`ISoundMixerLevels`; `AudioMixerLevels` not offline-testable, edit-mode `SetFloat` false), 4.8 (curves at given distances), 4.11 (fake centre recording fire and forget or handle, loop, stop; `FakeSoundMixerLevels`), 5, 6 (all EditMode tests, `SoundSpatialTests`, `SoundMixerLevelTests`, `SoundMixerRoutingTests`, `FakeSoundCentreSampleTests`, `SoundAudioDisabledTests`, `AudioArchitectureTests`, V10), D15 |
| FR-11 | 4.1, 4.4, 4.5, 4.6 (clip and pitch choice, fire-and-forget copies), 6 (`SoundCentrePlayTests`, `AddressablesSoundClipLoaderPlayTests`, V12), D4, D17, D18 |
| FR-12 | 4.1 (default volumes, on-demand size, spatial data: distances, `FallOff`, `BlendShape`, cell size), 4.6 (volumes at start, first `Tick`), 4.7 (mapping), 4.8 (validation), 6 (`SoundCentrePlayTests`, `SoundMixerLevelTests`, `SoundSpatialTests`, `AudioMixerLevelsPlayTests`), D2, D6, D9, D10, R1 |
