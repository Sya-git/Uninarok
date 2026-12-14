using System;
using System.Globalization;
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

        static readonly string[] Targets = { "master", "effects", "units", "ui", "music", "ambient" };

        /// <summary>Parses the arguments of the command <paramref name="verb"/> (sound, volume, soundrange, soundfalloff, soundblend; no slash).</summary>
        public static bool TryParse(string verb, string args, out SoundCommand cmd, out string error)
        {
            cmd = default;
            error = null;
            var rest = (args ?? string.Empty).Trim();
            switch ((verb ?? string.Empty).ToLowerInvariant())
            {
                case "sound":
                    return TryParseSound(rest, out cmd, out error);
                case "volume":
                    return TryParseVolume(rest, out cmd, out error);
                case "soundrange":
                    return TryParseRange(rest, out cmd, out error);
                case "soundfalloff":
                case "soundblend":
                {
                    var blend = string.Equals(verb, "soundblend", StringComparison.OrdinalIgnoreCase);
                    if (!TryParseShape(rest, blend, out var points, out error)) return false;
                    cmd = new SoundCommand(blend ? SoundCommandKind.Blend : SoundCommandKind.FallOff, null, 0, 0, null, 0f, 0f, 0f, 0f, points);
                    return true;
                }
                default:
                    error = "unknown sound command: " + verb;
                    return false;
            }
        }

        static bool TryParseSound(string rest, out SoundCommand cmd, out string error)
        {
            cmd = default;
            error = null;
            const string usage = "usage: /playsound <name> [x y]";

            // From the end: two integers are a cell, the rest is the name (quotes allowed).
            var hasCell = false;
            int cellX = 0, cellY = 0;
            if (TryPopToken(rest, out var h1, out var tokY)
                && TryPopToken(h1, out var h2, out var tokX)
                && int.TryParse(tokY, NumberStyles.Integer, CultureInfo.InvariantCulture, out cellY)
                && int.TryParse(tokX, NumberStyles.Integer, CultureInfo.InvariantCulture, out cellX))
            {
                hasCell = true;
                rest = h2;
            }

            var quoted = rest.Length >= 2 && rest[0] == '"' && rest[rest.Length - 1] == '"';
            var name = quoted ? rest.Substring(1, rest.Length - 2).Trim() : rest;
            if (name.Length == 0)
            {
                error = usage;
                return false;
            }

            cmd = hasCell
                ? new SoundCommand(SoundCommandKind.PlayAtCell, name, cellX, cellY, null, 0f, 0f, 0f, 0f, null)
                : new SoundCommand(SoundCommandKind.PlayOnSelf, name, 0, 0, null, 0f, 0f, 0f, 0f, null);
            return true;
        }

        static bool TryParseVolume(string rest, out SoundCommand cmd, out string error)
        {
            cmd = default;
            error = null;
            var parts = Split(rest);
            if (parts.Length != 2)
            {
                error = "usage: /volume <category|master> <0..1>";
                return false;
            }

            var target = parts[0].ToLowerInvariant();
            if (Array.IndexOf(Targets, target) < 0)
            {
                error = "unknown category '" + parts[0] + "' (master, effects, units, ui, music, ambient)";
                return false;
            }

            if (!TryNumber(parts[1], out var value))
            {
                error = "'" + parts[1] + "' is not a number";
                return false;
            }

            if (value < 0f || value > 1f)
            {
                error = "the volume must be from 0 to 1";
                return false;
            }

            cmd = new SoundCommand(SoundCommandKind.Volume, null, 0, 0, target, value, 0f, 0f, 0f, null);
            return true;
        }

        static bool TryParseRange(string rest, out SoundCommand cmd, out string error)
        {
            cmd = default;
            error = null;
            var parts = Split(rest);
            if (parts.Length == 1 && string.Equals(parts[0], "reset", StringComparison.OrdinalIgnoreCase))
            {
                cmd = new SoundCommand(SoundCommandKind.RangeReset, null, 0, 0, null, 0f, 0f, 0f, 0f, null);
                return true;
            }

            if (parts.Length != 3)
            {
                error = "usage: /soundrange <both-ears> <full-pan> <silent> | /soundrange reset";
                return false;
            }

            var v = new float[3];
            for (var i = 0; i < 3; i++)
            {
                if (!TryNumber(parts[i], out v[i]))
                {
                    error = "'" + parts[i] + "' is not a number";
                    return false;
                }
            }

            cmd = new SoundCommand(SoundCommandKind.Range, null, 0, 0, null, 0f, v[0], v[1], v[2], null);
            return true;
        }

        /// <summary>Parses shape arguments (<c>linear</c> or at least two <c>x:y</c> points); <paramref name="blend"/> picks the linear line of the blend (0,0 to 1,1) or of the fall-off (0,1 to 1,0).</summary>
        public static bool TryParseShape(string args, bool blend, out Vector2[] points, out string error)
        {
            points = null;
            error = null;
            var parts = Split((args ?? string.Empty).Trim());
            if (parts.Length == 0)
            {
                error = "usage: linear or at least two x:y points";
                return false;
            }

            if (parts.Length == 1 && string.Equals(parts[0], "linear", StringComparison.OrdinalIgnoreCase))
            {
                points = blend
                    ? new[] { new Vector2(0f, 0f), new Vector2(1f, 1f) }
                    : new[] { new Vector2(0f, 1f), new Vector2(1f, 0f) };
                return true;
            }

            if (parts.Length < 2)
            {
                error = "give at least two x:y points (or linear)";
                return false;
            }

            var list = new Vector2[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                var colon = parts[i].IndexOf(':');
                if (colon <= 0 || colon != parts[i].LastIndexOf(':') || colon == parts[i].Length - 1)
                {
                    error = "'" + parts[i] + "' is not an x:y point";
                    return false;
                }

                if (!TryNumber(parts[i].Substring(0, colon), out var x) || !TryNumber(parts[i].Substring(colon + 1), out var y))
                {
                    error = "'" + parts[i] + "' has a value that is not a number";
                    return false;
                }

                if (x < 0f || x > 1f || y < 0f || y > 1f)
                {
                    error = "x and y must be from 0 to 1 (" + parts[i] + ")";
                    return false;
                }

                if (i > 0 && x <= list[i - 1].x)
                {
                    error = "x must be strictly increasing (" + parts[i] + ")";
                    return false;
                }

                list[i] = new Vector2(x, y);
            }

            points = list;
            return true;
        }

        static string[] Split(string s)
        {
            return s.Length == 0 ? Array.Empty<string>() : s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        }

        static bool TryNumber(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        // Splits the last whitespace-delimited token off s; head is trimmed of trailing whitespace.
        static bool TryPopToken(string s, out string head, out string token)
        {
            var end = s.Length;
            while (end > 0 && char.IsWhiteSpace(s[end - 1])) end--;
            var start = end;
            while (start > 0 && !char.IsWhiteSpace(s[start - 1])) start--;
            if (start == end)
            {
                head = s;
                token = null;
                return false;
            }
            token = s.Substring(start, end - start);
            head = s.Substring(0, start).TrimEnd();
            return true;
        }
    }
}
