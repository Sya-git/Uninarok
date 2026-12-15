using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-5, FR-6, FR-11, FR-12, plan 4.5, 4.6, D19, D22, D23. Pools, voices, volumes and mixer
    // writes, the Play* entry, the flush rules, parked requests of loading cues, following of units, one-shot end
    // by the clock, preload, EndMapScope and Dispose, and the handle-bearing family. Main thread only.
    public sealed class SoundCentre : ISoundCentre, IDisposable
    {
        // A fire-and-forget request waiting for its cue to load (FR-4 (3)).
        struct ParkedRequest
        {
            public SoundRequest Request;
            public double Deadline;
        }

        const int VoiceCapacity = 128;
        const int RequestCapacity = 64;
        const int MaxPooled3D = 512;
        const int MaxPooledUi = 32;

        readonly SoundSettings _settings;
        readonly ISoundClipLoader _loader;
        readonly ISoundMixerLevels _mixers;
        readonly ISoundClock _clock;
        readonly Transform _root;
        readonly System.Random _random;
        readonly SoundCueTable _table;
        readonly SoundRequestBuffer _buffer = new SoundRequestBuffer(RequestCapacity);
        readonly SoundVoices _voices = new SoundVoices(VoiceCapacity);
        readonly SoundCounters _counters = new SoundCounters();
        SoundPriorityRule _priorityRule;
        SoundSpatialCurves _curves;                       // the curves in force (settings' or the dev override's)
        SoundSpatialData _spatialData;                    // the validated data _curves was built from
        bool _hasSpatialOverride;                         // dev override set (only the dev members set it)
        readonly List<AudioSource> _sources3D = new List<AudioSource>();   // every 3D source the pool made, to re-apply curves (D6)
        readonly ObjectPool<AudioSource> _pool3D;
        readonly ObjectPool<AudioSource> _poolUi;
        readonly AudioMixerGroup _masterGroup;
        ParkedRequest[] _parked = new ParkedRequest[RequestCapacity];
        int _parkedCount;
        readonly HashSet<SoundCue> _startedThisFrame = new HashSet<SoundCue>();   // fire-and-forget starts of a frame
        bool _disposed;

        // Stored volumes (FR-5, FR-12): what the centre wrote, never read back from a mixer.
        float _master;
        readonly List<SoundCategory> _categories = new List<SoundCategory>();
        readonly List<float> _categoryVolumes = new List<float>();
        bool _defaultsWritten;

        public SoundCentre(SoundSettings settings, ISoundClipLoader loader, ISoundMixerLevels mixers, ISoundClock clock, Transform root, int randomSeed = 0)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _mixers = mixers ?? throw new ArgumentNullException(nameof(mixers));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _root = root;
            // 0 means "not seeded"; any other value gives a repeatable sequence (tests).
            _random = randomSeed == 0 ? new System.Random() : new System.Random(randomSeed);
            _table = new SoundCueTable(loader, settings.OnDemandCapacity);
            _priorityRule = settings.Priority;
            _spatialData = SoundSpatial.OrDefaults(settings.Spatial);
            _curves = SoundSpatial.Build(_spatialData);

            _master = Mathf.Clamp01(settings.MasterVolume);
            if (settings.Categories != null)
            {
                for (int i = 0; i < settings.Categories.Length; i++)
                {
                    var c = settings.Categories[i];
                    if (c.Category != null) StoreCategory(c.Category, c.Volume);
                }
            }
            if (settings.MasterMixer != null)
            {
                var groups = settings.MasterMixer.FindMatchingGroups("Master");
                if (groups != null && groups.Length > 0) _masterGroup = groups[0];
            }

            if (settings.Source3D == null || settings.SourceUi == null)
                throw new InvalidOperationException("[Audio] SoundSettings has no Source3D or SourceUi prefab");

            _pool3D = MakePool(settings.Source3D, true, MaxPooled3D);
            _poolUi = MakePool(settings.SourceUi, false, MaxPooledUi);
            Warm(_pool3D, settings.Warm3D);
            Warm(_poolUi, settings.WarmUi);
#if UNITY_EDITOR
            settings.Changed += OnSettingsChanged;
#endif
        }

        public ISoundListenerSource Listener { get; set; }   // null: listener at the origin, yaw 0

        internal SoundSettings Settings => _settings;

        // ---- volumes (FR-5, FR-12) ----

        public float MasterVolume => _master;

        public void SetMasterVolume(float v)
        {
            _master = Mathf.Clamp01(v);
            WriteMaster();
            VolumesChanged?.Invoke();
        }

        public float VolumeOf(SoundCategory c)
        {
            int i = c != null ? _categories.IndexOf(c) : -1;
            return i >= 0 ? _categoryVolumes[i] : 1f;
        }

        public void SetCategoryVolume(SoundCategory c, float v)
        {
            if (c == null) return;
            StoreCategory(c, v);
            WriteCategory(c);
            VolumesChanged?.Invoke();
        }

        public AudioMixerGroup MasterGroup => _masterGroup;
        public event Action VolumesChanged;

        void StoreCategory(SoundCategory c, float v)
        {
            v = Mathf.Clamp01(v);
            int i = _categories.IndexOf(c);
            if (i >= 0) _categoryVolumes[i] = v;
            else
            {
                _categories.Add(c);
                _categoryVolumes.Add(v);
            }
        }

        void WriteMaster()
        {
            _mixers.Set(_settings.MasterMixer, _settings.MasterVolumeParameter, SoundMixerLevel.ToDecibels(_master));
        }

        void WriteCategory(SoundCategory c)
        {
            if (c.Output == null) return;
            _mixers.Set(c.Output.audioMixer, c.VolumeParameter, SoundMixerLevel.ToDecibels(VolumeOf(c)));
        }

        // ---- frame ----

        public SoundCounters Counters => _counters;

        // FR-4 (5): releases every Map preload and empties the on-demand list (the table); one-shots still playing
        // keep their cue until they end. A parked request whose cue is now unloaded is dropped (D23).
        public void EndMapScope()
        {
            if (_disposed) return;
            StopLoops();
            _table.EndMapScope();

            int write = 0;
            for (int i = 0; i < _parkedCount; i++)
            {
                var request = _parked[i].Request;
                bool handle = request.Generation != 0;
                if (handle && !IsPending(request)) continue;   // stopped or cancelled: nothing to count
                if (_table.State(request.Cue) == SoundLoadState.Unloaded)
                {
                    _counters.DroppedLoads++;
                    if (handle) FreePending(request.Slot, request.Generation);
                }
                else _parked[write++] = _parked[i];
            }
            ClearParkedFrom(write);
            _counters.LoadFailures = _table.Failures;
        }

        // Plan 5 order: (listener placed by the driver) table, flush, parked loads, follow, end one-shots.
        public void Tick()
        {
            if (_disposed) return;
            using (SoundMarkers.Tick.Auto())
            {
                if (!_defaultsWritten)
                {
                    _defaultsWritten = true;
                    WriteMaster();
                    for (int i = 0; i < _categories.Count; i++) WriteCategory(_categories[i]);
                }

                _startedThisFrame.Clear();
                _table.Tick();
                using (SoundMarkers.Flush.Auto()) Flush(ListenerPosition());
                ResumeParked();
                using (SoundMarkers.Follow.Auto()) FollowUnits();
                EndFinishedVoices();
                _buffer.Clear();
                _counters.LoadFailures = _table.Failures;
            }
        }

        // ---- requests (FR-5, FR-6) ----

        public bool TryResolve(string name, out SoundCue cue)
        {
            if (_settings.Catalog != null) return _settings.Catalog.TryResolve(name, out cue);
            cue = null;
            return false;
        }

        public void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f)
        {
            if (cue == null) return;
            Enqueue(new SoundRequest { Cue = cue, Category = category, Kind = SoundPlaceKind.Position, Position = position, Volume = volume });
        }

        public void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f)
        {
            if (cue == null) return;
            Enqueue(new SoundRequest { Cue = cue, Category = category, Kind = SoundPlaceKind.Unit, Unit = unit, Volume = volume });
        }

        public void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f)
        {
            if (cue == null) return;
            Enqueue(new SoundRequest { Cue = cue, Category = category, Kind = SoundPlaceKind.Ui, Volume = volume });
        }

        void Enqueue(in SoundRequest request)
        {
            if (_disposed) return;
            _buffer.AddOneShot(request, ListenerPosition());
        }

        Vector3 ListenerPosition()
        {
            var listener = Listener;
            return listener == null ? Vector3.zero : SoundListenerRule.Pose(listener).position;
        }

        // ---- handle-bearing family (FR-5, FR-6; plan 4.6, D18): never merged, not counted in copies ----

        public SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f)
        {
            if (cue == null) return default;
            return Begin(new SoundRequest { Cue = cue, Category = category, Kind = SoundPlaceKind.Position, Position = position, Volume = volume, Loop = loop });
        }

        public SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f)
        {
            if (cue == null) return default;
            return Begin(new SoundRequest { Cue = cue, Category = category, Kind = SoundPlaceKind.Unit, Unit = unit, Volume = volume, Loop = loop });
        }

        public SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f)
        {
            if (cue == null) return default;
            return Begin(new SoundRequest { Cue = cue, Category = category, Kind = SoundPlaceKind.Ui, Volume = volume, Loop = loop });
        }

        // Reserves the voice slot (pending, no source yet) and buffers the request; the handle is returned at once.
        SoundHandle Begin(SoundRequest request)
        {
            if (_disposed) return default;
            int slot = _voices.Reserve();
            ref var v = ref _voices.At(slot);
            v.Pending = true;
            v.Loop = request.Loop;
            v.Cue = request.Cue;
            request.Slot = slot;
            request.Generation = v.Generation;
            _buffer.AddHandle(request);
            return new SoundHandle(slot, request.Generation);
        }

        public void Stop(SoundHandle handle)
        {
            if (!IsPlaying(handle)) return;
            if (_voices.At(handle.Slot).Pending) FreePending(handle.Slot, handle.Generation);
            else EndVoice(handle.Slot);
        }

        // True from the request until the sound is stopped, dropped or (for a non-loop) finished.
        public bool IsPlaying(SoundHandle handle)
        {
            return handle.IsValid && _voices.IsLive(handle.Slot, handle.Generation);
        }

        bool IsPending(in SoundRequest request)
        {
            return _voices.IsLive(request.Slot, request.Generation) && _voices.At(request.Slot).Pending;
        }

        // Cancels a pending handle-bearing request (buffered or parked: a parked one finds its slot not live later).
        void FreePending(int slot, int generation)
        {
            _buffer.CancelHandle(slot, generation);
            _voices.Free(slot);
        }

        // FR-5: loops stop at the end of the map scope; a loop still buffered or parked is cancelled.
        void StopLoops()
        {
            for (int slot = 0; slot < _voices.High; slot++)
            {
                ref var v = ref _voices.At(slot);
                if (!v.InUse || !v.Loop || v.FireAndForget) continue;
                if (v.Pending) FreePending(slot, v.Generation);
                else EndVoice(slot);
            }
        }

        // ---- preload (FR-4; the table owns the requests) ----

        public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map)
        {
            return _disposed ? default : _table.Preload(cues, scope);
        }

        public bool IsDone(PreloadHandle handle) => _table.IsDone(handle);
        public Awaitable WaitAsync(PreloadHandle handle) => _table.WaitAsync(handle);
        public void Release(PreloadHandle handle) => _table.Release(handle);

        // SPEC-0016 plano 4.4: o primeiro clipe de uma cue carregada, para quem toca na própria fonte (ambiente).
        // Não carrega nada: a cue precisa de um preload.
        internal bool TryGetClip(SoundCue cue, out AudioClip clip)
        {
            clip = !_disposed && _table.State(cue) == SoundLoadState.Ready ? _loader.Clip(cue, 0) : null;
            return clip != null;
        }

        // Stops every voice, drops what is buffered or parked, releases every preload and on-demand entry (so the
        // loader releases every handle) and destroys the pooled sources. Later calls are ignored.
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
#if UNITY_EDITOR
            _settings.Changed -= OnSettingsChanged;
