# TASKS-0013: Audio

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Draft |

**How to use this file**
- Written on the owner's explicit request (2026-11-30) while spec.md and plan.md are still `Draft`. Nothing here may start (`/sdd-exec`) until the owner approves spec and plan, and this file.
- Test-first tasks commit their tests with `[Ignore("pending Tn.m")]` plus the smallest compiling stubs of the types under test (signatures only, bodies throw `NotImplementedException`); the implementation task replaces the stubs and removes the `[Ignore]`s it names. Every task leaves the project compiling and every non-ignored test green.
- `(owner)` tasks need the owner (by-ear, profiler, build, a decision). The owner records each result in the file named in the task, under `docs/specs/0013-audio/evidence/`. They do not block later phases, except the one marked **GATE**.
- **GATE T1.1**: the owner confirms the mixer-asset creation approach of D20 (one-off editor script through Unity-MCP, not committed; fallback: owner builds the assets by hand in the Audio Mixer window) before it runs.
- Out of every commit: probe scripts, the D20 mixer-creation script, `Library/Uninarok/sound-missing-names.txt`, the temporary `Assets/Audio/__soundtests/` fixtures, any wav the owner has not asked to commit, any change to `Packages/manifest.json`, any change under `Assets/Audio/BGM`.
- Evidence files (all in `docs/specs/0013-audio/evidence/`): `engine-checks.md` (V-list; created by T11.4), `import-report.md`, `by-ear.md`, `preload-warp.md`, `fr9-load.md`, `builds.md`.

---

## Phase 1: Mixer assets

- [ ] **T1.1** [core] (owner gate: D20 approach) Create the four mixer assets under `Assets/Settings/Audio/Mixers/`: `Master.mixer` (Master group, exposed `MasterVolume`), `Effects.mixer`, `Units.mixer`, `Ui.mixer` (Master group each, exposed `EffectsVolume`, `UnitsVolume`, `UiVolume`; each mixer's `outputAudioMixerGroup` set to `Master.mixer`'s Master group), by a one-off, uncommitted editor script run through Unity-MCP as in plan §4.7 (D20). If a call fails, stop and ask the owner to build the same assets by hand (the fallback). Commit only the assets and their `.meta`. (FR-5, FR-12)
  *Done when:* the four `.mixer` files and their `.meta` exist under `Assets/Settings/Audio/Mixers/` after a save and `AssetDatabase.Refresh`, and the creation script is not in the commit.

## Phase 2: Foundations in `Uninarok.Audio` (data, keys, catalog, levels, priority)

- [ ] **T2.1** [quick] Create `Assets/Scripts/Audio/Uninarok.Audio.asmdef` (runtime, `autoReferenced: true`, references `Unity.Addressables`, `Unity.ResourceManager` only) and `AssemblyInfo.cs` with `InternalsVisibleTo` for `Uninarok.Audio.Tests`, `.PlayTests`, `.Testing`, `.Editor`, `Uninarok.World.Dev` (plan §3). (FR-10)
  *Done when:* Unity imports the project with no new compile error or warning in `Logs/Editor.log`.

