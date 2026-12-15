using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.World.View;

namespace Uninarok.World.Dev
{
    /// <summary>What the sound dev commands play and edit (the game's sound centre in the game, a fake in tests).</summary>
    internal interface ISoundDevBackend
    {
        /// <summary>False when the game has only the empty centre (no settings).</summary>
        bool HasCentre { get; }
        ISoundCentre Centre { get; }
        bool HasCharacter { get; }
        Transform OwnTransform { get; }
        bool HasMap { get; }
        bool InMap(int x, int y);
        Vector3 CellCenter(int x, int y);
        /// <summary>The priority the engine source gets for this cue (the priority rule applied).</summary>
        int PriorityOf(SoundCue cue, bool ownCharacter);
        /// <summary>Sets the master or a category volume; false when there is no such category.</summary>
        bool TrySetVolume(string target, float volume);
        SoundSpatialData SpatialInForce { get; }
        bool SetSpatialOverride(in SoundSpatialData data);
        void ClearSpatialOverride();
        /// <summary>The cues the synthetic load plays (the catalog's first ones); empty when there are none.</summary>
        IReadOnlyList<SoundCue> LoadCues => Array.Empty<SoundCue>();
        /// <summary>Engine units per cell, for the radii of the synthetic load.</summary>
        float CellSize => 0.5f;
    }

    /// <summary>
    /// <c>/sound</c>, <c>/volume</c>, <c>/soundrange</c>, <c>/soundfalloff</c>, <c>/soundblend</c>, <c>/soundpreload</c> and
    /// <c>/soundrelease</c> and <c>/soundload</c> (SPEC-0013 FR-8, PLAN-0013 4.10). Settings changes last for the session only. Dev only (assembly-level guard).
    /// </summary>
    internal sealed class SoundDevCommands
    {
        readonly ISoundDevBackend _backend;
        readonly List<PreloadHandle> _preloads = new List<PreloadHandle>(4);
        readonly SoundLoadDriver _load;

        internal SoundDevCommands(ISoundDevBackend backend, SoundLoadDriver load = null)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _load = load;
        }

        /// <summary>The preloads opened and not yet released (tests).</summary>
        internal int Preloads => _preloads.Count;

        /// <summary>Adds the sound commands to the command line of a world.</summary>
        internal static SoundDevCommands Register(DevCommandLine line, WorldBootstrap world)
        {
            var go = world.gameObject;
            if (!go.TryGetComponent<SoundLoadDriver>(out var load)) load = go.AddComponent<SoundLoadDriver>();
            var commands = new SoundDevCommands(new WorldSoundBackend(world), load);
            line.AddWithArguments("/playsound", a => commands.Run("sound", a));
            line.AddWithArguments("/volume", a => commands.Run("volume", a));
            line.AddWithArguments("/soundrange", a => commands.Run("soundrange", a));
            line.AddWithArguments("/soundfalloff", a => commands.Run("soundfalloff", a));
            line.AddWithArguments("/soundblend", a => commands.Run("soundblend", a));
            line.AddWithArguments("/soundpreload", commands.Preload);
            line.AddWithArguments("/soundrelease", a => commands.Release(a));
            line.AddWithArguments("/soundload", commands.Load);
            return commands;
        }

        /// <summary>Runs one of /sound, /volume, /soundrange, /soundfalloff, /soundblend (verb without the slash); returns the message to show.</summary>
        internal string Run(string verb, string args)
        {
            if (!SoundCommand.TryParse(verb, args, out var cmd, out var error)) return error;
            if (!_backend.HasCentre) return "sound is off (no sound settings)";
            switch (cmd.Kind)
            {
                case SoundCommandKind.PlayOnSelf:
                case SoundCommandKind.PlayAtCell:
                    return Play(cmd);
                case SoundCommandKind.Volume:
                    return Volume(cmd);
                case SoundCommandKind.Range:
                    return Range(cmd);
                case SoundCommandKind.RangeReset:
                    _backend.ClearSpatialOverride();
                    return "sound range, fall-off and blend are back to the settings'";
                case SoundCommandKind.FallOff:
                    return Shape(cmd, false);
                default:
                    return Shape(cmd, true);
            }
        }

