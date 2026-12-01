using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio.World;
using Uninarok.CameraRig;

namespace Uninarok.World.PlayTests
{
    // SPEC-0013 FR-7 (1), FR-10, plan 6: exactly one AudioListener, the centre's, posed on the own character with the camera yaw only.
    public sealed class SoundListenerPlayTests
    {
        WorldBootstrapPlayTests.Rig _rig;
        RoCamera _camera;
        RoCameraSettings _cameraSettings;

        [SetUp]
        public void SetUp()
        {
            _rig = new WorldBootstrapPlayTests.Rig();
            _cameraSettings = ScriptableObject.CreateInstance<RoCameraSettings>();
            _cameraSettings.MinPitch = 0f;
            _cameraSettings.MaxPitch = 90f;
            _camera = RoCameraRig.Create(_cameraSettings);
            _rig.World.CameraRig = _camera;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_camera != null) Object.Destroy(_camera.gameObject);
            Object.Destroy(_cameraSettings);
            _rig.Dispose();
            yield return null;
        }

        static Uninarok.Map.MapData FlatMap()
        {
            const int n = 100;
            var map = ScriptableObject.CreateInstance<Uninarok.Map.MapData>();
            var flags = new byte[n * n];
            for (int i = 0; i < flags.Length; i++) flags[i] = (byte)Uninarok.Map.MapCellFlags.Walkable;
            var heights = new float[n * n * 4];
            for (int i = 0; i < heights.Length; i++) heights[i] = 2f;
            map.Assign("flat", n, n, 0.5f, new Vector2(-10f, -20f), 1f, false, heights, new byte[n * n], flags, new byte[n * n]);
            return map;
        }

        static IEnumerator Tilts(RoCamera camera, WorldSoundBinding binding, AudioListener listener, System.Func<Vector3> expectedGround)
        {
            foreach (float tilt in new[] { 30f, 60f })
            {
                camera.Tilt(tilt - camera.WantedPitch);
                camera.Turn(37f);
                for (int i = 0; i < 10; i++) yield return null;
                var ground = expectedGround();
                var expected = Quaternion.Euler(0f, binding.CameraYaw, 0f);
                Assert.AreEqual(tilt, camera.WantedPitch, 0.01f);
                Assert.AreEqual(new Vector3(ground.x, 0f, ground.z), listener.transform.position, "tilt " + tilt);
                Assert.Less(Quaternion.Angle(expected, listener.transform.rotation), 0.01f, "yaw only, tilt " + tilt);
                Assert.AreEqual(Vector3.up, listener.transform.up, "tilt " + tilt);
            }
        }

        [UnityTest]
        public IEnumerator OneListener_TheCentres_AtTheCameraFocus_WithoutAnOwnCharacter_ForTilts30And60()
        {
            var binding = WorldSoundBinding.Attach(_rig.World);
            Assert.IsNotNull(binding, "the real sound centre is booted");
            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, listeners.Length, "exactly one listener, the camera rig carries none");
            Assert.IsNull(_camera.GetComponentInChildren<AudioListener>(true));
            _camera.Target = new Vector3(12f, 3f, -7f);
            yield return Tilts(_camera, binding, listeners[0], () => _camera.Target);
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator OneListener_TheCentres_OnTheOwnCharacter_WithTheCameraYawOnly_ForTilts30And60()
        {
#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(Uninarok.Catalog.SpriteCatalogKeys.Index(Uninarok.Catalog.SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("the catalog is not imported yet (Tools/Ragnarok/Import Catalog...)");
#endif
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();

            var map = FlatMap();
            Uninarok.Units.AddressablesUnitAssetSource source = null;
            bool done = false;
            Uninarok.Units.AddressablesUnitAssetSource.LoadAsync((s, e) =>
            {
                source = s;
                done = true;
            }, Uninarok.Catalog.SpriteCatalogCategory.Bodies);
            for (int i = 0; i < 1800 && !done; i++) yield return null;
            Assert.IsNotNull(source);
            try
            {
                var presenter = new Uninarok.World.View.WorldPresenter(new Uninarok.Units.UnitLoader(source), null, _rig.World.transform, _rig.Settings) { Map = map };
                _rig.World.UsePresenter(presenter);
                presenter.Sync(_rig.World.Session.Model);

                var binding = WorldSoundBinding.Attach(_rig.World);
                Assert.IsNotNull(binding, "the real sound centre is booted");
                var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.AreEqual(1, listeners.Length, "exactly one listener, the camera rig carries none");
                Assert.IsTrue(binding.TryGetOwnGround(out _), "the own character has a view");
                _camera.Target = new Vector3(100f, 0f, 100f); // far from the character: the focus must not be used
                yield return Tilts(_camera, binding, listeners[0], () =>
                {
                    binding.TryGetOwnGround(out var g);
                    return g;
                });
                Assert.Greater(Mathf.Abs(_camera.Target.x - listeners[0].transform.position.x), 1f, "not the focus");
            }
            finally
            {
                _rig.World.UsePresenter(null);
                source.Dispose();
                Object.Destroy(map);
            }
        }
    }
}