- [ ] **T2.2** [core] Tests first for `SoundKey`: create `Assets/Tests/EditMode/Audio/Uninarok.Audio.Tests.asmdef` (Editor, `UNITY_INCLUDE_TESTS`, refs per plan §3) and `SoundKeyTests` (equality of `poring_attack.wav` / `PORING_ATTACK` / `\poring_attack.WAV`, `effect\` + name vs `Effect/<name>`, Korean name round trip, `TryFromAssetPath` for root, sub-folder, BGM (false), outside root (false)), `[Ignore("pending T2.3")]`; stubs `SoundKey` and `SoundKeyComparer`. (FR-3, FR-10)
  *Done when:* the assembly compiles and `SoundKeyTests` appear in the Test Runner as ignored.

- [ ] **T2.3** [core] Implement `SoundKey.TryFromAssetPath` and the allocation-free `SoundKeyComparer` (on-the-fly canonical form, FNV-1a over canonical characters, plan §4.2); remove the `[Ignore]`s of T2.2. (FR-3)
  *Done when:* all `SoundKeyTests` from T2.2 pass.

- [ ] **T2.4** [core] Add the data types of plan §4.1: `SoundCue`, `SoundCategory`, `SoundSettings` (with `CategoryVolume`, `FolderCategory`, `SoundPriorityRule.Default`, `SoundSpatialData.Default` with linear `FallOff` and `BlendShape`, the `Changed` event raised from `OnValidate`), and `SoundCatalog` data fields (`Keys`, `Cues`) with a `TryResolve` stub. (FR-11, FR-12, FR-5, FR-6, FR-7)
  *Done when:* project compiles; a new EditMode test `SoundDataDefaultsTests` passes asserting every default of plan §4.1 (BaseVolume 1, MaxCopies 4, Priority 128, delay 100 ms, on-demand 32, priority rule 0/64/1, spatial 5/16/20, cell 0.5, `Warm3D` 64, `WarmUi` 8).

- [ ] **T2.5** [core] Implement `SoundCatalog.TryResolve` (dictionary built in `OnEnable` with `SoundKey.Comparer`, first-miss `HashSet`, one `Debug.LogWarning("[Audio] no sound for '<name>'")`, `MissingNameRecorded` event) and `ISoundLookup`; add to `SoundKeyTests` the 1,000-lookup allocation case and a `SoundCatalogLookupTests` class with the run-time cases (50 asks of `spore_move.wav` give one warning via `LogAssert`, no cue, one event). (FR-3, FR-9)
  *Done when:* the two new test cases pass; `GC.GetAllocatedBytesForCurrentThread` delta over 1,000 lookups is 0.

- [ ] **T2.6** [quick] Tests first for `SoundMixerLevel`: `SoundMixerLevelTests` with the cases listed in plan §6 (0 → -80, negative → -80, 1 → 0, 0.5 → -6.02 ±0.01, 0.0001 → -80, above 1 → 0, monotonic), `[Ignore("pending T2.7")]`; stub `SoundMixerLevel`. (FR-5, FR-10, FR-12)
  *Done when:* project compiles; `SoundMixerLevelTests` listed as ignored.

- [ ] **T2.7** [quick] Implement `SoundMixerLevel.ToDecibels` (plan §4.7) and add `ISoundMixerLevels`; remove the T2.6 `[Ignore]`s. (FR-5, FR-12)
  *Done when:* all `SoundMixerLevelTests` pass.

- [ ] **T2.8** [core] Tests first for `SoundPriority.Of`: UI → 0; own character 128 → 64; own character 30 → 1; monster 128 → 128; non-UI never below `MostImportantNonUi`; values over 256 clamp to 256; a changed `OwnCharacterBoost` changes the result; `[Ignore("pending T2.9")]`; stub `SoundPriority`. (FR-6, FR-10)
  *Done when:* project compiles; the tests are listed as ignored.

- [ ] **T2.9** [core] Implement `SoundPriority.Of` per plan §4.7 (UI by place, never by category, D12); remove the T2.8 `[Ignore]`s. (FR-6)
  *Done when:* all T2.8 tests pass.

## Phase 3: Spatial curves, source configuration, listener rule

- [ ] **T3.1** [core] Tests first for `SoundSpatial` (`SoundSpatialTests`, the build-time cases of plan §6): defaults give blend 0 up to 5 cells, 0.5 at 10.5 cells (linear), 1 at 16 and beyond; volume 1 to 5 cells, falling, 0 at 20; blend keys (0,0), (0.25,0), (0.8,1), (1,1); `MinDistance` 2.5, `MaxDistance` 10; full pan 15 and 17, another fall-off, another blend shape, cell size 1 change the curves, and a data differing only in `BlendShape` changes only the blend curve (only `FallOff` only the rolloff); radius 18 / full pan 16 refused with one warning and defaults kept; `[Ignore("pending T3.2")]`; stubs `SoundSpatial`, `SoundSpatialCurves`. (FR-7, FR-10, FR-12)
  *Done when:* project compiles; the tests are listed as ignored.

- [ ] **T3.2** [core] Implement `SoundSpatial.Validate`, `OrDefaults`, `Build` (remap of the shapes to [r/s, p/s] and [r/s, 1] with tangent scaling, forced end keys, `(1,1)` blend end), `VolumeAt`, `BlendAt` per plan §4.8; remove the T3.1 `[Ignore]`s. (FR-7, FR-12)
  *Done when:* all T3.1 tests pass.

- [ ] **T3.3** [core] Implement `SoundSourceConfig.Apply` (min and max distance, `rolloffMode = Custom`, `SetCustomCurve` for `CustomRolloff` and `SpatialBlend`; never sets spread) and add to `SoundSpatialTests` the `Apply` cases: a 3D source created in the test reads back min, max and both curves equal to the built ones, `spread` stays 0; a UI-configured source gets no custom curve. (FR-7)
  *Done when:* the two new cases pass in the EditMode run.

- [ ] **T3.4** [core] Tests first for `SoundListenerRule.Pose`: own ground position with yaw only (y = 0, pose up equals `Vector3.up` for any camera tilt given by a fake source), camera focus when there is no own character and following the focus as it moves, yaw 180 → rotation `Euler(0, 180, 0)`; `[Ignore("pending T3.5")]`; stubs `ISoundListenerSource`, `SoundListenerRule`. (FR-7, FR-10)
  *Done when:* project compiles; the tests are listed as ignored.

- [ ] **T3.5** [core] Implement `SoundListenerRule.Pose` (plan §4.8, D13); remove the T3.4 `[Ignore]`s. (FR-7)
  *Done when:* all `SoundListenerRuleTests` pass.

## Phase 4: Loading, preload and the on-demand list

- [ ] **T4.1** [core] Add `ISoundClipLoader`, `SoundLoadState`, `ISoundClock` and `PreloadScope`, `PreloadHandle` to `Uninarok.Audio`; create `Assets/Scripts/Audio/Testing/Uninarok.Audio.Testing.asmdef` (Editor, `UNITY_INCLUDE_TESTS`) with `ManualSoundClock`, `FakeSoundClipLoader` (`SetDelay`, `LoadCount`, `UnloadCount`, clips from `AudioClip.Create`), `FakeSoundMixerLevels` (plan §4.11). (FR-4, FR-10)
  *Done when:* project compiles; a `FakeSoundClipLoaderTests` case passes: a load with `SetDelay(cue, 0.05)` reports `Loading` at 0.04 s and `Ready` at 0.05 s of `ManualSoundClock`, `LoadCount` 1.

- [ ] **T4.2** [core] Tests first for `SoundOnDemandList`: capacity 3, 4th add evicts the oldest and returns it, 5th the next; adding a present row returns false and does not reorder; `Remove`; `Clear` returns the rows; no allocation after construction; `[Ignore("pending T4.3")]`; stub. (FR-4, FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T4.3** [core] Implement `SoundOnDemandList` as a fixed ring per plan §4.5 (D10); remove the T4.2 `[Ignore]`s. (FR-4)
  *Done when:* all `SoundOnDemandListTests` pass including the 0 B allocation case.

- [ ] **T4.4** [core] Tests first for the cue table and preload (`SoundPreloadTests`, table-level cases of plan §6, driven by `FakeSoundClipLoader` and `ManualSoundClock` through the internal `SoundCueTable` API the task defines): two requests on one cue load it once; releasing one keeps it, both unload it; `IsDone` only after the last cue; 1,000 `IsDone` polls allocate 0 B; `WaitAsync` completes; a second `Release` ignored; `EndMapScope` releases `Map` slots only, keeps `Session` ones (`LoadCount` stays 1) and empties the on-demand list; an evicted cue still playing unloads only when its last voice ends; a preloaded cue never enters the list and a listed cue that gets preloaded leaves it; a loader reporting a `Ready` cue as `Unloaded` resets the row; a "summoned unit" release unloads only cues no other request holds. `[Ignore("pending T4.5")]`; stubs `SoundCueTable`. (FR-4, FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T4.5** [critical] Implement `SoundCueTable` (rows, holds, `OnDemand`, `Playing`, `Copies`, `Always`, state; waiting lists; preload slots with generation; `Remaining` counting; `Release`; `EndMapScope`) per plan §4.5, D10, D19; remove the T4.4 `[Ignore]`s. (FR-4)
  *Done when:* all table-level `SoundPreloadTests` pass.

- [ ] **T4.6** [core] Create `Assets/Tests/PlayMode/Audio/Uninarok.Audio.PlayTests.asmdef` (refs per plan §3) and `AddressablesSoundClipLoaderPlayTests` (no `AudioClip` loaded by loading a cue; `Load` → `Ready` only once every clip of the cue has `loadState Loaded` (`Loading` reads as not ready, `Unloaded` after `LoadAudioData()` as the safety net); a second `Load` of a cue already held makes no new handle; `Unload` → `Unloaded` and `State` after `Unload` throws nothing; reload after `Unload` works; a cue sharing its wav with another stays `Ready`), `NeedsData`: `[Ignore("pending T4.7")]` and ignored by a message while no wav exists; stub `AddressablesSoundClipLoader`. (FR-4, FR-11)
  *Done when:* project compiles; the PlayMode tests are listed as ignored.

- [ ] **T4.7** [core] Implement `AddressablesSoundClipLoader` (`Addressables.LoadAssetAsync<AudioClip>(RuntimeKey)` per clip, one handle per clip, `Load` a no-op for a cue already held, `Unload` releases each handle once only if `IsValid()` and clears it, every read of `Status`/`IsDone`/`Result` guarded by `IsValid()`, polling `AudioClip.loadState` for readiness (`Loading` → not ready, `Loaded` → ready; wavs are imported with `preloadAudioData = true`, so the clip loads by itself), `LoadAudioData()` only as a safety net once if a loaded clip is `Unloaded`, allocation-free `State` with the `IsValid`, destroyed-clip and `loadState` checks, one warning per failed cue) per plan §4.5; remove the T4.6 `[Ignore("pending...")]` but keep the `NeedsData` ignore message. (FR-4, FR-11)
  *Done when:* project compiles and the PlayMode class is listed as ignored only with the "needs wavs" message (it runs green in T11.3 once the owner has placed wavs).

## Phase 5: Audio centre

- [ ] **T5.1** [core] Tests first for `SoundRequestBuffer`: 30 requests of one cue in a frame give one entry with the highest given volume and the nearest place (a UI place counts as distance 0); a different cue keeps its own entry; handle-bearing requests are never merged; cleared each frame; no allocation after warm-up; `[Ignore("pending T5.2")]`; stub. (FR-6, FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T5.2** [core] Implement `SoundRequestBuffer` (preallocated array keyed by cue, separate list for handle-bearing) per plan §4.6, D16; remove the T5.1 `[Ignore]`s. (FR-6)
  *Done when:* all `SoundRequestBufferTests` pass, including the 0 B case.

- [ ] **T5.3** [core] Tests first for the centre: add `ISoundCentre`, `SoundHandle`, `SoundCounters`, `SoundCentre` (constructor and members as stubs) per plan §4.6, and `SoundCentrePlayTests` and `SoundPoolTests` with every case listed in plan §6 for them, plus the play-level cases of `SoundPreloadTests` (preloaded cue plays in the frame asked; 50 ms load plays, 200 ms dropped with `DroppedLoads` +1, loader never asked to complete synchronously; delay 300 ms lets the 200 ms load play; on-demand size 2/3 eviction and reload with `LoadCount` 2; map change leaves the always set and playing one-shots), built on in-test `SoundSettings` instances, `FakeSoundClipLoader`, `FakeSoundMixerLevels`, `ManualSoundClock`; every test `[Ignore("pending T5.4/T5.5/T5.6")]` named per target task. (FR-4, FR-5, FR-6, FR-11, FR-12, FR-10)
  *Done when:* project compiles; the tests are listed as ignored, each with the task that enables it.

- [ ] **T5.4** [core] Implement in `SoundCentre`: pools (`ObjectPool<AudioSource>` for 3D and UI, warm-up, `SoundSourceConfig.Apply` at creation), `SoundVoices` (preallocated active array, generations), volumes (`SetMasterVolume`, `SetCategoryVolume`, `VolumeOf`, `VolumesChanged`, writes through `ISoundMixerLevels` to the one mixer; first-`Tick` write of defaults), `AudioMixerLevels` adapter (one warning per parameter on `false`), voice start (routing to `category.Output`, clip pick and pitch with `System.Random`, given volume = base × request, priority via `SoundPriority`, position flattened to (x, 0, z)), and the `PlayAt/PlayOn/PlayUi` request entry. Enable the T5.3 cases for routing, given volume, volumes and mixer writes, clip and pitch choice, priority, pool stability. (FR-5, FR-6, FR-11, FR-12)
  *Done when:* the T5.3 cases tagged "pending T5.4" pass, and `SoundPoolTests` shows `CountAll` stable over 1,000 plays.

- [ ] **T5.5** [critical] Implement in `SoundCentre.Tick`: flush rules 1 to 5 (zero volume, muted, silent distance, copies, load-state check with `DroppedZeroVolume`/`DroppedMuted`/`DroppedSilent`/`DroppedCopies`), the no-preload path (on-demand list entry, parked request with deadline, `DroppedLoads`, never a synchronous wait), the validity re-check (D19), preload API (`Preload`, `IsDone`, `WaitAsync`, `Release`), `EndMapScope`, following of unit-placed voices (stop following when the unit is destroyed or inactive), one-shot end by clock, unload on last voice end. Enable the T5.3 cases tagged "pending T5.5". (FR-4, FR-5, FR-6, FR-12)
  *Done when:* all T5.3 cases tagged "pending T5.5" pass (dedupe 30 → 1, 5th copy dropped, 25 cells dropped, units 0 vs effects, load-delay cases, on-demand eviction, map-change case, unit follow and deactivate).

- [ ] **T5.6** [core] Implement the handle-bearing family (`StartAt/StartOn/StartUi`, `Stop`, `IsPlaying`; never merged, not counted in copies, `Stop` while still buffered cancels, loops stop at `EndMapScope`). Enable the T5.3 cases tagged "pending T5.6". (FR-5, FR-6)
  *Done when:* those cases pass: loop stops on its handle and on `EndMapScope`; two `StartAt` of one cue in a frame get two sources and `Copies` stays 0.

- [ ] **T5.7** [core] Add the dev-guarded members of `SoundCentre` (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`): `SoundDebugInfo`, `FillDebug`, `SetSpatialOverride` (validated, refused with the data in force kept), `SpatialInForce`, `ClearSpatialOverride`, re-applying the rebuilt curves to every pooled 3D source (D6, D21); and the `SoundSettings.Changed` handler that rebuilds curves and volumes in the editor (FR-12). Add the override cases of `SoundSpatialTests`. (FR-7, FR-8, FR-12)
  *Done when:* the override cases pass: `SpatialInForce` returns the override, `ClearSpatialOverride` the settings' data, an invalid override is refused with one warning, a changed `BlendShape` changes only the blend on a playing test source, and `SoundSettings.Changed` raised in a test rebuilds the curves.