        string Play(SoundCommand cmd)
        {
            bool self = cmd.Kind == SoundCommandKind.PlayOnSelf;
            if (!_backend.Centre.TryResolve(cmd.Name, out var cue) || cue == null) return "unknown sound: " + cmd.Name;
            if (self)
            {
                if (!_backend.HasCharacter) return "no character";
            }
            else
            {
                if (!_backend.HasMap) return "no map";
                if (!_backend.InMap(cmd.CellX, cmd.CellY)) return $"cell {cmd.CellX} {cmd.CellY} is outside the map";
            }

            if (self) _backend.Centre.PlayOn(cue, _backend.OwnTransform);
            else _backend.Centre.PlayAt(cue, _backend.CellCenter(cmd.CellX, cmd.CellY));
            return $"playing {KeyOf(cmd.Name)} (priority {_backend.PriorityOf(cue, self)})";
        }

        string Volume(SoundCommand cmd)
        {
            if (!_backend.TrySetVolume(cmd.Target, cmd.Value)) return "no sound category '" + cmd.Target + "'";
            return "volume " + cmd.Target + " is " + cmd.Value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        string Range(SoundCommand cmd)
        {
            var data = _backend.SpatialInForce;
            data.BothEarsRadiusCells = cmd.Radius;
            data.FullPanCells = cmd.FullPan;
            data.SilentCells = cmd.Silent;
            if (!SoundSpatial.Validate(data, out var reason)) return "refused: " + reason;
            if (!_backend.SetSpatialOverride(data)) return "refused (see the log)";
            return string.Format(CultureInfo.InvariantCulture, "sound range: both ears {0}, full pan {1}, silent {2} cells",
                cmd.Radius, cmd.FullPan, cmd.Silent);
        }

        string Shape(SoundCommand cmd, bool blend)
        {
            var data = _backend.SpatialInForce;
            var curve = LinearCurve(cmd.Points);
            if (blend) data.BlendShape = curve;
            else data.FallOff = curve;
            if (!SoundSpatial.Validate(data, out var reason)) return "refused: " + reason;
            if (!_backend.SetSpatialOverride(data)) return "refused (see the log)";

            var p = cmd.Points;
            float firstY = blend ? 0f : 1f, lastY = blend ? 1f : 0f;
            bool forced = p[0].x != 0f || p[p.Length - 1].x != 1f || p[0].y != firstY || p[p.Length - 1].y != lastY;
            var name = blend ? "blend" : "fall-off";
            return forced
                ? $"{name} set ({p.Length} points); the ends are forced to (0, {firstY}) and (1, {lastY})"
                : $"{name} set ({p.Length} points)";
        }

        /// <summary>Runs <c>/soundpreload</c>; returns the message to show.</summary>
        internal string Preload(string args)
        {
            if (!_backend.HasCentre) return "sound is off (no sound settings)";
            var names = SplitNames(args);
            if (names.Count == 0) return "usage: /soundpreload <name> ...";
            var cues = new List<SoundCue>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                if (!_backend.Centre.TryResolve(names[i], out var cue) || cue == null) return "unknown sound: " + names[i];
                cues.Add(cue);
            }
            var handle = _backend.Centre.Preload(cues, PreloadScope.Session);
            if (!handle.IsValid) return "nothing was preloaded (see the log)";
            _preloads.Add(handle);
            return "preloading " + cues.Count + (cues.Count == 1 ? " sound" : " sounds");
        }

        /// <summary>Runs <c>/soundrelease</c>; returns the message to show.</summary>
        internal string Release(string args)
        {
            if (args.Trim().Length != 0) return "/soundrelease takes nothing";
            int n = _preloads.Count;
            for (int i = 0; i < n; i++) _backend.Centre.Release(_preloads[i]);
            _preloads.Clear();
            return "released " + n + (n == 1 ? " preload" : " preloads");
        }

        /// <summary>Runs <c>/soundload on|off</c> (FR-9); returns the message to show.</summary>
        internal string Load(string args)
        {
            var arg = (args ?? string.Empty).Trim();
            bool on = string.Equals(arg, "on", StringComparison.OrdinalIgnoreCase);
            if (!on && !string.Equals(arg, "off", StringComparison.OrdinalIgnoreCase)) return "usage: /soundload on|off";
            if (_load == null || !_backend.HasCentre) return "sound is off (no sound settings)";
            if (!on)
                return _load.End() ? "sound load is off" : "sound load is not running";
            if (_load.Active) return "sound load is already on";
            if (!_backend.HasCharacter) return "no character";
            var cues = _backend.LoadCues;
            if (cues.Count == 0) return "no sounds in the catalog to play";
            if (!_load.Begin(_backend.Centre, _backend.OwnTransform, cues, _backend.CellSize)) return "sound load did not start";
            return "sound load is on: " + SoundLoadDriver.SourceCount + " moving sources, " + SoundLoadDriver.RequestsPerFrame + " requests per frame";
        }

