using NUnit.Framework;
using UnityEngine;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T17.2 (FR-18 a FR-24): estado puro do clima e da noite. O servidor reenvia todos os ids ainda ligados a cada
    // @comando, então o pedido precisa ser idempotente; não existe pacote para desligar, o fim é a troca de mapa (Reset).
    public class MapAtmosphereTests
    {
        const string StateReason = "pending T17.3";

        [Test, Ignore(StateReason)]
        public void RepeatedRequest_DoesNotDuplicate()
        {
            var a = new MapAtmosphere();
            Assert.AreEqual(WeatherRequestResult.Started, a.Request(162));
            Assert.AreEqual(WeatherRequestResult.AlreadyActive, a.Request(162));
            Assert.AreEqual(1, a.ActiveCount);
        }

        [Test, Ignore(StateReason)]
        public void DifferentWeathers_Accumulate()
        {
            var a = new MapAtmosphere();
            foreach (var id in new[] { 162, 161, 163, 333, 515 }) Assert.AreEqual(WeatherRequestResult.Started, a.Request(id));
            Assert.AreEqual(5, a.ActiveCount);
            Assert.IsTrue(a.IsActive(162));
            Assert.IsTrue(a.IsActive(515));
        }

        [Test, Ignore(StateReason)]
        public void Reset_ClearsWeatherAndNight()
        {
            var a = new MapAtmosphere();
            a.Request(162);
            a.Request(515);
            a.SetNight(true);
            a.Reset();
            Assert.AreEqual(0, a.ActiveCount);
            Assert.IsFalse(a.IsActive(162));
            Assert.IsFalse(a.Night);
        }

        [Test, Ignore(StateReason)]
        public void Fireworks_AreOneShot_AndNeverStayActive()
        {
            var a = new MapAtmosphere();
            foreach (var id in new[] { 297, 299, 301 })
            {
                Assert.AreEqual(WeatherRequestResult.OneShot, a.Request(id));
                Assert.AreEqual(WeatherRequestResult.OneShot, a.Request(id), "fogo toca de novo a cada pedido");
                Assert.IsFalse(a.IsActive(id));
            }
            Assert.AreEqual(0, a.ActiveCount);
        }

        [Test, Ignore(StateReason)]
        public void UnknownId_IsIgnored()
        {
            var a = new MapAtmosphere();
            Assert.AreEqual(WeatherRequestResult.Ignored, a.Request(9999));
            Assert.AreEqual(WeatherRequestResult.Ignored, a.Request(0));
            Assert.AreEqual(0, a.ActiveCount);
        }

        [Test, Ignore("pending T17.3")]
        public void Night_TurnsOnAndOff()
        {
            var a = new MapAtmosphere();
            Assert.IsFalse(a.Night);
            a.SetNight(true);
            Assert.IsTrue(a.Night);
            a.SetNight(false);
            Assert.IsFalse(a.Night);
        }

        // FR-23: a noite acompanha o Volume global (T17.8): o estado de noite do MapAtmosphere é o que o MapNight lê.
        [Test, Ignore("pending T17.8")]
        public void Night_DrivesGlobalVolume_AndLeavesWeatherAlone()
        {
            var a = new MapAtmosphere();
            a.Request(162);
            a.SetNight(true);
            Assert.IsTrue(a.Night);
            Assert.IsTrue(a.IsActive(162), "a noite não mexe no clima");
        }

        // FR-24: 233 e 516 são camadas de nuvens (MapCloudField) e ficam ativas como os demais climas.
        [Test, Ignore("pending T17.9")]
        public void CloudEffects_233And516_CreateCloudLayer()
        {
            var a = new MapAtmosphere();
            Assert.AreEqual(WeatherRequestResult.Started, a.Request(233));
            Assert.AreEqual(WeatherRequestResult.Started, a.Request(516));
            var root = new GameObject("clouds-test");
            try
            {
                foreach (var id in new[] { 233, 516 })
                {
                    var field = MapCloudField.Create(root.transform, id);
                    Assert.AreEqual(id, field.EffectId);
                    Assert.Greater(field.CloudCount, 0);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
