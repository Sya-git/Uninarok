using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.World.Dev;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0013 FR-8 (PLAN-0013 4.10): the messages and effects of the sound dev commands, over the fake centre.
    public class SoundDevCommandsTests
    {
        sealed class Backend : ISoundDevBackend
        {
            public readonly FakeSoundCentre Fake = new FakeSoundCentre();
            public bool HasCentre { get; set; } = true;
            public ISoundCentre Centre => Fake;
            public bool HasCharacter { get; set; } = true;
            public Transform OwnTransform { get; set; }
            public bool HasMap { get; set; } = true;
            public int Width = 20, Height = 20;
            public bool InMap(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, 0f, y + 0.5f);
            public int PriorityOf(SoundCue cue, bool ownCharacter) => ownCharacter ? cue.Priority - 64 : cue.Priority;
            public readonly Dictionary<string, float> Volumes = new Dictionary<string, float>();
            public bool TrySetVolume(string target, float volume)
            {
                if (target == "ambient") return false;   // backend sem a categoria
                Volumes[target] = volume;
                return true;
            }
            public SoundSpatialData Data = SoundSpatialData.Default;
            public int Sets, Clears;
            public SoundSpatialData SpatialInForce => Data;
            public bool SetSpatialOverride(in SoundSpatialData data) { Sets++; Data = data; return true; }
            public void ClearSpatialOverride() { Clears++; Data = SoundSpatialData.Default; }
        }

        Backend _b;
        SoundDevCommands _commands;
        SoundCue _cue;
        GameObject _own;

        [SetUp]
        public void SetUp()
        {
            _b = new Backend();
            _cue = ScriptableObject.CreateInstance<SoundCue>();
            _cue.Priority = 128;
            _b.Fake.Names["effect/ef_fire"] = _cue;
            _own = new GameObject("own");
            _b.OwnTransform = _own.transform;
            _commands = new SoundDevCommands(_b);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_own);
            Object.DestroyImmediate(_cue);
        }

        string Sound(string args) => _commands.Run("sound", args);

        [Test]
        public void Sound_OnSelf_PlaysOnOwnCharacter_AndSaysPlayingKeyWithPriority()
        {
            Assert.AreEqual("playing effect/ef_fire (priority 64)", Sound("Effect\\EF_Fire.wav"));
            Assert.AreEqual(1, _b.Fake.Calls.Count);
            Assert.AreEqual(SoundCallKind.PlayOn, _b.Fake.Calls[0].Kind);
            Assert.AreSame(_own.transform, _b.Fake.Calls[0].Unit);
        }

        [Test]
        public void Sound_AtCell_PlaysAtCellCentre()
        {
            Assert.AreEqual("playing effect/ef_fire (priority 128)", Sound("effect/ef_fire 3 4"));
            Assert.AreEqual(SoundCallKind.PlayAt, _b.Fake.Calls[0].Kind);
            Assert.AreEqual(new Vector3(3.5f, 0f, 4.5f), _b.Fake.Calls[0].Position);
        }

        [Test]
        public void Sound_UnknownName_NoCharacter_NoMap_OutsideMap_Off()
        {
            Assert.AreEqual("unknown sound: nope", Sound("nope"));
            _b.HasCharacter = false;
            Assert.AreEqual("no character", Sound("effect/ef_fire"));
            _b.HasMap = false;
            Assert.AreEqual("no map", Sound("effect/ef_fire 1 1"));
            _b.HasMap = true;
            Assert.AreEqual("cell 20 0 is outside the map", Sound("effect/ef_fire 20 0"));
            Assert.AreEqual("cell -1 5 is outside the map", Sound("effect/ef_fire -1 5"));
            Assert.AreEqual(0, _b.Fake.Calls.Count);
            _b.HasCentre = false;
            StringAssert.StartsWith("sound is off", Sound("effect/ef_fire"));
            StringAssert.StartsWith("usage", Sound(""));
        }

        [Test]
        public void Volume_SetsAndPrintsNewValue_UnknownCategoryRefused()
        {
            Assert.AreEqual("volume units is 0", _commands.Run("volume", "units 0"));
            Assert.AreEqual(0f, _b.Volumes["units"]);
            Assert.AreEqual("volume master is 0.5", _commands.Run("volume", "MASTER 0.5"));
            Assert.AreEqual("volume music is 0.25", _commands.Run("volume", "Music 0.25"));
            Assert.AreEqual(0.25f, _b.Volumes["music"]);
            Assert.AreEqual("no sound category 'ambient'", _commands.Run("volume", "ambient 1"));
            StringAssert.Contains("unknown category 'voice'", _commands.Run("volume", "voice 1"));
            StringAssert.Contains("0 to 1", _commands.Run("volume", "ui 2"));
        }

        [Test]
        public void Range_EditsOnlyTheDistances_AndAccumulatesWithShapes()
        {
            _commands.Run("soundfalloff", "0:1 0.5:0.2 1:0");
            var fall = _b.Data.FallOff;
            Assert.AreEqual(3, fall.length);
            Assert.AreEqual("sound range: both ears 4, full pan 12, silent 18 cells", _commands.Run("soundrange", "4 12 18"));
            Assert.AreEqual(4f, _b.Data.BothEarsRadiusCells);
            Assert.AreEqual(12f, _b.Data.FullPanCells);
            Assert.AreEqual(18f, _b.Data.SilentCells);
            Assert.AreEqual(3, _b.Data.FallOff.length, "the fall-off of the earlier edit stays");
            Assert.AreEqual(0.5f, _b.Data.CellSize);
        }

        [Test]
        public void Range_Invalid_RefusedWithReason_DataKept()
        {
            var message = _commands.Run("soundrange", "10 5 20");
            StringAssert.StartsWith("refused: ", message);
            StringAssert.Contains("both-ears", message);
            Assert.AreEqual(0, _b.Sets);
            Assert.AreEqual(5f, _b.Data.BothEarsRadiusCells);
        }

        [Test]
        public void RangeReset_ClearsTheOverride()
        {
            StringAssert.Contains("back to the settings", _commands.Run("soundrange", "reset"));
            Assert.AreEqual(1, _b.Clears);
        }

        [Test]
        public void FallOff_Linear_AndPoints_BuildTheCurve()
        {
            Assert.AreEqual("fall-off set (2 points)", _commands.Run("soundfalloff", "linear"));
            Assert.AreEqual(1f, _b.Data.FallOff.Evaluate(0f), 1e-4f);
            Assert.AreEqual(0.5f, _b.Data.FallOff.Evaluate(0.5f), 1e-4f);
            Assert.AreEqual("fall-off set (3 points)", _commands.Run("soundfalloff", "0:1 0.5:0.25 1:0"));
            Assert.AreEqual(0.25f, _b.Data.FallOff.Evaluate(0.5f), 1e-4f);
            Assert.AreEqual(0.625f, _b.Data.FallOff.Evaluate(0.25f), 1e-3f);
        }

        [Test]
        public void Blend_EndsDiffering_AreAcceptedAndSaidToBeForced()
        {
            var message = _commands.Run("soundblend", "0.2:0.3 0.8:0.9");
            StringAssert.Contains("blend set (2 points)", message);
            StringAssert.Contains("forced", message);
            Assert.AreEqual(2, _b.Data.BlendShape.length);
        }

        [Test]
        public void Shape_Bad_RefusedWithReason()
        {
            StringAssert.Contains("increasing", _commands.Run("soundfalloff", "0.5:1 0.2:0"));
            StringAssert.Contains("at least two", _commands.Run("soundblend", "0:0"));
            Assert.AreEqual(0, _b.Sets);
        }

        [Test]
        public void Preload_KeepsHandle_UnknownRefusedWhole_ReleaseReleasesAll()
        {
            Assert.AreEqual("unknown sound: nope", PreloadRun("effect/ef_fire nope"));
            Assert.AreEqual(0, _commands.Preloads);
            Assert.AreEqual("preloading 1 sound", PreloadRun("effect/ef_fire"));
            Assert.AreEqual("preloading 1 sound", PreloadRun("\"effect/ef_fire\""));
            Assert.AreEqual(2, _commands.Preloads);
            Assert.AreEqual(PreloadScope.Session, _b.Fake.Calls[0].Scope);
            Assert.AreEqual("released 2 preloads", ReleaseRun(""));
            Assert.AreEqual(0, _commands.Preloads);
            Assert.AreEqual(2, _b.Fake.Calls.FindAll(c => c.Kind == SoundCallKind.Release).Count);
            Assert.AreEqual("released 0 preloads", ReleaseRun(""));
        }

        string PreloadRun(string args) => _commands.Preload(args);
        string ReleaseRun(string args) => _commands.Release(args);
    }
}