        // Keys with linear tangents: the slope of the segment before is the in tangent, the one after the out tangent.
        static AnimationCurve LinearCurve(Vector2[] p)
        {
            var keys = new Keyframe[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                float inSlope = i > 0 ? Slope(p[i - 1], p[i]) : 0f;
                float outSlope = i < p.Length - 1 ? Slope(p[i], p[i + 1]) : 0f;
                keys[i] = new Keyframe(p[i].x, p[i].y, i > 0 ? inSlope : outSlope, outSlope);
            }
            return new AnimationCurve(keys);
        }

        static float Slope(Vector2 a, Vector2 b) => (b.y - a.y) / (b.x - a.x);

        // The canonical key as the catalog shows it: lower case, '/', no leading '/', no ".wav".
        static string KeyOf(string name)
        {
            var key = name.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
            return key.EndsWith(".wav", StringComparison.Ordinal) ? key.Substring(0, key.Length - 4) : key;
        }

        // Names separated by spaces; a name in quotes may hold spaces.
        static List<string> SplitNames(string args)
        {
            var list = new List<string>();
            var s = (args ?? string.Empty).Trim();
            int i = 0;
            while (i < s.Length)
            {
                if (char.IsWhiteSpace(s[i])) { i++; continue; }
                if (s[i] == '"')
                {
                    int close = s.IndexOf('"', i + 1);
                    if (close < 0) close = s.Length;
                    var quoted = s.Substring(i + 1, close - i - 1).Trim();
                    if (quoted.Length > 0) list.Add(quoted);
                    i = close + 1;
                }
                else
                {
                    int end = i;
                    while (end < s.Length && !char.IsWhiteSpace(s[end])) end++;
                    list.Add(s.Substring(i, end - i));
                    i = end;
                }
            }
            return list;
        }
    }

    /// <summary>The backend on the game's sound centre and a world.</summary>
    sealed class WorldSoundBackend : ISoundDevBackend
    {
        readonly WorldBootstrap _world;

        internal WorldSoundBackend(WorldBootstrap world) => _world = world;

        public bool HasCentre => SoundSystem.Game != null;
        public ISoundCentre Centre => SoundSystem.Centre;
        public bool HasCharacter => OwnTransform != null;
        public bool HasMap => _world.Map != null;
        public bool InMap(int x, int y) => _world.Map != null && _world.Map.InBounds(x, y);
        public Vector3 CellCenter(int x, int y) => _world.Map.CellCenter(x, y);

        public Transform OwnTransform
        {
            get
            {
                var model = _world.Session?.Model;
                var view = model != null ? _world.Presenter?.ViewOf(model.OwnId) : null;
                return view != null ? view.transform : null;
            }
        }

        public int PriorityOf(SoundCue cue, bool ownCharacter) => SoundPriority.Of(SoundPriorityRule.Default, cue.Priority, false, ownCharacter);

        public bool TrySetVolume(string target, float volume)
        {
            var game = SoundSystem.Game;
            if (game == null) return false;
            if (string.Equals(target, "master", StringComparison.OrdinalIgnoreCase))
            {
                game.SetMasterVolume(volume);
                return true;
            }
            var category = game.FindCategory(target);
            if (category == null) return false;
            game.SetCategoryVolume(category, volume);
            return true;
        }

        public IReadOnlyList<SoundCue> LoadCues
        {
            get
            {
                var cues = SoundSystem.Game?.Catalog != null ? SoundSystem.Game.Catalog.Cues : null;
                var list = new List<SoundCue>(LoadCueCount);
                for (int i = 0; cues != null && i < cues.Length && list.Count < LoadCueCount; i++)
                    if (cues[i] != null) list.Add(cues[i]);
                return list;
            }
        }

        const int LoadCueCount = 8;

        public float CellSize => SoundSystem.Game != null ? SoundSystem.Game.SpatialInForce.CellSize : 0.5f;

        public SoundSpatialData SpatialInForce => SoundSystem.Game.SpatialInForce;
        public bool SetSpatialOverride(in SoundSpatialData data) => SoundSystem.Game.SetSpatialOverride(data);
        public void ClearSpatialOverride() => SoundSystem.Game?.ClearSpatialOverride();
    }
}
