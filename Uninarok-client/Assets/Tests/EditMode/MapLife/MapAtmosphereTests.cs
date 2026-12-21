using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T17.2 (FR-18 a FR-24): estado puro do clima e da noite. O servidor reenvia todos os ids ainda ligados a cada
    // @comando, então o pedido precisa ser idempotente; não existe pacote para desligar, o fim é a troca de mapa (Reset).
    public class MapAtmosphereTests
    {
        [Test]
        public void RepeatedRequest_DoesNotDuplicate()
        {
            var a = new MapAtmosphere();
            Assert.AreEqual(WeatherRequestResult.Started, a.Request(162));
            Assert.AreEqual(WeatherRequestResult.AlreadyActive, a.Request(162));
            Assert.AreEqual(1, a.ActiveCount);
        }

        [Test]
        public void DifferentWeathers_Accumulate()
        {
            var a = new MapAtmosphere();
            foreach (var id in new[] { 162, 161, 163, 333, 515 }) Assert.AreEqual(WeatherRequestResult.Started, a.Request(id));
            Assert.AreEqual(5, a.ActiveCount);
            Assert.IsTrue(a.IsActive(162));
            Assert.IsTrue(a.IsActive(515));
        }

        [Test]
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

        [Test]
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

        [Test]
        public void UnknownId_IsIgnored()
        {
            var a = new MapAtmosphere();
            Assert.AreEqual(WeatherRequestResult.Ignored, a.Request(9999));
            Assert.AreEqual(WeatherRequestResult.Ignored, a.Request(0));
            Assert.AreEqual(0, a.ActiveCount);
        }

        [Test]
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
        [Test]
        public void Night_DrivesGlobalVolume_AndLeavesWeatherAlone()
        {
            var a = new MapAtmosphere();
            a.Request(162);
            a.SetNight(true);
            Assert.IsTrue(a.Night);
            Assert.IsTrue(a.IsActive(162), "a noite não mexe no clima");
        }

        // FR-24: 233 e 516 são camadas de nuvens (MapCloudField) e ficam ativas como os demais climas.
        [Test]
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
                Assert.AreEqual(160, MapCloudField.Create(root.transform, 233).CloudCount, "rustnarok: tipo 2 com 160 nuvens");
                Assert.AreEqual(320, MapCloudField.Create(root.transform, 516).CloudCount, "rustnarok: tipo 4 com 320 nuvens");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // FR-24: o campo também aceita os parâmetros de um MapCloudLayer do mapskydata (T18.3).
        [Test]
        public void CloudField_ConfiguresFromMapCloudLayer()
        {
            var root = new GameObject("clouds-layer-test");
            try
            {
                var layer = new Uninarok.Map.MapCloudLayer
                {
                    num = 40, size = 50f, sizeExtra = 25f, height = 100f, heightExtra = 50f, cullDist = 500f,
                    alphaIncSpeed = 5f, alphaDecSpeed = 5f, alphaIncTime = 50f, alphaDecTime = 200f, alphaDecTimeExtra = 50f,
                    color = Color.white,
                };
                var field = MapCloudField.Create(root.transform, layer);
                Assert.AreEqual(40, field.CloudCount);
                Assert.IsNotNull(field.System);
                Assert.AreEqual(40, field.System.main.maxParticles);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // FR-24: cada pedido de fogo toca de novo, pelo delegate de MapLife (SkillMoments fica do lado do mundo).
        [Test]
        public void Fireworks_PlayOncePerRequest()
        {
            var played = new List<(int id, uint unit)>();
            var warnings = new List<string>();
            var fw = new MapFireworks(id => true, (id, unit) => played.Add((id, unit)), warnings.Add);
            var a = new MapAtmosphere();
            foreach (var id in new[] { 297, 299, 301, 297 })
            {
                Assert.AreEqual(WeatherRequestResult.OneShot, a.Request(id));
                Assert.IsTrue(fw.Play(id, 2000001u));
            }
            Assert.AreEqual(4, played.Count);
            Assert.AreEqual((297, 2000001u), played[0]);
            Assert.AreEqual((297, 2000001u), played[3]);
            Assert.AreEqual(0, warnings.Count);
        }

        [Test]
        public void Fireworks_IdMissingFromTable_WarnsOnce()
        {
            int plays = 0;
            var warnings = new List<string>();
            var fw = new MapFireworks(id => id != 299, (id, unit) => plays++, warnings.Add);
            Assert.IsFalse(fw.Play(299, 1u));
            Assert.IsFalse(fw.Play(299, 1u));
            Assert.IsTrue(fw.Play(297, 1u));
            Assert.AreEqual(1, plays);
            Assert.AreEqual(1, warnings.Count, "aviso único por id");
            StringAssert.Contains("299", warnings[0]);
            fw.Reset();
            fw.Play(299, 1u);
            Assert.AreEqual(2, warnings.Count, "depois do Reset (troca de mapa) avisa de novo");
        }
    }
}
