using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Effects;
using Uninarok.Map;
using Uninarok.World.Dev;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.World.PlayTests
{
    // SPEC-0012 FR-8 (PLAN-0012 6): two looped effects started through /effect are really active in the EffectSystem;
    // /effect stop leaves none and the F11 list source (FillDebug) empty. Fake catalog source, no real catalog.
    public class EffectDevStopPlayTests
    {
        sealed class FakeSource : IEffectAssetSource
        {
            public readonly Dictionary<string, EffectAsset> Assets = new Dictionary<string, EffectAsset>();

            public void Load(EffectAssetRef r, Action<EffectAsset> done)
            {
                Assets.TryGetValue(r.Guid, out var a);
                done(a);
            }

            public void Release(EffectAssetRef r) { }
        }

        // A backend over the real EffectSystem with a test map and a stand-in character.
        sealed class SystemBackend : IEffectBackend, IEffectEntities
        {
            readonly MapData _map;
            readonly Transform _self;

            internal SystemBackend(MapData map, Transform self) { _map = map; _self = self; EffectSystem.Entities = this; }

            // Só o próprio personagem está à vista.
            const uint Self = 150000;
            public bool TryGetPosition(uint id, out Vector3 feet)
            {
                feet = id == Self && _self != null ? _self.position : default;
                return id == Self && _self != null;
            }

            public bool HasSettings => EffectSystem.Settings != null;
            public bool IsReady => true;
            public bool IsLoading => false;
            public void BeginLoad(Action<string> done) => done(null);
            public bool HasCharacter => _self != null;
            public uint OwnId => Self;
            public bool InSight(uint id) => TryGetPosition(id, out _);
            public bool HasMap => _map != null;
            public bool InMap(int x, int y) => _map.InBounds(x, y);
            public EffectEnd CellEnd(int x, int y) => EffectEnd.Cell(_map, x, y);
            public bool Resolve(string path, out string key) { key = path; return EffectSystem.Catalog.TryResolve(path, out _); }
            public void CollectFolder(string folder, List<string> keys)
            {
                var entries = new List<EffectRef>();
                EffectSystem.Catalog.CollectFolder(folder, entries);
                foreach (var e in entries) keys.Add(EffectSystem.Catalog.KeyOf(e));
            }
            public EffectHandle Play(string path, in EffectContext context, bool loop) => EffectSystem.Play(path, context, loop);
            public void Stop(EffectHandle handle) => EffectSystem.Stop(handle);
            public void StopAll() => EffectSystem.StopAll();
        }

        const string LoopPath = "texture/effect/loop.str";
        const string Folder = "texture/effect/pack/";

        readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            created.Add(o);
            return o;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            EffectSystem.ResetForTests();
            yield return null;
            var settings = Make<EffectSettings>();
            settings.PlaceholderSeconds = 0.1f;
            settings.AuthoredFrameRate = 60f;
            settings.Shader = Shader.Find("Uninarok/RoEffect");

            var asset = Make<EffectAsset>();
            asset.Path = LoopPath; asset.Kind = EffectKind.Str; asset.Fps = 20f; asset.FrameCount = 2;   // 0.1 s: only a loop keeps it alive
            var index = Make<EffectCatalogIndex>();
            var packA = Make<EffectAsset>();
            packA.Path = Folder + "a.str"; packA.Kind = EffectKind.Str; packA.Fps = 20f; packA.FrameCount = 2;
            var packB = Make<EffectAsset>();
            packB.Path = Folder + "b.str"; packB.Kind = EffectKind.Str; packB.Fps = 20f; packB.FrameCount = 2;
            index.Keys = new[] { asset.Path, packA.Path, packB.Path };
            index.Assets = new[] { new EffectAssetRef { Guid = "a" }, new EffectAssetRef { Guid = "pa" }, new EffectAssetRef { Guid = "pb" } };
            index.SourceMissing = new bool[3];
            var source = new FakeSource();
            source.Assets["a"] = asset;
            source.Assets["pa"] = packA;
            source.Assets["pb"] = packB;

            EffectSystem.Settings = settings;
            EffectSystem.Catalog = EffectCatalog.Create(index, source);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            EffectSystem.ResetForTests();
            foreach (var o in created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            created.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EffectStop_AfterTwoLoopedPlays_LeavesNoneActive_AndTheDebugListEmpty()
        {
            const int n = 4;
            var map = Make<MapData>();
            var heights = new float[n * n * 4];
            map.Assign("small", n, n, 0.5f, new Vector2(10f, 20f), 1f, false, heights, new byte[n * n], new byte[n * n], new byte[n * n]);
            var self = new GameObject("own character");
            try
            {
                var shown = new List<string>();
                var commands = new EffectDevCommands(new SystemBackend(map, self.transform), shown.Add);

                Assert.AreEqual("playing " + LoopPath, commands.Run(LoopPath + " loop"));
                Assert.AreEqual("playing " + LoopPath, commands.Run(LoopPath + " 1 2 loop"));
                Assert.AreEqual(2, commands.Started);

                // Frames pass, past the 0.1 s of a single cycle: only the loops keep them alive.
                float start = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - start < 0.4f) yield return null;
                var debug = new List<EffectDebugInfo>();
                EffectSystem.FillDebug(debug);
                Assert.AreEqual(2, EffectSystem.ActiveCount);
                Assert.AreEqual(2, debug.Count);

                Assert.AreEqual("stopped 2", commands.Run("stop"));

                EffectSystem.FillDebug(debug);
                Assert.AreEqual(0, EffectSystem.ActiveCount);
                Assert.AreEqual(0, debug.Count);
                Assert.AreEqual(0, commands.Started);
            }
            finally { UnityEngine.Object.DestroyImmediate(self); }
        }

        // SPEC-0012 FR-8, FR-13: uma pasta toca todos os seus assets com o mesmo contexto e informa a contagem.
        [UnityTest]
        public IEnumerator EffectFolder_PlaysEveryAssetWithTheSameContext_AndSaysTheCount()
        {
            const int n = 4;
            var map = Make<MapData>();
            map.Assign("small", n, n, 0.5f, new Vector2(10f, 20f), 1f, false, new float[n * n * 4], new byte[n * n], new byte[n * n], new byte[n * n]);
            var self = new GameObject("own character");
            try
            {
                var commands = new EffectDevCommands(new SystemBackend(map, self.transform), _ => { });

                Assert.AreEqual("unit 99 not in sight", commands.Run(Folder + " on=99"));
                Assert.AreEqual("unit 99 not in sight", commands.Run(Folder + " other=99"));
                Assert.AreEqual(0, EffectSystem.ActiveCount);

                Assert.AreEqual("playing 2 effects in " + Folder, commands.Run(Folder + " on=self other=1,2 hits=3 loop"));
                Assert.AreEqual(2, commands.Started);
                yield return null;

                var debug = new List<EffectDebugInfo>();
                EffectSystem.FillDebug(debug);
                Assert.AreEqual(2, debug.Count);
                CollectionAssert.AreEquivalent(new[] { Folder + "a.str", Folder + "b.str" }, new[] { debug[0].Key, debug[1].Key });
                foreach (var e in debug)
                {
                    Assert.AreEqual(EffectPlace.Unit, e.Place);
                    Assert.IsTrue(e.HasOther);
                    Assert.AreEqual(EffectPlace.Cell, e.OtherPlace);
                    Assert.AreEqual(1, e.OtherCellX);
                    Assert.AreEqual(2, e.OtherCellY);
                    Assert.AreEqual(3, e.Hits);
                }

                Assert.AreEqual("stopped 2", commands.Run("stop"));
                Assert.AreEqual(0, EffectSystem.ActiveCount);
            }
            finally { UnityEngine.Object.DestroyImmediate(self); }
        }
    }
}
