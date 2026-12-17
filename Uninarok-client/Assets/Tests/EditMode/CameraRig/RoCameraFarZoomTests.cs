using NUnit.Framework;

namespace Uninarok.CameraRig.Tests
{
    // SPEC-0024 FR-10 (PLAN-0024 §4.9, §6): zoom afastado da câmera.
    // Escritos antes do código (T3.1); T3.3 cria RoCamera.FarZoom e escreve os corpos reais.
    public class RoCameraFarZoomTests
    {
        const string Pending = "pending T3.3";

        [Test, Ignore(Pending)]
        public void FarZoomLigado_AmpliaOLimiteDeDistancia() => Assert.Fail(Pending);

        [Test, Ignore(Pending)]
        public void FarZoomDesligado_VoltaAoLimiteNormalEADistanciaVaiAoMaximoNormal() => Assert.Fail(Pending);
    }
}
