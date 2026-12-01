using UnityEngine;

namespace Uninarok.World.Dev
{
    /// <summary>What a sound dev command asks for (SPEC-0013 FR-8, PLAN-0013 4.10).</summary>
    public enum SoundCommandKind
    {
        PlayOnSelf,
        PlayAtCell,
        Volume,
        Range,
        RangeReset,
        FallOff,
        Blend,
    }

    /// <summary>A parsed /sound, /volume, /soundrange, /soundfalloff or /soundblend line.</summary>
    public readonly struct SoundCommand
    {
        public SoundCommandKind Kind { get; }
        /// <summary>The cue name (PlayOnSelf, PlayAtCell), quotes removed.</summary>
        public string Name { get; }
        public int CellX { get; }
        public int CellY { get; }
        /// <summary>The category name or "master" (Volume).</summary>
        public string Target { get; }
        /// <summary>The volume 0..1 (Volume).</summary>
        public float Value { get; }
        /// <summary>Both-ears, full-pan and silent distances in cells (Range).</summary>
        public float Radius { get; }
        public float FullPan { get; }
        public float Silent { get; }
        /// <summary>The shape points, x and y in [0, 1] (FallOff, Blend); "linear" gives the end points of the default line.</summary>
        public Vector2[] Points { get; }

        public SoundCommand(SoundCommandKind kind, string name, int cellX, int cellY, string target, float value,
            float radius, float fullPan, float silent, Vector2[] points)
        {
            Kind = kind;
            Name = name;
            CellX = cellX;
            CellY = cellY;
            Target = target;
            Value = value;
            Radius = radius;
            FullPan = fullPan;
            Silent = silent;
            Points = points;
        }

        /// <summary>Parses the arguments of the command <paramref name="verb"/> (sound, volume, soundrange, soundfalloff, soundblend; no slash).</summary>
        public static bool TryParse(string verb, string args, out SoundCommand cmd, out string error)
        {
            // Implemented by T10.2.
            throw new System.NotImplementedException();
        }

        /// <summary>Parses shape arguments (<c>linear</c> or at least two <c>x:y</c> points); <paramref name="blend"/> picks the linear line of the blend (0,0 to 1,1) or of the fall-off (0,1 to 1,0).</summary>
        public static bool TryParseShape(string args, bool blend, out Vector2[] points, out string error)
        {
            // Implemented by T10.2.
            throw new System.NotImplementedException();
        }
    }
}
