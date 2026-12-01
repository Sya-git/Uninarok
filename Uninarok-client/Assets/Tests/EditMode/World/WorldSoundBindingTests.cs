using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio.World;
using Uninarok.Map;
using Uninarok.World.View;

namespace Uninarok.World.Tests
{
    // SPEC-0013 FR-4, FR-7, plan 4.9.
    public sealed class WorldSoundBindingTests
    {
        GameObject _go;
        WorldSoundBinding _binding;
        int _ended;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("WorldSoundBindingTests");
            var world = _go.AddComponent<WorldBootstrap>();
            _binding = _go.AddComponent<WorldSoundBinding>();
            _ended = 0;
            _binding.Bind(world, () => _ended++, 0.5f);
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
        public void WithoutAWorldPresenter_ThereIsNoOwnCharacter_AndTheCameraIsAtTheOrigin()
        {
            Assert.IsFalse(_binding.TryGetOwnGround(out _));
            Assert.IsNull(_binding.OwnCharacter);
            Assert.AreEqual(Vector3.zero, _binding.CameraFocus);
            Assert.AreEqual(0f, _binding.CameraYaw);
        }
    }
}
