using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Effects;
using Uninarok.Map;
using Uninarok.World.Dev;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0012 FR-8 (PLAN-0012 4.8): messages and the list of handles /effect started, over a fake backend.
    public class EffectDevCommandsTests
    {
        sealed class Fake : IEffectBackend
        {
            public bool HasSettings { get; set; } = true;
            public bool IsReady { get; set; } = true;
            public bool IsLoading { get; set; }
            public bool HasCharacter { get; set; } = true;
            public bool HasMap { get; set; } = true;
            public uint OwnId => 7;
            public HashSet<uint> Sight = new HashSet<uint> { 7, 8 };
            public MapData Map;
            public EffectContext LastContext;
            public List<string> Folder = new List<string>();
            public int Width = 20, Height = 20;
            public HashSet<string> Known = new HashSet<string> { "texture/effect/firewall.str" };
            public int Next = 1;
            public List<EffectHandle> Stopped = new List<EffectHandle>();
            public int StopAllCalls;
            public int Loads;
            public Action<string> Done;
            public string LastPlay;
            public bool Fails;

            public void BeginLoad(Action<string> done) { Loads++; IsLoading = true; Done = done; }
            public bool InMap(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool Resolve(string path, out string key) { key = path; return Known.Contains(path); }
            public bool InSight(uint id) => Sight.Contains(id);
            public EffectEnd CellEnd(int x, int y) => EffectEnd.Cell(Map, x, y);
            public void CollectFolder(string folder, List<string> keys) => keys.AddRange(Folder);
            public EffectHandle Play(string path, in EffectContext context, bool loop)
            {
                LastContext = context;
                var a = context.Anchor;
                LastPlay = a.Kind == EffectEndKind.Cell ? $"cell {path} {a.CellX} {a.CellY} {loop}" : $"unit {path} {a.EntityId} {loop}";
                return Fails ? default : new EffectHandle(Next, Next++);
            }
            public void Stop(EffectHandle handle) => Stopped.Add(handle);
            public void StopAll() => StopAllCalls++;
        }

        Fake _fake;
        List<string> _shown;
        EffectDevCommands _commands;

        [SetUp]
        public void SetUp()
        {
            _fake = new Fake { Map = ScriptableObject.CreateInstance<MapData>() };
            const int n = 20;
            _fake.Map.Assign("small", n, n, 0.5f, Vector2.zero, 1f, false, new float[n * n * 4], new byte[n * n], new byte[n * n], new byte[n * n]);
            _shown = new List<string>();
            _commands = new EffectDevCommands(_fake, _shown.Add);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_fake.Map);

        // SPEC-0012 FR-13: o contexto montado a partir das opções.
        [Test]
        public void Options_BuildTheContext()
        {
            _commands.Run("texture/effect/firewall.str");
            Assert.AreEqual(EffectEndKind.Entity, _fake.LastContext.Anchor.Kind);
            Assert.AreEqual(7u, _fake.LastContext.Anchor.EntityId, "the own character by its id");
            Assert.AreEqual(1, _fake.LastContext.Hits);

            _commands.Run("texture/effect/firewall.str 1 1 on=8 other=self hits=5");
            Assert.AreEqual(8u, _fake.LastContext.Anchor.EntityId, "on= wins over the cell");
            Assert.AreEqual(7u, _fake.LastContext.Other.EntityId);
            Assert.AreEqual(5, _fake.LastContext.Hits);

            _commands.Run("texture/effect/firewall.str other=3,4");
            Assert.AreEqual(EffectEndKind.Cell, _fake.LastContext.Other.Kind);
            Assert.AreEqual(3, _fake.LastContext.Other.CellX);
            Assert.AreEqual(4, _fake.LastContext.Other.CellY);
        }

        [Test]
        public void UnitNotInSight_OrCellOutside_PlaysNothing()
        {
            Assert.AreEqual("unit 9 not in sight", _commands.Run("texture/effect/firewall.str on=9"));
            Assert.AreEqual("unit 9 not in sight", _commands.Run("texture/effect/firewall.str other=9"));
            Assert.AreEqual("cell 20 0 is outside the map", _commands.Run("texture/effect/firewall.str other=20,0"));
            Assert.IsNull(_fake.LastPlay);
            Assert.AreEqual(0, _commands.Started);
        }

        [Test]
        public void EmptyFolder_SaysSo_AndPlaysNothing()
        {
            Assert.AreEqual("no effects in folder nope/", _commands.Run("nope/"));
            Assert.IsNull(_fake.LastPlay);
        }

        [Test]
        public void PlayAtCell_SaysPlayingKey_AndKeepsTheHandle()
        {
            Assert.AreEqual("playing texture/effect/firewall.str", _commands.Run("texture/effect/firewall.str 10 10 loop"));
            Assert.AreEqual("cell texture/effect/firewall.str 10 10 True", _fake.LastPlay);
            Assert.AreEqual(1, _commands.Started);
        }

        [Test]
        public void UnknownPath_SaysUnknownPath()
        {
            var message = _commands.Run("texture/effect/nope.str 1 1");
            StringAssert.StartsWith("unknown effect path: texture/effect/nope.str", message);
        }

        [Test]
        public void NoMap_NoCharacter_OutOfMap()
        {
            _fake.HasMap = false;
            Assert.AreEqual("no map", _commands.Run("a.str 1 1"));
            _fake.HasMap = true;
            Assert.AreEqual("cell -1 5 is outside the map", _commands.Run("a.str -1 5"));
            Assert.AreEqual("cell 20 0 is outside the map", _commands.Run("a.str 20 0"));
            _fake.HasCharacter = false;
            Assert.AreEqual("no character", _commands.Run("a.str"));
            Assert.AreEqual(0, _commands.Started);
        }

        [Test]
        public void Stop_StopsOnlyItsOwnHandles_AndCounts()
        {
            _commands.Run("texture/effect/firewall.str");
            _commands.Run("texture/effect/firewall.str 2 3 loop");
            Assert.AreEqual("stopped 2", _commands.Run("stop"));
            Assert.AreEqual(2, _fake.Stopped.Count);
            Assert.AreEqual(0, _commands.Started);
            Assert.AreEqual("stopped 0", _commands.Run("stop"));
        }

        [Test]
        public void NothingPlayed_IsNotKept()
        {
            _fake.Fails = true;
            StringAssert.StartsWith("nothing was played", _commands.Run("texture/effect/firewall.str"));
            Assert.AreEqual(0, _commands.Started);
        }

        [Test]
        public void MapChange_StopsAllAndForgetsTheHandles()
        {
            _commands.Run("texture/effect/firewall.str");
            _commands.OnMapChanged();
            Assert.AreEqual(1, _fake.StopAllCalls);
            Assert.AreEqual(0, _commands.Started);
        }

        [Test]
        public void FirstUse_LoadsOnce_ThenPlaysTheCommandWhenLoaded()
        {
            _fake.IsReady = false;
            StringAssert.Contains("loading", _commands.Run("texture/effect/firewall.str 10 10 loop"));
            StringAssert.Contains("loading", _commands.Run("texture/effect/firewall.str 10 10 loop"), "no second load while one runs");
            Assert.AreEqual(1, _fake.Loads);
            _fake.IsReady = true;
            _fake.IsLoading = false;
            _fake.Done(null);
            Assert.AreEqual("playing texture/effect/firewall.str", _shown[_shown.Count - 1]);
            Assert.AreEqual(1, _commands.Started);
        }

        [Test]
        public void LoadFailure_IsReported()
        {
            _fake.IsReady = false;
            _commands.Run("texture/effect/firewall.str");
            _fake.IsLoading = false;
            _fake.Done("catalog: gone");
            Assert.AreEqual("effects could not be loaded: catalog: gone", _shown[_shown.Count - 1]);
        }

        // SPEC-0012 FR-8 (D57): sem o EffectSettings do bootstrap nada é carregado nem tocado.
        [Test]
        public void NoSettings_SaysSo_AndLoadsNothing()
        {
            _fake.HasSettings = false;
            _fake.IsReady = false;
            Assert.AreEqual("no effect settings: effects cannot play", _commands.Run("texture/effect/firewall.str"));
            Assert.AreEqual(0, _fake.Loads);
            Assert.IsNull(_fake.LastPlay);
        }

        [Test]
        public void BadArguments_GiveTheUsage()
        {
            StringAssert.StartsWith("usage:", _commands.Run(""));
        }
    }
}