- [ ] **T5.8** [core] Implement `SoundSystem` and `SoundCentreDriver`: `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` boot, hidden `DontDestroyOnLoad` root `[Uninarok Audio]`, driver with `[DefaultExecutionOrder(960)]` calling `Tick` in `LateUpdate`, the one `AudioListener` child posed from `SoundListenerRule` (origin, yaw 0 without a source), settings loaded by address with `WaitForCompletion`, missing settings → one warning and an empty centre, `Session` preload of `AlwaysPreload`, `[AutoStaticsCleanup]` reset, `Dispose`. Add `SoundBootTests` (EditMode, in-test settings): a missing settings asset gives an empty centre that resolves nothing and logs no error. (FR-4, FR-5, FR-7, FR-12)
  *Done when:* `SoundBootTests` pass; entering play mode with the project as it is logs no error and `FindObjectsByType<AudioListener>` returns the one under `[Uninarok Audio]` plus the camera rig's (still present until T6.2).

- [ ] **T5.9** [core] Add profiler markers `Sound.Tick`, `Sound.Flush`, `Sound.Follow` and `SoundAudioDisabledTests` (centre boots, plays, preloads and ends one-shots with `LogAssert.NoUnexpectedReceived`, in-test settings). (FR-9, FR-10)
  *Done when:* `SoundAudioDisabledTests` pass in the normal run; the three markers appear in a Profiler capture of a play-mode run (pasted in the commit body).

