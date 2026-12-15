using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Uninarok.Audio;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// The sounds playing now (SPEC-0013 FR-8; PLAN-0013 4.10): F8 lists every voice with its distance, the volume and blend on
    /// the curves in force, the source's settings and priority, then the counters, open preloads, loaded cues, the on-demand
    /// list, the stored volumes and the resident sound memory. The text is made anew four times a second from
    /// <see cref="SoundCentre.FillDebug"/> and <see cref="SoundCentre.FillDebugState"/>. Dev only.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class SoundDebugView : MonoBehaviour
    {
        const float RefreshSeconds = 0.25f;
        internal const int MaxLines = 30;

        readonly StringBuilder _builder = new StringBuilder(8192);
        readonly List<SoundDebugInfo> _voices = new List<SoundDebugInfo>(64);
        readonly SoundDebugState _state = new SoundDebugState();
        GameObject _canvas;
        Text _label;
        float _refreshAt;
        bool _shown;
        SoundLoadDriver _load;

        public bool Shown
        {
            get => _shown;
            set
            {
                _shown = value;
                _refreshAt = 0f;
                if (_canvas != null) _canvas.SetActive(value);
            }
        }

        void Awake() => TryGetComponent(out _load);

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.ctrlKey.isPressed && keyboard.shiftKey.isPressed && keyboard.f8Key.wasPressedThisFrame) Shown = !Shown;
            if (!Shown || Time.unscaledTime < _refreshAt) return;
            _refreshAt = Time.unscaledTime + RefreshSeconds;
            Refresh();
        }

        internal void Refresh()
        {
            var game = SoundSystem.Game;
            _builder.Clear();
            if (game == null) _builder.Append("sound is off (no sound settings)");
            else
            {
                game.FillDebug(_voices);
                game.FillDebugState(_state);
                Write(_builder, _voices, _state, game.Counters, _load != null ? _load.RequestsLastFrame : 0);
            }
            EnsureCanvas();
            _label.text = _builder.ToString();
        }

        static string F(float v, string format = "0.00") => v.ToString(format, CultureInfo.InvariantCulture);

        /// <summary>The whole readout of the playing voices and the centre's state.</summary>
        internal static void Write(StringBuilder b, List<SoundDebugInfo> voices, SoundDebugState state, SoundCounters counters, int requestsPerFrame = 0)
        {
            if (voices.Count == 0) b.Append("no sounds playing\n");
            else
            {
                b.Append("sounds ").Append(voices.Count).Append('\n');
                for (int i = 0; i < voices.Count; i++)
                {
                    if (i >= MaxLines)
                    {
                        b.Append("...\n");
                        break;
                    }
                    WriteVoice(b, voices[i]);
                }
            }

            if (counters != null)
            {
                b.Append("dropped: loads ").Append(counters.DroppedLoads).Append("  copies ").Append(counters.DroppedCopies)
                 .Append("  silent ").Append(counters.DroppedSilent).Append("  zero ").Append(counters.DroppedZeroVolume)
                 .Append("  muted ").Append(counters.DroppedMuted).Append("  load failures ").Append(counters.LoadFailures).Append('\n');
            }

            if (requestsPerFrame > 0) b.Append("synthetic load: ").Append(requestsPerFrame).Append(" requests per frame\n");

            b.Append("preloads ").Append(state.Preloads.Count);
            for (int i = 0; i < state.Preloads.Count; i++)
            {
                var p = state.Preloads[i];
                b.Append("  [").Append(p.Scope == PreloadScope.Session ? "session " : "map ").Append(p.Cues).Append(" cues, ")
                 .Append(p.Done ? "done" : "loading").Append(']');
            }
            b.Append('\n');

            b.Append("loaded cues ").Append(state.LoadedCues.Count).Append('\n');
            for (int i = 0; i < state.LoadedCues.Count; i++)
            {
                if (i >= MaxLines)
                {
                    b.Append("...\n");
                    break;
                }
                var c = state.LoadedCues[i];
                b.Append("  ").Append(c.Name).Append("  ").Append(c.State == SoundLoadState.Ready ? "ready" : c.State.ToString().ToLowerInvariant())
                 .Append("  holds ").Append(c.Holds).Append("  playing ").Append(c.Playing);
                if (c.Always) b.Append("  always");
                b.Append("  ").Append(Kib(c.Bytes)).Append('\n');
            }

            b.Append("on demand ").Append(state.OnDemand.Count).Append('/').Append(state.OnDemandCapacity).Append(" (oldest first)");
            for (int i = 0; i < state.OnDemand.Count; i++) b.Append(i == 0 ? ": " : ", ").Append(state.OnDemand[i]);
            b.Append('\n');

            b.Append("volumes:");
            for (int i = 0; i < state.Volumes.Count; i++)
            {
                var v = state.Volumes[i];
                b.Append("  ").Append(v.Name).Append(' ').Append(F(v.Volume)).Append(" (").Append(F(v.Decibels, "0.0")).Append(" dB)");
            }
            b.Append('\n');
            b.Append("resident sound memory ").Append(Kib(state.ResidentBytes)).Append('\n');
        }

        static void WriteVoice(StringBuilder b, in SoundDebugInfo v)
        {
            b.Append(v.CueName).Append("  ").Append(v.Category).Append("  ");
            switch (v.Place)
            {
                case "unit": b.Append("unit ").Append(v.UnitName ?? "(gone)"); break;
                default: b.Append(v.Place); break;
            }
            if (v.Place != "ui") b.Append("  dist ").Append(F(v.DistanceCells, "0.0")).Append(" cells");
            b.Append("  vol ").Append(F(v.GivenVolume)).Append("  at-dist ").Append(F(v.VolumeAtDistance))
             .Append("  blend ").Append(F(v.BlendAtDistance)).Append(" (source ").Append(F(v.SourceBlend)).Append(")")
             .Append("  min ").Append(F(v.MinDistance, "0.0")).Append("  max ").Append(F(v.MaxDistance, "0.0"))
             .Append("  ").Append(v.Rolloff)
             .Append("  prio ").Append(v.Priority).Append(v.IsVirtual ? " virtual" : "")
             .Append(v.FireAndForget ? "  one-shot" : "  handle").Append(v.Loop ? " loop" : "")
             .Append("  age ").Append(F(v.AgeSeconds)).Append(" s\n");
        }

        static string Kib(long bytes) => F(bytes / 1024f, "0.0") + " KiB";

        void EnsureCanvas()
        {
            if (_canvas != null) return;
            _canvas = new GameObject("Sound Debug View");
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var panel = new GameObject("Panel");
            panel.transform.SetParent(_canvas.transform, false);
            var back = panel.AddComponent<Image>();
            back.color = new Color(0f, 0f, 0f, 0.6f);
            back.raycastTarget = false;
            var group = panel.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(8, 8, 6, 6);
            var fit = panel.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);   // bottom right: F9 is top left, F10 top right, F11 bottom left
            rect.anchoredPosition = new Vector2(-10f, 10f);
            var text = new GameObject("Text");
            text.transform.SetParent(panel.transform, false);
            _label = text.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 13;
            _label.color = Color.white;
            _label.raycastTarget = false;
            _canvas.SetActive(_shown);
        }
    }
}
