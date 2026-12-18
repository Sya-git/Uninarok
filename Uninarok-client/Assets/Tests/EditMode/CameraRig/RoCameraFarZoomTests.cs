using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Uninarok.CameraRig.Tests
{
    // SPEC-0024 FR-10 (PLAN-0024 §4.9, §6): zoom afastado da câmera.
    public class RoCameraFarZoomTests
    {
        RoCameraSettings _settings;
        RoCamera _camera;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<RoCameraSettings>();
            _camera = RoCameraRig.Create(_settings);
            _camera.ResetNow();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_camera.gameObject);
            Object.DestroyImmediate(_settings);
        }

        void Run(float seconds)
        {
            int n = Mathf.RoundToInt(seconds * 60f);
            for (int i = 0; i < n; i++) _camera.Step(1f / 60f);
        }

        [Test]
        public void FarZoomLigado_AmpliaOLimiteDeDistancia()
        {
            Assert.That(_settings.FarMaxDistance, Is.EqualTo(60f));
            _camera.Zoom(1000f);
            Assert.That(_camera.WantedDistance, Is.EqualTo(_settings.MaxDistance), "desligado: limite normal");

            _camera.FarZoom = true;
            _camera.Zoom(1000f);
            Assert.That(_camera.WantedDistance, Is.EqualTo(_settings.FarMaxDistance));
            Run(3f);
            Assert.That(_camera.Distance, Is.EqualTo(_settings.FarMaxDistance).Within(0.01f));
        }

        [Test]
        public void FarZoomDesligado_VoltaAoLimiteNormalEADistanciaVaiAoMaximoNormal()
        {
            _camera.FarZoom = true;
            _camera.Zoom(1000f);
            Run(3f);
            Assert.That(_camera.Distance, Is.GreaterThan(_settings.MaxDistance));

            _camera.FarZoom = false;
            _camera.Step(1f / 60f);
            Assert.That(_camera.WantedDistance, Is.EqualTo(_settings.MaxDistance));
            Assert.That(_camera.Distance, Is.GreaterThan(_settings.MaxDistance), "volta suave, sem salto");
            Run(3f);
            Assert.That(_camera.Distance, Is.EqualTo(_settings.MaxDistance).Within(0.01f));
        }
    }
}