- [ ] **T5.10** [core] Tests first for the fake centre: `FakeSoundCentreSampleTests` (a sample consumer plays a cue on a unit and preloads a set; the fake records cue, place, category, then the preload and its release, in order; `Names` table answers lookups; `PreloadsDone` drives `IsDone` and `WaitAsync`; `Start*`/`Stop` recorded with `HasHandle`/`Loop`); `[Ignore("pending T5.11")]`; stubs `FakeSoundCentre`, `SoundCall`, `SoundCallKind` in `Uninarok.Audio.Testing`. (FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T5.11** [core] Implement `FakeSoundCentre` per plan §4.11; remove the T5.10 `[Ignore]`s. (FR-10)
  *Done when:* `FakeSoundCentreSampleTests` pass with no audio, scene or clip.

## Phase 6: Camera rig listener removal (SPEC-0009 FR-12 revision)

- [ ] **T6.1** [quick] Tests first: `RoCameraRigListenerTests` in `Assets/Tests/EditMode/CameraRig/` (`RoCameraRig.Create` builds no `AudioListener` in its hierarchy; `RoCameraRig.prefab` has none), `[Ignore("pending T6.2")]`; add a reference to `Uninarok.Audio` only if the test needs it. (FR-7)
  *Done when:* project compiles; the two tests are listed as ignored.

- [ ] **T6.2** [core] Remove `output.AddComponent<AudioListener>()` from `Assets/Scripts/CameraRig/RoCameraRig.cs` and delete the `AudioListener` component from `RoCameraRig.prefab` (through Unity-MCP); remove the T6.1 `[Ignore]`s. (FR-7)
  *Done when:* `RoCameraRigListenerTests` pass; Grep finds no `AudioListener` under `Assets/Scripts/CameraRig`; the existing CameraRig tests still pass; entering play mode on Bootstrap logs no "no audio listener" warning.

## Phase 7: Editor import, cues, Addressables entries, catalog (`Uninarok.Audio.Editor`)

- [ ] **T7.1** [core] Create `Assets/Scripts/Audio/Editor/Uninarok.Audio.Editor.asmdef` (`includePlatforms: [Editor]`, refs per plan §3, no RoImport reference) with a first file `SoundMenu.cs` holding the menu root `Tools/Ragnarok/Audio` and an empty `Sync Sounds` entry that logs "nothing to do"; add `WavFixture` (writes synthetic PCM wavs under `Assets/Audio/__soundtests/`, never reads) to `Uninarok.Audio.Testing`. (FR-1, FR-10)
  *Done when:* project compiles; the menu entry shows; a `WavFixtureTests` case writes a 0.5 s and a 1.5 s wav, `AssetDatabase.ImportAsset` imports them, and `AudioClip.length` reads 0.5 and 1.5 (±0.05), then `TearDown` deletes the folder.

- [ ] **T7.2** [core] Tests first for `SoundImportRules` (`SoundImportRuleTests`: `Choose` at 0.99 s and 1.0 s; `Apply` sets mono, preserve sample rate, PCM + decompress on load for Short, Vorbis + compressed in memory with `LongQuality` for Long, never streaming, `preloadAudioData = true` and `loadInBackground` true, all read through the importer's sample settings (`GetOverrideSampleSettings` / `defaultSampleSettings`), not the obsolete importer property; platform overrides cleared); `[Ignore("pending T7.3")]`; stub `SoundImportRules`, `SoundBucket`. (FR-2, FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T7.3** [core] Implement `SoundImportRules` (`Choose`, `Apply`, `RulesHash` registered with `AssetDatabase.RegisterCustomDependency("Uninarok/SoundImportRules")`, `Load` with defaults and one warning if absent) and create `Assets/Editor/Audio/SoundImportRules.asset`; remove the T7.2 `[Ignore]`s. (FR-2, FR-1)
  `Apply` sets `preloadAudioData = true` in the per-platform sample settings and `loadInBackground` true.
  *Done when:* all `SoundImportRuleTests` pass (including `preloadAudioData` true in the sample settings); the asset exists with threshold 1 s and quality 0.7.

- [ ] **T7.4** [core] Tests first for the import pipeline: `SoundImportPostprocessTests` with every case of plan §6 (settings by themselves on a dropped fixture, including `preloadAudioData = true` read through the sample settings, not the obsolete importer property; cue with defaults and category by folder; `audio` entry; catalog key; hand-changed load type put back; owner-edited `BaseVolume` survives re-import and `SoundCueSync.Run()`; deleted cue made again; corrupt `.wav` listed once and the rest completes; file under `Assets/Audio/BGM/__soundtests/` gets no cue, entry or key; threshold change moves a 1.5 s fixture between buckets; `.meta` keeps the settings, V13) using `WavFixture`; each `[Ignore("pending T7.5")]` or `"pending T7.11"`; stubs `SoundImportPostprocessor`, `SoundCueSync`. (FR-1, FR-2, FR-10)
  *Done when:* project compiles; tests listed as ignored, each with the enabling task.

- [ ] **T7.5** [core] Implement `SoundImportPostprocessor` (scope rule, `OnPreprocessAudio` on every import, `userData` `len=` bucket, `OnPostprocessAudio` length check, queued re-import in `OnPostprocessAllAssets` at most once per wav, `DependsOnCustomDependency`, `GetVersion`, unreadable and unsupported listing); enable the T7.4 cases tagged "pending T7.5". (FR-1, FR-2)
  The rules applied on every import include `preloadAudioData = true` (per-platform sample settings, `loadInBackground` true).
  *Done when:* those cases pass (settings applied with `preloadAudioData` true in the sample settings, hand change reverted, threshold change moves the fixture, `.meta` persists) and a second import of an unchanged fixture queues no re-import.

- [ ] **T7.6** [core] Tests first for `SoundCuePlan.Decide` (`SoundCuePlanTests`: make only missing, keep existing, orphans listed, ordinal order); `[Ignore("pending T7.7")]`; stub. (FR-1, FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T7.7** [core] Implement `SoundCuePlan.Decide`; remove the T7.6 `[Ignore]`s. (FR-1)
  *Done when:* all `SoundCuePlanTests` pass.

- [ ] **T7.8** [core] Tests first for `SoundCatalogBuilder.Build` (`SoundCatalogBuilderTests`: keys sorted ordinally; duplicate key → ordinal-first path wins and the other reported; BGM never present; `Write` rewrites only on change); `[Ignore("pending T7.9")]`; stub. (FR-1, FR-3, FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T7.9** [core] Implement `SoundCatalogBuilder.Build` and `Write` (writes `Assets/Data/Audio/SoundCatalog.asset`, creating it when absent); remove the T7.8 `[Ignore]`s. (FR-1, FR-3)
  *Done when:* all `SoundCatalogBuilderTests` pass; a second `Write` with the same input leaves the asset's file timestamp unchanged.

- [ ] **T7.10** [core] Implement `SoundAddressables.Ensure` (groups `audio` with `PackSeparately`, local, include in build; `audio-data` `PackTogether`, local; missing wav and cue entries with the project path as address; the two folder entries `Assets/Settings/Audio` and `Assets/Data/Audio` added when those folders exist; returns the change count) with `SoundAddressablesTests` (creates the two groups and missing entries; second run returns 0; schema checks; existing groups untouched). (FR-1, FR-11)
  *Done when:* `SoundAddressablesTests` pass; the existing `RoCatalogAddressables` tests still pass.

- [ ] **T7.11** [core] Implement `SoundCueSync` (`Run`, `Queue`, `RebuildPending`, batching on `EditorApplication.delayCall` outside the import callback; creates only missing cues beside the wav as `<wav>.asset` with the defaults and category from `SoundSettings.FolderRule` by first sub-folder; never writes an existing cue; deleted cue made again; cues without a wav kept and reported; calls `SoundAddressables.Ensure` and rebuilds the catalog when the cue set changed), `SoundCatalogEditor.Load()` (runs a pending rebuild first), and wire `Sync Sounds` to `Run()`. Enable the T7.4 cases tagged "pending T7.11". (FR-1, FR-3, FR-11, FR-12)
  *Done when:* those cases pass (cue with defaults, entry, key, edits survive `Run()`, deleted cue remade, BGM ignored, corrupt wav listed once); `SoundCatalogEditor.Load()` returns a cue with no scene open.

- [ ] **T7.12** [core] Implement `SoundMissingNames` (`[InitializeOnLoadMethod]` listener on `SoundCatalog.MissingNameRecorded`, appends once per name to `Library/Uninarok/sound-missing-names.txt`) and complete `SoundCatalogLookupTests` with the editor cases (50 asks give one line in the Library file; the editor-time cue serialized into a temp asset still references after a domain reload, `[UnityTest]` with `WaitForDomainReload`). (FR-3)
  *Done when:* both cases pass; the Library file is not tracked by git (`git status` clean for it).

- [ ] **T7.13** [core] Implement `SoundImportReport` and the menu entries `Tools/Ragnarok/Audio/Report` and `Sync Sounds` (plan §2, PLAN-0002 §4.9 style): counts per folder, cues made and kept, total size before and after, per-bucket count and memory, unreadable and unsupported once each, cues without a wav, missing names once each, same state → same text, BGM absent; with `SoundImportReportTests` for each point. (FR-1, FR-2)
  *Done when:* `SoundImportReportTests` pass, including "same state gives the same text".

- [ ] **T7.14** [core] Implement `SoundSettingsEditor` (custom inspector: the FR-7 validation message from `SoundSpatial.Validate`, a preview of the built blend and fall-off curves). (FR-7, FR-12)
  *Done when:* in the editor, selecting a `SoundSettings` asset with radius 18 and full pan 16 shows the validation message and, with defaults, shows both curves; a `SoundSettingsEditorTests` case asserts the message text for the invalid and valid data.

## Phase 8: Shipped data assets

- [ ] **T8.1** [core] Create through Unity-MCP the hand-made assets of plan §3: `Effects.asset`, `Units.asset`, `Ui.asset` (`Id`, `Output` = each category mixer's Master group, `VolumeParameter`), prefabs `SoundSource3D.prefab` and `SoundSourceUi.prefab` (fixed engine settings of plan §4.8: no play on awake, spread 0, doppler 0, `rolloffMode Custom`, reverb off, priority 128; UI at spatial blend 0), `SoundSettings.asset` (catalog reference, `MasterMixer`, default volumes 1, `FolderRule` `effect` → Effects, `DefaultCategory` Units, empty `AlwaysPreload` until the owner lists the UI cues, prefabs wired), and run `Sync Sounds` so `Assets/Data/Audio/SoundCatalog.asset` exists and `SoundAddressables.Ensure` puts the data folders in `audio-data`. (FR-5, FR-11, FR-12)
  *Done when:* the assets exist at the plan §3 paths; `SoundSettings` validates with the inspector of T7.14; Addressables Groups shows `Assets/Settings/Audio` and `Assets/Data/Audio` in `audio-data`.

- [ ] **T8.2** [core] Add `SoundMixerRoutingTests` (shipped assets: each category's `Output.audioMixer` exposes its `VolumeParameter`; each category mixer's `outputAudioMixerGroup` is `Master.mixer`'s Master group; `Master.mixer` exposes `MasterVolume`; a source the centre starts with the real settings, fake loader and fake mixer levels has `outputAudioMixerGroup` equal to its category's `Output`). (FR-5, FR-10)
  *Done when:* `SoundMixerRoutingTests` pass.

- [ ] **T8.3** [core] Add `AudioMixerLevelsPlayTests` (PlayMode, editor): `AudioMixerLevels.Set` returns true for the four exposed parameters and the test reads each back with `GetFloat` equal to the dB written; an unknown parameter returns false with one warning; the centre's first `Tick` writes the settings' default volumes (units default 0.5 gives -6.02 dB). (FR-5, FR-12)
  *Done when:* `AudioMixerLevelsPlayTests` pass in a PlayMode run on the owner's machine with an audio device.

## Phase 9: World glue

- [ ] **T9.1** [core] Create `Assets/Scripts/Audio/World/Uninarok.Audio.World.asmdef` (refs per plan §3) and `WorldSoundBinding` (attached at `AfterSceneLoad` to the `WorldBootstrap` GameObject; `ISoundListenerSource`: own view from `Presenter.ViewOf(OwnId)` cached per frame, `CameraFocus`, `CameraYaw`; sets `SoundSystem.Game.Listener` and clears it on destroy; `MapChanged(null)` → `EndMapScope`; one warning per session when `map.CellSize` differs from the settings' `CellSize`). (FR-4, FR-5, FR-7)
  *Done when:* project compiles; `WorldSoundBindingTests` (EditMode, fake world pieces where the existing World tests allow, otherwise a PlayMode case in T9.2) assert: a `MapChanged(null)` raises `EndMapScope` once and a map with another cell size logs one warning.

- [ ] **T9.2** [core] Add `Uninarok.Audio` and `Uninarok.Audio.Testing` to `Uninarok.World.Tests` and `Uninarok.World.PlayTests`, and `SoundListenerPlayTests` (PlayMode, World): after boot with the camera rig in the scene, `FindObjectsByType<AudioListener>(FindObjectsInactive.Include)` returns exactly one, the centre's, posed at the own character's (x, 0, z) (camera focus with no character) with the camera yaw and `up == Vector3.up` for camera tilts 30° and 60°. (FR-7, FR-10)
  *Done when:* `SoundListenerPlayTests` pass.

## Phase 10: Dev tools (dev guard)

- [ ] **T10.1** [core] Tests first for `SoundCommand` in `Assets/Tests/EditMode/World/` (`SoundCommandParseTests`: `/sound a.wav`, `/sound "a b.wav" 10 20`, `/volume units 0`, `/volume master 0.5`, bad values, `/soundrange 5 10 20`, `/soundrange reset`, `/soundfalloff 0:1 1:0`, `/soundfalloff linear`, `/soundblend linear`, `/soundblend 0:0 0.3:0.7 1:1`, and the refused shapes with their reason: one point, x not increasing, x or y outside [0, 1], not a number); `[Ignore("pending T10.2")]`; stub `SoundCommand` in `Uninarok.World.Dev` with the `Uninarok.Audio` reference added. (FR-8, FR-10)
  *Done when:* project compiles; tests listed as ignored.

- [ ] **T10.2** [core] Implement `SoundCommand.TryParse` and `TryParseShape` (from the end like `EffectCommand`); remove the T10.1 `[Ignore]`s. (FR-8)
  *Done when:* all `SoundCommandParseTests` pass.

- [ ] **T10.3** [core] Implement `SoundDevCommands.Register` and call it from `WorldDevTools.Attach`: `/sound` (own character or a cell; messages for unknown name, no character, no map, outside the map, "playing <key> (priority n)"), `/volume`, `/soundrange` (with `reset`), `/soundfalloff`, `/soundblend` (each editing a copy of `SpatialInForce` and calling `SetSpatialOverride`), `/soundpreload`, `/soundrelease`. (FR-8)
  *Done when:* in the editor on a loaded map `/sound <name>` with a placed wav prints the "playing" message and `/volume units 0` prints the new value; `SoundDevCommandsTests` (EditMode with the fake centre in the dev-guard assembly) assert each message path.

- [ ] **T10.4** [core] Implement `SoundDebugView` (F8, text rebuilt four times a second from `FillDebug`: per voice cue, category, place, ground distance in cells, given volume, `VolumeAt` and `BlendAt` on the curves in force, source min and max distance, rolloff mode, blend read back from `GetCustomCurve`, priority, `isVirtual` where exposed, kind, age; counters; open preload requests; loaded cues; on-demand list oldest first with fill; stored master and category volumes with the dB written; resident memory via `Profiler.GetRuntimeMemorySizeLong`). (FR-8)
  *Done when:* in the editor F8 toggles the list and, with a playing sound, shows every field above; a `SoundDebugViewTests` case asserts the text builder includes distance, blend and fall-off values for a given `SoundDebugInfo`.

- [ ] **T10.5** [core] Implement `SoundLoadDriver` (`/soundload on|off`: 300 hidden transforms moving on circles around the own character, 64 mixed `PlayAt`/`PlayOn` requests per frame of a fixed preloaded cue list; `off` destroys them; own work outside the `Sound.*` markers). (FR-9, FR-8)
  *Done when:* `/soundload on` in the editor shows 64 requests per frame in the F8 counters and `/soundload off` leaves no leftover transform (`FindObjectsByType` count back to before).

- [ ] **T10.6** [core] Add `SoundDevPlayTests` (PlayMode, World) with every case of plan §6: `/sound` at a cell 10 to the right appears in `FillDebug` with distance, curve values, source settings, priority; `/volume units 0` writes -80 dB to the units mixer only and a units request then takes no source; `/soundrange 5 10 20` makes `BlendAt(10 cells)` 1 at once, read back from the playing source; `/soundrange reset` restores; `/soundblend 0:0 0.3:0.7 1:1` and `/soundfalloff 0:1 0.5:0.2 1:0` change the playing source's curves at the plan's sample points with no new source; edits accumulate. (FR-8, FR-7)
  *Done when:* `SoundDevPlayTests` pass.

- [ ] **T10.7** [core] Add `AudioArchitectureTests` (`Uninarok.Audio` references no World, Units, CameraRig, Effects or editor assembly; `.Testing` and `.Editor` are editor only; no `panStereo` and no `AudioMixer.GetFloat` in the runtime assembly sources; the dev members are inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; `Uninarok.World.Dev` keeps its dev `defineConstraints`) and run `RoArchitectureTests`. (FR-8, FR-10)
  *Done when:* `AudioArchitectureTests` and `RoArchitectureTests.NoTypeHooksIntoImport_OrRunsOnLoad` pass.

## Phase 11: Cost, data-dependent tests and verification

- [ ] **T11.1** [core] Add `SoundAllocationTests` (PlayMode, `NeedsData`: FR-9 load of 64 requests per frame and 300 moving transforms, preloaded cues, `ProfilerRecorder` `GC.Alloc` over 300 frames minus a baseline without the centre equals 0 B, `Sound.Tick` time recorded) and `SoundCellSizeTests` (`NeedsData`: `SoundSettings.Spatial.CellSize` equals prt_fild08's `MapData.CellSize`), each ignored with a message while no wav or map data exists. (FR-9, FR-7)
  *Done when:* project compiles; both classes are listed as ignored with the "needs data" message.

- [ ] **T11.2** [quick] Run the whole EditMode suite and the new PlayMode suites; check `Logs/Editor.log` for new warnings and errors from the audio assemblies. (FR-10)
  *Done when:* every non-`NeedsData` test passes, `NeedsData` tests are only ignored, and the log shows no new warning (counts pasted in the commit body).

- [ ] **T11.3** [quick] (owner) Place wavs by hand under `Assets/Audio` (client `data/wav` sub-folders; none under `BGM`), list the UI cues for `SoundSettings.AlwaysPreload`, run `Tools/Ragnarok/Audio/Sync Sounds` then `Report`; run the `NeedsData` tests (`AddressablesSoundClipLoaderPlayTests`, `SoundAllocationTests`, `SoundCellSizeTests`) with their ignores removed by the owner's run configuration. Save the report text and the missing-names file to `evidence/import-report.md`. (FR-1, FR-2, FR-3, FR-4)
  *Done when:* `evidence/import-report.md` holds the report (counts per folder, cues made and kept, size before and after, per-bucket count and memory, missing names); a hand-changed load type on one wav is put back on re-import (recorded); the three `NeedsData` tests pass or their failure is written down.

- [ ] **T11.4** [quick] (owner) Run V12 and V14: Addressables build layout report and the "Check Bundle Dupe Dependencies" analyse rule (the `audio-data` bundle has no dependency on `audio` bundles; local build and load paths; catalog size and load time for the placed wavs, R9); profiler capture in packed play mode of the first play of a cue not preloaded (no main-thread stall over 1 ms; boot `WaitForCompletion` time, R11). Create `evidence/engine-checks.md` and record in it (V12, V14). (FR-4, FR-11)
  *Done when:* `evidence/engine-checks.md` exists with V12 and V14 rows are filled with the layout and analyse result and the measured stall in milliseconds.

- [ ] **T11.5** [quick] (owner) On prt_fild08 from Bootstrap: confirm V7 (adjacent `CellCenter` distance = 0.5 u = the settings' `CellSize`) and V4 (the F8 list's ground distance equals the engine's distance for a source placed by `/sound <name> <x> <y>` on sloped terrain). Record in `engine-checks.md`. (FR-7)
  *Done when:* V7 and V4 rows give the measured values and "match".

- [ ] **T11.6** [quick] (owner) By-ear checks of spec §5 with `/sound` and F8, on prt_fild08 (also V1 feel, V3, V6, V11, V17 final): at a cell 4 to the right centred; 10 to the right partly right and quieter; 16 right ear only; the same cell after a 180° camera turn left ear only; 16 cells straight up and down on screen centred and quieter; 20 or more not heard; `/sound <name>` on the own character centred; tilting the camera changes neither side nor volume; `/volume master 0` silences all and `/volume ui 0` only UI; `/soundrange 5 10 20` changes a playing sound at once; no audible doppler when the listener moves. Save an F8 capture (distance, blend and fall-off values, source settings) per distance. Record in `evidence/by-ear.md` and the V rows. (FR-5, FR-7, FR-8)
  *Done when:* `evidence/by-ear.md` has one line per check above with "heard as expected" or the deviation, and the F8 captures; deviations are reported to the caller as plan R1/R13 decisions.

- [ ] **T11.7** [quick] (owner) Preload and unload across a warp on prt_fild08 with `/soundpreload` and `/soundrelease`: F8 list before the warp shows the open requests and loaded cues; after a warp only the always-preload set is loaded, the on-demand list is empty, `DroppedLoads` is 0 for preloaded cues. Record in `evidence/preload-warp.md`. (FR-4, FR-8)
  *Done when:* `evidence/preload-warp.md` holds the F8 text before and after and the counters.

- [ ] **T11.8** [quick] (owner) FR-9 and V8/V9 final capture: `/soundload on` for 300 frames on prt_fild08; Profiler shows 0 B GC allocation from the audio centre per frame, `Sound.Tick` time (guide 0.2 ms, not a pass/fail) and the real voice count (at most 32); the owner still hears UI sounds and own-character sounds. Also run `SoundAudioDisabledTests` once with Project Settings > Audio > Disable Unity Audio on (V10), then restore the setting. Record in `evidence/fr9-load.md` and `engine-checks.md` (V8, V9, V10). (FR-9, FR-6, FR-10)
  *Done when:* `evidence/fr9-load.md` holds the 0 B figure, the time, the real voice count and the V10 result; `ProjectSettings/AudioManager.asset` is unchanged in `git status`.

- [ ] **T11.9** [quick] (owner) Build check: a development build has `/sound`, `/volume`, F8 and `Uninarok.World.Dev`; a release build (`DEVELOPMENT_BUILD` off) has none of them and its runtime assembly has no `FillDebug`, `SetSpatialOverride` or `SpatialInForce` (reflection probe, uncommitted); in the development build with the real assets, the owner checks that the category and master volumes work. Record in `evidence/builds.md`. (FR-8, FR-5, FR-12)
  *Done when:* `evidence/builds.md` lists both builds and, for each, the presence or absence of the commands, the list and the three members; and states the owner's result for the category and master volumes in the development build.

---

## FR coverage check

| FR | Tasks |
|---|---|
| FR-1 | T7.1 to T7.5, T7.9 to T7.13, T11.3 |
| FR-2 | T7.2, T7.3, T7.4, T7.5, T7.13, T11.3 |
| FR-3 | T2.2, T2.3, T2.5, T7.8, T7.9, T7.11, T7.12, T11.3 |
| FR-4 | T4.1 to T4.7, T5.3, T5.5, T5.8, T9.1, T10.3, T11.3, T11.4, T11.7 |
| FR-5 | T1.1, T2.4, T2.6, T2.7, T5.3, T5.4, T5.5, T5.6, T5.8, T8.1 to T8.3, T9.1, T11.6, T11.9 |
| FR-6 | T2.4, T2.8, T2.9, T5.1 to T5.6, T11.8 |
| FR-7 | T2.4, T3.1 to T3.5, T5.7, T5.8, T6.1, T6.2, T7.14, T9.1, T9.2, T10.6, T11.1, T11.5, T11.6 |
| FR-8 | T5.7, T10.1 to T10.7, T11.6, T11.7, T11.9 |
| FR-9 | T2.5, T5.9, T10.5, T11.1, T11.8 |
| FR-10 | T2.1, T2.2, T2.6, T2.8, T3.1, T3.4, T4.1 to T4.5, T5.1, T5.3, T5.9 to T5.11, T7.1, T7.2, T7.4, T7.6, T7.8, T8.2, T9.2, T10.1, T10.7, T11.2, T11.8 |
| FR-11 | T2.4, T4.6, T4.7, T5.3, T5.4, T7.10, T7.11, T8.1, T11.4 |
| FR-12 | T1.1, T2.4, T2.7, T3.1, T3.2, T5.4, T5.5, T5.7, T5.8, T7.11, T7.14, T8.1, T8.3, T11.9 |

Uncovered FRs: none.
