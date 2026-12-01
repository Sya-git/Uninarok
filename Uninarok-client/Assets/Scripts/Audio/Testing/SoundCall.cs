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
    }
}
