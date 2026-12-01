using UnityEngine;

namespace Uninarok.Audio.Testing
{
    // SPEC-0013 FR-10, plan 4.11. The kind of call a FakeSoundCentre recorded.
    public enum SoundCallKind : byte { PlayAt, PlayOn, PlayUi, StartAt, StartOn, StartUi, Stop, Preload, Release }

    // One recorded call. Category is the resolved one (argument or the cue category). HasHandle marks a Start* call and its Stop.
    public readonly struct SoundCall
    {
        public readonly SoundCallKind Kind;
        public readonly SoundCue Cue;
        public readonly SoundCategory Category;
        public readonly Vector3 Position;
        public readonly Transform Unit;
        public readonly float Volume;
        public readonly bool HasHandle;
        public readonly bool Loop;
        public readonly SoundHandle Handle;
        public readonly PreloadHandle Preload;
        public readonly PreloadScope Scope;
        public readonly SoundCue[] Cues;

        public SoundCall(SoundCallKind kind, SoundCue cue = null, SoundCategory category = null, Vector3 position = default,
            Transform unit = null, float volume = 1f, bool hasHandle = false, bool loop = false, SoundHandle handle = default,
            PreloadHandle preload = default, PreloadScope scope = default, SoundCue[] cues = null)
        {
            Kind = kind;
            Cue = cue;
            Category = category;
            Position = position;
            Unit = unit;
            Volume = volume;
            HasHandle = hasHandle;
            Loop = loop;
            Handle = handle;
            Preload = preload;
            Scope = scope;
            Cues = cues;
        }
    }
}
