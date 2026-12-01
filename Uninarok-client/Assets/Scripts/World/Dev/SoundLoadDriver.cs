using System.Collections.Generic;
using UnityEngine;
using Uninarok.Audio;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// <c>/soundload</c> (SPEC-0013 FR-9, PLAN-0013 4.10): a synthetic load for the sound centre. While on, 300 hidden transforms
    /// (no unit, no sprite) move on circles around the own character and, every frame, 64 requests mixing <c>PlayAt</c> and
    /// <c>PlayOn</c> go to the centre from a fixed list of cues that were preloaded first. Its own work is outside the
    /// <c>Sound.*</c> profiler markers. Dev only (assembly-level guard); main thread.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class SoundLoadDriver : MonoBehaviour
    {
        internal const int SourceCount = 300;
        internal const int RequestsPerFrame = 64;

        const string RootName = "Sound Load";

        ISoundCentre _centre;
        Transform _own;
        float _cellSize;
        SoundCue[] _cues;
        PreloadHandle _preload;
        GameObject _root;
        Transform[] _sources;
        float[] _radius;       // world units
        float[] _speed;        // radians per second
        float[] _angle;
        int _next;             // rotates over the sources so every one is asked in turn
        int _cueNext;

        /// <summary>True while the load runs.</summary>
        public bool Active => _root != null;

        /// <summary>The requests the last frame sent (0 when off); shown in the F8 counters.</summary>
        public int RequestsLastFrame { get; private set; }

        /// <summary>The moving transforms (tests); empty when off.</summary>
        internal int SourceTransforms => _sources == null ? 0 : _sources.Length;

        /// <summary>Starts the load; false when it already runs or there is nothing to play.</summary>
        internal bool Begin(ISoundCentre centre, Transform own, IReadOnlyList<SoundCue> cues, float cellSize)
        {
            if (Active || centre == null || own == null || cues == null) return false;
            var list = new List<SoundCue>(cues.Count);
            for (int i = 0; i < cues.Count; i++)
                if (cues[i] != null && !list.Contains(cues[i])) list.Add(cues[i]);
            if (list.Count == 0) return false;

            _centre = centre;
            _own = own;
            _cellSize = cellSize > 0f ? cellSize : 0.5f;
            _cues = list.ToArray();
            _preload = centre.Preload(_cues, PreloadScope.Session);

            _root = new GameObject(RootName) { hideFlags = HideFlags.HideInHierarchy };
            _sources = new Transform[SourceCount];
            _radius = new float[SourceCount];
            _speed = new float[SourceCount];
            _angle = new float[SourceCount];
            for (int i = 0; i < SourceCount; i++)
            {
                var t = new GameObject("source " + i).transform;
                t.SetParent(_root.transform, false);
                _sources[i] = t;
                _radius[i] = (2f + i % 25) * _cellSize;                    // 2 to 26 cells
                _speed[i] = (0.2f + (i % 7) * 0.1f) * (i % 2 == 0 ? 1f : -1f);
                _angle[i] = i * 2.399963f;                                 // spread by the golden angle
            }
            _next = 0;
            _cueNext = 0;
            RequestsLastFrame = 0;
            Place(0f);
            return true;
        }

        /// <summary>Stops the load and destroys its transforms; false when it was not running.</summary>
        internal bool End()
        {
            if (!Active) return false;
            if (_preload.IsValid) _centre.Release(_preload);
            _preload = default;
            if (Application.isPlaying) Destroy(_root);
            else DestroyImmediate(_root);
            _root = null;
            _sources = null;
            _centre = null;
            _own = null;
            RequestsLastFrame = 0;
            return true;
        }

        void Update() => Tick(Time.deltaTime);

        /// <summary>One frame of the load: moves the transforms and sends the requests.</summary>
        internal void Tick(float deltaTime)
        {
            if (!Active) return;
            if (_own == null)
            {
                End();
                return;
            }
            Place(deltaTime);
            for (int r = 0; r < RequestsPerFrame; r++)
            {
                int index = _next;
                _next = (_next + 1) % SourceCount;
                var cue = _cues[_cueNext];
                _cueNext = (_cueNext + 1) % _cues.Length;
                if ((r & 1) == 0) _centre.PlayAt(cue, _sources[index].position);
                else _centre.PlayOn(cue, _sources[index]);
            }
            RequestsLastFrame = RequestsPerFrame;
        }

        void Place(float deltaTime)
        {
            var centre = _own.position;
            for (int i = 0; i < _sources.Length; i++)
            {
                _angle[i] += _speed[i] * deltaTime;
                float a = _angle[i];
                _sources[i].position = new Vector3(centre.x + Mathf.Cos(a) * _radius[i], centre.y, centre.z + Mathf.Sin(a) * _radius[i]);
            }
        }

        void OnDestroy() => End();
    }
}
