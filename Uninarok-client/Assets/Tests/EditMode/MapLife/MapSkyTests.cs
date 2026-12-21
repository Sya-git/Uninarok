using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Map;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T18.2 (FR-30): o céu do mapskydata. Ignorados até a T18.3 (MapSky).
    public class MapSkyTests
    {
        const string Pending = "pending T18.3";

        GameObject root;

        [SetUp]
        public void SetUp()
        {
            MapCloudField.ClearStatics();
            root = new GameObject("MapSkyTestsRoot");
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            MapCloudField.ClearStatics();
        }

        static MapCloudLayer Layer(int num, float alphaIncSpeed = 5f, float alphaDecSpeed = 5f) => new MapCloudLayer
        {
            num = num, size = 200f, sizeExtra = 100f, expandRate = 0.1f, cullDist = 1000f, height = 100f, heightExtra = 50f,
            alphaIncSpeed = alphaIncSpeed, alphaDecSpeed = alphaDecSpeed, alphaIncTime = 50f, alphaDecTime = 200f, alphaDecTimeExtra = 50f,
            color = Color.white,
        };

        static MapSkyData Sky(bool stars, bool fog, params MapCloudLayer[] layers) =>
            new MapSkyData { starEffect = stars, backgroundFog = fog, clouds = layers };

        // Cada camada de dados cria um sistema com a quantidade e a vida esperadas (as conversões são as do CloudLayerSettings.From).
        [Test, Ignore(Pending)]
        public void EachCloudLayer_CreatesOneSystem_WithExpectedCountAndLife()
        {
            var layers = new[] { Layer(40), Layer(25, 10f, 10f) };
            var sky = MapSky.Create(root.transform, Sky(false, false, layers));
            Assert.IsNotNull(sky);
            Assert.AreEqual(2, sky.CloudSystemCount);

            var fields = root.GetComponentsInChildren<MapCloudField>();
            Assert.AreEqual(2, fields.Length);
            for (int i = 0; i < layers.Length; i++)
            {
                var s = CloudLayerSettings.From(layers[i]);
                float lifeMin = s.fadeIn + s.hold.x + s.fadeOut;
                float lifeMax = s.fadeIn + s.hold.y + s.fadeOut;
                var main = fields[i].System.main;
                Assert.AreEqual(layers[i].num, fields[i].CloudCount);
                Assert.AreEqual(layers[i].num, main.maxParticles);
                Assert.AreEqual(lifeMin, main.startLifetime.constantMin, 0.001f);
                Assert.AreEqual(lifeMax, main.startLifetime.constantMax, 0.001f);
            }
        }

        // Mapa sem entrada no mapskydata (MapData.Sky nulo): não cria nada.
        [Test, Ignore(Pending)]
        public void MapWithoutEntry_CreatesNothing()
        {
            Assert.IsNull(MapSky.Create(root.transform, null));
            Assert.AreEqual(0, root.transform.childCount);
        }

        // Entrada sem nuvens e sem estrelas também não cria nada.
        [Test, Ignore(Pending)]
        public void EmptyEntry_CreatesNothing()
        {
            Assert.IsNull(MapSky.Create(root.transform, Sky(false, false)));
            Assert.AreEqual(0, root.transform.childCount);
        }

        // Estrelas só existem com starEffect, e seguem a câmera.
        [Test, Ignore(Pending)]
        public void Stars_OnlyWhenStarEffect_AndFollowCamera()
        {
            var without = MapSky.Create(root.transform, Sky(false, false, Layer(10)));
            Assert.IsFalse(without.HasStars);
            without.Destroy();

            var with = MapSky.Create(root.transform, Sky(true, false, Layer(10)));
            Assert.IsTrue(with.HasStars);

            var camGo = new GameObject("Cam");
            try
            {
                camGo.transform.position = new Vector3(10f, 20f, 30f);
                with.UpdateFocus(camGo.AddComponent<Camera>());
                Assert.AreEqual(camGo.transform.position, with.StarsPosition);
            }
            finally { Object.DestroyImmediate(camGo); }
        }

        // Só estrelas, sem nuvens: o céu existe, com zero sistemas de nuvens.
        [Test, Ignore(Pending)]
        public void StarsOnly_HasNoCloudSystem()
        {
            var sky = MapSky.Create(root.transform, Sky(true, false));
            Assert.IsNotNull(sky);
            Assert.IsTrue(sky.HasStars);
            Assert.AreEqual(0, sky.CloudSystemCount);
        }

        // BG_Fog não é desenhada: backgroundFog não acrescenta sistema nem estrelas.
        [Test, Ignore(Pending)]
        public void BackgroundFog_IsNotDrawn()
        {
            var sky = MapSky.Create(root.transform, Sky(false, true, Layer(10)));
            Assert.AreEqual(1, sky.CloudSystemCount);
            Assert.IsFalse(sky.HasStars);
            Assert.AreEqual(1, root.GetComponentsInChildren<ParticleSystem>().Length);
        }

        // Textura ausente: um aviso por arquivo (não por camada) e cai no disco macio.
        [Test, Ignore(Pending)]
        public void MissingTexture_WarnsOncePerFile_AndFallsBackToSoftDisc()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[MapCloudField\] Textura de nuvem ausente"));
            var sky = MapSky.Create(root.transform, Sky(false, false, Layer(10), Layer(20)), "data\\texture\\effect\\inexistente.tga");
            Assert.AreEqual(2, sky.CloudSystemCount);
            foreach (var f in root.GetComponentsInChildren<MapCloudField>())
                Assert.IsNotNull(f.System, "a camada continua criada, com o disco macio");
            LogAssert.NoUnexpectedReceived();
        }
    }
}