#endif

            for (int slot = 0; slot < _voices.High; slot++)
            {
                ref var v = ref _voices.At(slot);
                if (!v.InUse) continue;
                if (v.Pending) _voices.Free(slot);
                else EndVoice(slot);
            }
            ClearParkedFrom(0);
            _buffer.Clear();
            _startedThisFrame.Clear();
            _table.ReleaseAll();
            _pool3D.Clear();
            _poolUi.Clear();
        }

        // ---- flush (plan 4.6 rules 1 to 5) ----

        void Flush(Vector3 listener)
        {
            for (int i = 0; i < _buffer.OneShotCount; i++)
            {
                var request = _buffer.GetOneShot(i);
                if (!Admit(request, listener, true)) continue;

                // Rule 5: the table checks the loader on this play (D19); a cue not loaded enters the on-demand list
                // (no hold) and starts loading; nothing waits on the loader.
                switch (_table.Request(request.Cue))
                {
                    case SoundLoadState.Ready:
                        StartVoice(request, true);
                        break;
                    case SoundLoadState.Loading:
                        Park(request);
                        break;
                    default:   // Failed: the loader's warning was given; the play is dropped
                        _counters.DroppedLoads++;
                        break;
                }
            }

            // Handle-bearing requests: never merged, no copy limit; a drop or failed start frees the reserved slot.
            for (int i = 0; i < _buffer.HandleCount; i++)
            {
                var request = _buffer.GetHandle(i);
                if (!IsPending(request)) continue;
                if (!Admit(request, listener, false))
                {
                    _voices.Free(request.Slot);
                    continue;
                }
                switch (_table.Request(request.Cue))
                {
                    case SoundLoadState.Ready:
                        if (!StartVoice(request, false)) _voices.Free(request.Slot);
                        break;
                    case SoundLoadState.Loading:
                        Park(request);
                        break;
                    default:
                        _counters.DroppedLoads++;
                        _voices.Free(request.Slot);
                        break;
                }
            }
        }

        // Rules 1 to 4, in order. A unit destroyed before the flush has no place: nothing to play, nothing counted.
        bool Admit(in SoundRequest request, Vector3 listener, bool fireAndForget)
        {
            var cue = request.Cue;
            if (request.Kind == SoundPlaceKind.Unit && request.Unit == null) return false;

            if (GivenVolume(request) <= 0f)
            {
                _counters.DroppedZeroVolume++;
                return false;
            }
            if (_master <= 0f || VolumeOf(CategoryOf(request)) <= 0f)
            {
                _counters.DroppedMuted++;
                return false;
            }
            if (request.Kind != SoundPlaceKind.Ui)
            {
                var p = request.Kind == SoundPlaceKind.Unit ? request.Unit.position : request.Position;
                float dx = p.x - listener.x;
                float dz = p.z - listener.z;
                float silent = _curves.MaxDistance;   // SilentCells x CellSize
                if (dx * dx + dz * dz >= silent * silent)
                {
                    _counters.DroppedSilent++;
                    return false;
                }
            }
            if (fireAndForget && _table.Copies(cue) >= cue.MaxCopies)
            {
                _counters.DroppedCopies++;
                return false;
            }
            return true;
        }

        float GivenVolume(in SoundRequest request)
        {
            return Mathf.Clamp01(request.Cue.BaseVolume) * Mathf.Clamp01(request.Volume);
        }

        SoundCategory CategoryOf(in SoundRequest request)
        {
            var cue = request.Cue;
            return request.Category != null ? request.Category : cue.Category != null ? cue.Category : _settings.DefaultCategory;
        }

        // ---- parked requests (FR-4 (3), D22, D23) ----

        void Park(in SoundRequest request)
        {
            if (_parkedCount == _parked.Length) Array.Resize(ref _parked, _parked.Length * 2);
            double delay = Math.Max(0f, _settings.LoadingDelayMs) / 1000.0;
            _parked[_parkedCount++] = new ParkedRequest { Request = request, Deadline = _clock.NowSeconds + delay };
        }

        // Polls the table's read-only state (never Request: an evicted cue is not loaded again for a parked one).
        // Ready by the deadline → plays; still Loading before it → waits; otherwise dropped, DroppedLoads.
        void ResumeParked()
        {
            if (_parkedCount == 0) return;
            double now = _clock.NowSeconds;
            int write = 0;
            for (int i = 0; i < _parkedCount; i++)
            {
                ref var p = ref _parked[i];
                var cue = p.Request.Cue;
                bool handle = p.Request.Generation != 0;
                if (handle && !IsPending(p.Request)) continue;   // stopped while parked: nothing to count
                var state = _table.State(cue);
                if (state == SoundLoadState.Loading && now < p.Deadline)
                {
                    _parked[write++] = p;
                    continue;
                }
                if (state == SoundLoadState.Ready && now <= p.Deadline && _loader.State(cue) == SoundLoadState.Ready)
                {
                    if (!handle) Resume(p.Request);
                    else if (!StartVoice(p.Request, false)) _voices.Free(p.Request.Slot);
                }
                else
                {
                    _counters.DroppedLoads++;
                    if (handle) _voices.Free(p.Request.Slot);
                }
            }
            ClearParkedFrom(write);
        }

        // D23: the copy limit holds at the start too; parked requests of one cue starting in one frame play once.
        void Resume(in SoundRequest request)
        {
            var cue = request.Cue;
            if (request.Kind == SoundPlaceKind.Unit && request.Unit == null) return;
            if (_startedThisFrame.Contains(cue)) return;   // merged into this frame's voice (FR-6 (b))
            if (_table.Copies(cue) >= cue.MaxCopies)
            {
                _counters.DroppedCopies++;
                return;
            }
            StartVoice(request, true);
        }

        void ClearParkedFrom(int count)
        {
            Array.Clear(_parked, count, _parkedCount - count);   // drop cue and unit references
            _parkedCount = count;
        }

        // A handle-bearing request (fireAndForget false) starts in the slot reserved at the request; false means no
        // voice was started and the caller frees that slot.
        bool StartVoice(in SoundRequest request, bool fireAndForget)
        {
            var cue = request.Cue;
            bool ui = request.Kind == SoundPlaceKind.Ui;

            Vector3 position = default;
            if (request.Kind == SoundPlaceKind.Unit)
            {
                if (request.Unit == null) return false;
                position = request.Unit.position;
            }
            else if (!ui) position = request.Position;

            int clipCount = cue.Clips != null && cue.Clips.Length > 0 ? cue.Clips.Length : 1;
            var clip = _loader.Clip(cue, _random.Next(clipCount));
            if (clip == null) return false;

            var category = CategoryOf(request);
            float given = GivenVolume(request);
            float pitch = 1f + (float)((_random.NextDouble() * 2.0 - 1.0) * cue.PitchVariation);
            bool own = request.Kind == SoundPlaceKind.Unit && Listener != null && request.Unit == Listener.OwnCharacter;

            var source = TakeSource(ui ? _poolUi : _pool3D);
            source.outputAudioMixerGroup = category != null ? category.Output : null;
            source.clip = clip;
            source.volume = given;
            source.pitch = pitch;
            source.priority = SoundPriority.Of(_priorityRule, cue.Priority, ui, own);
            source.loop = request.Loop && !fireAndForget;
            if (!ui) source.transform.position = new Vector3(position.x, 0f, position.z);
            source.Play();

            double now = _clock.NowSeconds;
            int slot = fireAndForget ? _voices.Reserve() : request.Slot;
            ref var v = ref _voices.At(slot);
            v.Pending = false;
            v.Source = source;
            v.Cue = cue;
            v.Category = category;
            v.Kind = request.Kind;
            v.Unit = request.Unit;
            v.GivenVolume = given;
            v.Ui = ui;
            v.FireAndForget = fireAndForget;
            v.Loop = source.loop;
            v.StartTime = now;
            v.EndTime = now + clip.length / Mathf.Max(pitch, 0.01f);
            _table.VoiceStarted(cue, fireAndForget);
            if (fireAndForget) _startedThisFrame.Add(cue);
            return true;
        }

        // Plan 4.6: a pooled source destroyed from outside (scene teardown) is replaced through the pool, with one
        // warning per call; a destroyed one taken from the pool is dropped, so the pool makes a new one.
        AudioSource TakeSource(ObjectPool<AudioSource> pool)
        {
            bool warned = false;
            while (true)   // ends: each Get pops one pooled source or creates a new, live one
            {
                var s = pool.Get();
                if (s != null) return s;
                if (warned) continue;
                warned = true;
                Debug.LogWarning("[Audio] a pooled AudioSource was destroyed from outside; replaced");
            }
        }

        // FR-5: a unit-placed voice follows its unit at (x, 0, z); once the unit is destroyed or inactive it stops
        // following for good and stays where it is (a pooled view reused later is not followed).
        void FollowUnits()
        {
            for (int slot = 0; slot < _voices.High; slot++)
            {
                ref var v = ref _voices.At(slot);
                if (!v.InUse || v.Kind != SoundPlaceKind.Unit || ReferenceEquals(v.Unit, null)) continue;
                var unit = v.Unit;
                if (unit == null || !unit.gameObject.activeInHierarchy)
                {
                    v.Unit = null;
                    continue;
                }
                if (v.Source == null) continue;
                var p = unit.position;
                v.Source.transform.position = new Vector3(p.x, 0f, p.z);
            }
        }

        // One-shots past their end time (the clock's, FR-6) are stopped, their source goes back to the pool and the
        // cue unloads when nothing else holds it.
        void EndFinishedVoices()
        {
            double now = _clock.NowSeconds;
            for (int slot = 0; slot < _voices.High; slot++)
            {
                ref var v = ref _voices.At(slot);
                if (!v.InUse || v.Pending || v.Loop || now < v.EndTime) continue;
                EndVoice(slot);
            }
        }

        void EndVoice(int slot)
        {
            ref var v = ref _voices.At(slot);
            var source = v.Source;
            var cue = v.Cue;
            bool fireAndForget = v.FireAndForget;
            bool ui = v.Ui;
            _voices.Free(slot);
            if (source != null) (ui ? _poolUi : _pool3D).Release(source);
            _table.VoiceEnded(cue, fireAndForget);
        }

        // Tamanho da célula dos dados espaciais em vigor. Vale em qualquer build: o WorldSoundBinding o confere com o mapa.
        public float SpatialCellSize => _spatialData.CellSize;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // ---- dev members (FR-8, plan 4.6, D21): compiled out of release builds ----

        // The spatial data in force: the session override if set, else the settings' (validated). A copy: the
        // dev commands edit it and pass it back to SetSpatialOverride.
        public SoundSpatialData SpatialInForce => CopyOf(_spatialData);

        // The catalog of the settings (the synthetic load picks its cues from it).
        internal SoundCatalog Catalog => _settings.Catalog;

        // The category with this Id (case-insensitive) among those the centre stores volumes for; null when none (/volume).
        public SoundCategory FindCategory(string id)
        {
            for (int i = 0; i < _categories.Count; i++)
            {
                var c = _categories[i];
                if (c != null && string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase)) return c;
            }
            return null;
        }

        // Session only; the whole data. Invalid: one warning, refused, the data in force kept.
        public bool SetSpatialOverride(in SoundSpatialData data)
        {
            if (!SoundSpatial.Validate(data, out string reason))
            {
                Debug.LogWarning("[Audio] spatial override refused (" + reason + "); data in force kept");
                return false;
            }
            _hasSpatialOverride = true;
            RebuildSpatial(CopyOf(data));
            return true;
        }

        // Back to the settings' distances, fall-off and blend shape.
        public void ClearSpatialOverride()
        {
            if (!_hasSpatialOverride) return;
            _hasSpatialOverride = false;
            RebuildSpatial(SoundSpatial.OrDefaults(_settings.Spatial));
        }

        // One record per started voice (a request still buffered or parked has no source and is not listed).
        public void FillDebug(List<SoundDebugInfo> into)
        {
            if (into == null) return;
            into.Clear();
            var listener = ListenerPosition();
            double now = _clock.NowSeconds;
            for (int slot = 0; slot < _voices.High; slot++)
            {
                ref var v = ref _voices.At(slot);
                if (!v.InUse || v.Pending || v.Source == null) continue;
                var source = v.Source;
                var info = new SoundDebugInfo
                {
                    CueName = v.Cue != null ? v.Cue.name : null,
                    Category = v.Category != null ? v.Category.Id : null,
                    GivenVolume = v.GivenVolume,
                    MinDistance = source.minDistance,
                    MaxDistance = source.maxDistance,
                    Rolloff = source.rolloffMode,
                    Priority = source.priority,
                    IsVirtual = source.isVirtual,
                    FireAndForget = v.FireAndForget,
                    Loop = v.Loop,
                    AgeSeconds = (float)(now - v.StartTime),
                };
                if (v.Ui)
                {
                    info.Place = "ui";
                    info.VolumeAtDistance = 1f;
                    info.SourceBlend = source.spatialBlend;
                }
                else
                {
                    info.Place = v.Kind == SoundPlaceKind.Unit ? "unit" : "point";
                    if (v.Kind == SoundPlaceKind.Unit && v.Unit != null) info.UnitName = v.Unit.name;
                    var p = source.transform.position;
                    float dx = p.x - listener.x;
                    float dz = p.z - listener.z;
                    float units = Mathf.Sqrt(dx * dx + dz * dz);
                    info.DistanceCells = units / _spatialData.CellSize;
                    info.VolumeAtDistance = SoundSpatial.VolumeAt(_curves, units);
                    info.BlendAtDistance = SoundSpatial.BlendAt(_curves, units);
                    info.SourceBlend = source.GetCustomCurve(AudioSourceCurveType.SpatialBlend).Evaluate(units / Mathf.Max(source.maxDistance, 0.0001f));
                }
                into.Add(info);
            }
        }

        // The centre-wide part of the F8 list: open preloads, loaded cues with memory, the on-demand list, the stored volumes
        // with the dB written to each mixer. `into` is cleared first.
        public void FillDebugState(SoundDebugState into)
        {
            if (into == null) return;
            into.Clear();
            _table.FillDebug(into);
            into.Volumes.Add(new SoundVolumeInfo { Name = "master", Volume = _master, Decibels = SoundMixerLevel.ToDecibels(_master) });
            for (int i = 0; i < _categories.Count; i++)
            {
                var c = _categories[i];
                if (c == null) continue;
                into.Volumes.Add(new SoundVolumeInfo { Name = c.Id, Volume = _categoryVolumes[i], Decibels = SoundMixerLevel.ToDecibels(_categoryVolumes[i]) });
            }
        }

        static SoundSpatialData CopyOf(in SoundSpatialData d)
        {
            var c = d;
            if (d.FallOff != null) c.FallOff = new AnimationCurve(d.FallOff.keys);
            if (d.BlendShape != null) c.BlendShape = new AnimationCurve(d.BlendShape.keys);
            return c;
        }

        // Rebuilds the curves once and re-applies them to every pooled 3D source, playing ones included (D6).
        void RebuildSpatial(in SoundSpatialData data)
        {
            _spatialData = data;
            _curves = SoundSpatial.Build(data);
            for (int i = 0; i < _sources3D.Count; i++)
                if (_sources3D[i] != null) SoundSourceConfig.Apply(_sources3D[i], _curves);
        }
