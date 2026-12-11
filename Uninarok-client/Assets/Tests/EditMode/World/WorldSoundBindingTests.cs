using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio.Testing;
using Uninarok.Audio.World;
using Uninarok.Map;
using Uninarok.Networking.Flow;
using Uninarok.World.View;

namespace Uninarok.World.Tests
{
    // SPEC-0013 FR-4, FR-7, plan 4.9. SPEC-0016 FR-2, FR-3, FR-4, FR-7, plano 4.5.
    public sealed class WorldSoundBindingTests
    {
        GameObject _go;
        WorldBootstrap _world;
        WorldSoundBinding _binding;
        FakeMusicPlayer _music;
        FakeAmbientPlayer _ambient;
        int _ended;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("WorldSoundBindingTests");
            _world = _go.AddComponent<WorldBootstrap>();
            _binding = _go.AddComponent<WorldSoundBinding>();
            _music = new FakeMusicPlayer();
            _ambient = new FakeAmbientPlayer();
            _ended = 0;
            _binding.Bind(_world, () => _ended++, 0.5f, _music, _ambient);
        }

        // O que o carregamento faz: nome do mapa e depois o fim da carga (nulo: sem cena).
        void Load(string name, MapData map)
        {
            _world.MapName = name;
            _world.CompleteMap(map);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        static MapData MapWith(float cellSize)
        {
            var map = ScriptableObject.CreateInstance<MapData>();
            var so = new SerializedObject(map);
            so.FindProperty("cellSize").floatValue = cellSize;
            so.FindProperty("mapName").stringValue = "test_map";
            so.ApplyModifiedPropertiesWithoutUndo();
            return map;
        }

        [Test]
        public void MapChangedNull_EndsTheMapScopeOnce_FR4()
        {
            _binding.OnMapChanged(null);
            Assert.AreEqual(1, _ended);
        }

        [Test]
        public void AMapWithTheCentresCellSize_EndsNothingAndWarnsNot_FR7()
        {
            var map = MapWith(0.5f);
            try
            {
                _binding.OnMapChanged(map);
                Assert.AreEqual(0, _ended);
            }
            finally { Object.DestroyImmediate(map); }
        }

        [Test]
        public void AMapWithAnotherCellSize_LogsOneWarningPerSession_FR7()
        {
            var a = MapWith(1f);
            var b = MapWith(2f);
            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Audio\] map 'test_map' has cell size"));
                _binding.OnMapChanged(a);
                _binding.OnMapChanged(b);
                LogAssert.NoUnexpectedReceived();   // no second warning
                Assert.AreEqual(0, _ended);
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        [Test]
        public void AMapEntry_StartsItsMusicAndTheAmbientOfItsMarkers_FR2_FR7()
        {
            var map = MapWith(0.5f);
            var root = new GameObject("map_root");
            try
            {
                var sound = new GameObject("sound");
                sound.transform.SetParent(root.transform, false);
                sound.transform.position = new Vector3(3f, 2f, -4f);
                var marker = sound.AddComponent<MapSoundMarker>();
                marker.file = "se_test.wav";
                marker.volume = 0.7f;
                marker.range = 12f;
                marker.interval = 4f;

                Load("test_map", map);

                Assert.IsTrue(_world.MapReady);
                CollectionAssert.AreEqual(new[] { "EnterMap test_map" }, _music.Calls);
                CollectionAssert.AreEqual(new[] { "Begin" }, _ambient.Calls);
                var source = _ambient.Sources.Single(s => s.File == "se_test.wav");
                Assert.AreEqual(new Vector3(3f, 2f, -4f), source.Position);
                Assert.AreEqual(0.7f, source.Volume);
                Assert.AreEqual(12f, source.Range);
                Assert.AreEqual(4f, source.Interval);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(map); }
        }

        [Test]
        public void LeavingAMapForAnother_HoldsTheMusicAndEndsTheAmbient_FR2_FR3()
        {
            var map = MapWith(0.5f);
            try
            {
                Load("test_map", map);
                _music.Calls.Clear();
                _ambient.Calls.Clear();

                _world.OnStateChanged(FlowState.ConnectingToMap);   // troca de servidor de mapa

                Assert.IsFalse(_world.MapReady);
                CollectionAssert.AreEqual(new[] { "LeaveMap" }, _music.Calls);   // sem CloseSession
                CollectionAssert.AreEqual(new[] { "End" }, _ambient.Calls);
                Assert.AreEqual(1, _ended);
            }
            finally { Object.DestroyImmediate(map); }
        }

        [Test]
        public void AMapWithoutAScene_StillPlaysItsMusic_WithoutAmbient_FR4()
        {
            Load("nowhere", null);
            CollectionAssert.AreEqual(new[] { "EnterMap nowhere" }, _music.Calls);
            CollectionAssert.IsEmpty(_ambient.Calls);
        }

        [Test]
        public void LeavingTheWorld_ClosesTheMusicSessionAndEndsTheAmbient_FR2_FR7()
        {
            int left = 0;
            _world.WorldLeft += () => left++;
            Load("nowhere", null);
            _music.Calls.Clear();

            _world.OnStateChanged(FlowState.Disconnected);

            Assert.AreEqual(1, left);
            CollectionAssert.AreEqual(new[] { "LeaveMap", "CloseSession" }, _music.Calls);
            CollectionAssert.AreEqual(new[] { "End", "End" }, _ambient.Calls);
        }

        [TestCase(FlowState.ConnectingToMap)]
        [TestCase(FlowState.LoadingMap)]
        [TestCase(FlowState.InGame)]
        public void WorldLeft_IsNotRaisedWhileTheWorldGoesOn_FR2(FlowState state)
        {
            int left = 0;
            _world.WorldLeft += () => left++;
            _world.OnStateChanged(state);
            Assert.AreEqual(0, left);
        }

        [Test]
        public void WithoutAWorldPresenter_ThereIsNoOwnCharacter_AndTheCameraIsAtTheOrigin()
        {
            Assert.IsFalse(_binding.TryGetOwnGround(out _));
            Assert.IsNull(_binding.OwnCharacter);
            Assert.AreEqual(Vector3.zero, _binding.CameraFocus);
            Assert.AreEqual(0f, _binding.CameraYaw);
        }
    }
}
