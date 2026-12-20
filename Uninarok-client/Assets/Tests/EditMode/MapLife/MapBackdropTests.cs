using NUnit.Framework;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T12.2 (FR-34, PLAN-0006 4.12, D33): o fundo do mapa é a cor de limpeza da câmera do jogo. Ignorados até a T12.9.
    // O caso "cena do mapa sem skybox" fica em RoMapSceneTests, que tem a cena gerada.
    public class MapBackdropTests
    {
        const string Pending = "pending T12.9";
        GameObject _go;
        Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("backdrop-test-camera");
            _camera = _go.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.Skybox;
            _camera.backgroundColor = new Color(0.2f, 0.4f, 0.6f, 1f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test, Ignore(Pending)]
        public void Apply_PaintsTheCameraBlack_ByDefault()
        {
            MapBackdrop.Apply(_camera, new MapSettings());

            Assert.AreEqual(CameraClearFlags.SolidColor, _camera.clearFlags);
            Assert.AreEqual(Color.black, _camera.backgroundColor);
        }

        [Test, Ignore(Pending)]
        public void Apply_UsesTheBackgroundColourOfTheSettings()
        {
            var settings = new MapSettings();
            settings.AssignBackground(new Color(0.1f, 0.05f, 0.3f, 1f));

            MapBackdrop.Apply(_camera, settings);

            Assert.AreEqual(CameraClearFlags.SolidColor, _camera.clearFlags);
            Assert.AreEqual(new Color(0.1f, 0.05f, 0.3f, 1f), _camera.backgroundColor);
        }

        [Test, Ignore(Pending)]
        public void Reset_RestoresTheStateBeforeApply()
        {
            MapBackdrop.Apply(_camera, new MapSettings());

            MapBackdrop.Reset(_camera);

            Assert.AreEqual(CameraClearFlags.Skybox, _camera.clearFlags);
            Assert.AreEqual(new Color(0.2f, 0.4f, 0.6f, 1f), _camera.backgroundColor);
        }

        [Test, Ignore(Pending)]
        public void Apply_Twice_StillRestoresTheOriginalState()
        {
            MapBackdrop.Apply(_camera, new MapSettings());
            MapBackdrop.Apply(_camera, new MapSettings());

            MapBackdrop.Reset(_camera);

            Assert.AreEqual(CameraClearFlags.Skybox, _camera.clearFlags);
            Assert.AreEqual(new Color(0.2f, 0.4f, 0.6f, 1f), _camera.backgroundColor);
        }

        [Test, Ignore(Pending)]
        public void Reset_WithoutApply_ChangesNothing()
        {
            MapBackdrop.Reset(_camera);

            Assert.AreEqual(CameraClearFlags.Skybox, _camera.clearFlags);
            Assert.AreEqual(new Color(0.2f, 0.4f, 0.6f, 1f), _camera.backgroundColor);
        }
    }
}