#endif

#if UNITY_EDITOR
        // FR-12: the settings asset was edited; rebuild what comes from it. A dev override stays in force.
        void OnSettingsChanged()
        {
            if (_disposed) return;
            _priorityRule = _settings.Priority;
            if (!_hasSpatialOverride) RebuildSpatial(SoundSpatial.OrDefaults(_settings.Spatial));

            _master = Mathf.Clamp01(_settings.MasterVolume);
            if (_settings.Categories != null)
            {
                for (int i = 0; i < _settings.Categories.Length; i++)
                {
                    var c = _settings.Categories[i];
                    if (c.Category != null) StoreCategory(c.Category, c.Volume);
                }
            }
            if (_defaultsWritten)   // before the first Tick, the Tick writes them
            {
                WriteMaster();
                for (int i = 0; i < _categories.Count; i++) WriteCategory(_categories[i]);
            }
            VolumesChanged?.Invoke();
        }
#endif

        // ---- pools (FR-6 (e)) ----

        ObjectPool<AudioSource> MakePool(AudioSource prefab, bool threeD, int maxSize)
        {
            return new ObjectPool<AudioSource>(
                createFunc: () =>
                {
                    var s = Object.Instantiate(prefab, _root);
                    if (threeD)
                    {
                        SoundSourceConfig.Apply(s, _curves);
                        _sources3D.Add(s);
                    }
                    return s;
                },
                actionOnGet: s =>
                {
                    if (s != null) s.gameObject.SetActive(true);   // destroyed from outside: TakeSource replaces it
                },
                actionOnRelease: s =>
                {
                    if (s == null) return;
                    s.Stop();
                    s.clip = null;
                    s.loop = false;
                    s.gameObject.SetActive(false);
                },
                actionOnDestroy: s =>
                {
                    if (threeD) _sources3D.Remove(s);
                    if (s == null) return;
                    if (Application.isPlaying) Object.Destroy(s.gameObject);
                    else Object.DestroyImmediate(s.gameObject);   // edit mode (tests): Destroy is refused there
                },
                collectionCheck: false,
                defaultCapacity: 16,
                maxSize: maxSize);
        }

        static void Warm(ObjectPool<AudioSource> pool, int count)
        {
            if (count <= 0) return;
            var taken = new AudioSource[count];
            for (int i = 0; i < count; i++) taken[i] = pool.Get();
            for (int i = 0; i < count; i++) pool.Release(taken[i]);
        }
    }
}
