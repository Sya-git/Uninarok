using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Uninarok.Audio;
using Uninarok.World.Dev;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0013 FR-8 (PLAN-0013 4.10): the F8 list. The text is the pure function SoundDebugView.Write; the state of
    // the centre is checked in SoundDebugStateTests.
    public class SoundDebugViewTests
    {
        static string Text(List<SoundDebugInfo> voices, SoundDebugState state = null)
        {
            var b = new StringBuilder();
            SoundDebugView.Write(b, voices, state ?? new SoundDebugState(), new SoundCounters());
            return b.ToString();
        }

        [Test]
        public void Write_Voice_ShowsDistanceBlendFallOffAndSourceSettings()
        {
            var voices = new List<SoundDebugInfo>
            {
                new SoundDebugInfo
                {
                    CueName = "effect/ef_fire", Category = "effects", Place = "unit", UnitName = "Hero",
                    DistanceCells = 10f, GivenVolume = 0.75f, VolumeAtDistance = 0.33f, BlendAtDistance = 0.5f, SourceBlend = 0.49f,
                    MinDistance = 4f, MaxDistance = 40f, Rolloff = AudioRolloffMode.Custom, Priority = 64, IsVirtual = true,
                    FireAndForget = true, AgeSeconds = 1.5f,
                },
            };

            string text = Text(voices);

            StringAssert.StartsWith("sounds 1\n", text);
            StringAssert.Contains("effect/ef_fire  effects  unit Hero", text);
            StringAssert.Contains("dist 10.0 cells", text);
            StringAssert.Contains("vol 0.75  at-dist 0.33", text);
            StringAssert.Contains("blend 0.50 (source 0.49)", text);
            StringAssert.Contains("min 4.0  max 40.0  Custom", text);
            StringAssert.Contains("prio 64 virtual", text);
            StringAssert.Contains("one-shot", text);
            StringAssert.Contains("age 1.50 s", text);
        }

        [Test]
        public void Write_UiVoice_HasNoDistance_AndNoPlayingIsSaid()
        {
            var voices = new List<SoundDebugInfo> { new SoundDebugInfo { CueName = "ui/click", Category = "ui", Place = "ui", VolumeAtDistance = 1f } };
            StringAssert.DoesNotContain("cells", Text(voices));
            StringAssert.StartsWith("no sounds playing\n", Text(new List<SoundDebugInfo>()));
        }

        [Test]
        public void Write_State_ShowsPreloadsCuesOnDemandVolumesAndMemory()
        {
            var state = new SoundDebugState();
            state.Preloads.Add(new SoundPreloadInfo { Scope = PreloadScope.Map, Cues = 3, Done = false });
            state.LoadedCues.Add(new SoundCueInfo { Name = "a", State = SoundLoadState.Ready, Holds = 1, Playing = 2, Always = true, Bytes = 2048 });
            state.OnDemand.Add("old");
            state.OnDemand.Add("new");
            state.OnDemandCapacity = 8;
            state.Volumes.Add(new SoundVolumeInfo { Name = "master", Volume = 0.5f, Decibels = -6.02f });
            state.ResidentBytes = 2048;

            string text = Text(new List<SoundDebugInfo>(), state);

            StringAssert.Contains("dropped: loads 0", text);
            StringAssert.Contains("preloads 1  [map 3 cues, loading]", text);
            StringAssert.Contains("a  ready  holds 1  playing 2  always  2.0 KiB", text);
            StringAssert.Contains("on demand 2/8 (oldest first): old, new", text);
            StringAssert.Contains("master 0.50 (-6.0 dB)", text);
            StringAssert.Contains("resident sound memory 2.0 KiB", text);
        }
    }
}
