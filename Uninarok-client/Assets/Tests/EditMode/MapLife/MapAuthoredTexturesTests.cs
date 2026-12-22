using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Effects;
using Uninarok.Map;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T18.5 (FR-24, FR-30, D39): as texturas do clima e do céu chegam pelo catálogo de efeitos, não pelo disco macio.
    // Depende dos dados de trabalho (o índice gerado e as entradas autoradas).
    public class MapAuthoredTexturesTests
    {
        const string IndexPath = "Assets/Art/Imported/effect/_index.asset";
        const string TextureRoot = "Assets/Art/Imported/effect/";

        sealed class DatabaseSource : IEffectAssetSource
        {
            public void Load(EffectAssetRef r, Action<EffectAsset> done)
            {
                string path = AssetDatabase.GUIDToAssetPath(r.Guid);
                done?.Invoke(string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<EffectAsset>(path));
            }

            public void Release(EffectAssetRef r) { }
        }

        GameObject root;
        EffectCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(IndexPath);
            if (index == null) Assert.Ignore("Sem o índice de efeitos nos dados de trabalho.");
            catalog = EffectCatalog.Create(index, new DatabaseSource());
            MapCloudField.ClearStatics();
            MapCloudField.ConfigureRuntime(null, MapEmitters.CatalogTextures(catalog));
            root = new GameObject("MapAuthoredTexturesRoot");
        }

        [TearDown]
        public void TearDown()
        {
            MapEmitters.Configure(null, null);
            MapEmitters.Clear();
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            MapCloudField.ConfigureRuntime(null, null);
            MapCloudField.ClearStatics();
        }

        static Texture2D Converted(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureRoot + "texture/effect/" + file + ".png");

        // As quatro texturas autoradas resolvem no catálogo, nas formas de caminho que o código usa.
        [TestCase("data\\texture\\effect\\star01.bmp")]
        [TestCase("data\\texture\\effect\\cloud1.tga")]
        [TestCase("data\\texture\\effect\\cloud2.tga")]
        [TestCase("data\\texture\\effect\\cloud4.tga")]
        [TestCase("texture/effect/star01.bmp")]
        public void Catalog_ResolvesAuthoredTexture(string path)
        {
            Assert.IsTrue(catalog.TryResolve(path, out _), path);
            var texture = MapEmitters.CatalogTextures(catalog)(path);
            Assert.IsNotNull(texture, path);
        }

        // MapSky: as estrelas usam a textura convertida star01.bmp e não geram o disco macio.
        [Test]
        public void MapSky_Stars_UseCatalogTexture_NotSoftDisc()
        {
            var sky = MapSky.Create(root.transform, new MapSkyData { starEffect = true, backgroundFog = false, clouds = new MapCloudLayer[0] });
            Assert.IsNotNull(sky);
            var renderer = root.GetComponentInChildren<ParticleSystemRenderer>();
            Assert.IsNotNull(renderer);
            Assert.AreSame(Converted("star01.bmp"), renderer.sharedMaterial.mainTexture);
            Assert.AreNotEqual("MapCloudDisc", renderer.sharedMaterial.mainTexture.name);
        }

        // MapCloudField: o campo do efeito 233 (cloud2) e o do 516 (cloud4) usam as texturas convertidas.
        [TestCase(233, "cloud2.tga")]
        [TestCase(516, "cloud4.tga")]
        public void MapCloudField_Weather_UsesCatalogTexture_NotSoftDisc(int effectId, string file)
        {
            var field = MapCloudField.Create(root.transform, effectId);
            var renderer = field.System.GetComponent<ParticleSystemRenderer>();
            Assert.AreSame(Converted(file), renderer.sharedMaterial.mainTexture);
        }

        // MapCloudField de uma camada do mapskydata: a textura padrão da camada é cloud2.
        [Test]
        public void MapCloudField_SkyLayer_UsesCatalogTexture()
        {
            var layer = new MapCloudLayer { num = 5, size = 200f, sizeExtra = 100f, cullDist = 1000f, height = 100f, heightExtra = 50f,
                alphaIncSpeed = 5f, alphaDecSpeed = 5f, alphaIncTime = 50f, alphaDecTime = 200f, alphaDecTimeExtra = 50f, color = Color.white };
            var field = MapCloudField.Create(root.transform, layer);
            var renderer = field.System.GetComponent<ParticleSystemRenderer>();
            Assert.IsNotNull(renderer.sharedMaterial.mainTexture);
            Assert.AreNotEqual("MapCloudDisc", renderer.sharedMaterial.mainTexture.name);
        }

        // Emissores do effecttool: pedem "effect\smoke1.bmp" (sem o prefixo texture\); o catálogo acha a textura convertida.
        [TestCase("effect\\smoke1.bmp")]
        [TestCase("data\\texture\\effect\\smoke1.bmp")]
        [TestCase("texture/effect/smoke1.bmp")]
        public void Catalog_ResolvesSmoke1(string path)
        {
            Assert.IsTrue(catalog.TryResolve(path, out _), path);
            Assert.AreSame(Converted("smoke1.bmp"), MapEmitters.CatalogTextures(catalog)(path), path);
        }

        // MapEmitters: a fumaça do emissor usa a smoke1 convertida e não o disco macio.
        [Test]
        public void MapEmitters_Smoke_UsesCatalogTexture_NotSoftDisc()
        {
            MapEmitters.Configure(null, MapEmitters.CatalogTextures(catalog));
            var emitter = new MapEmitter
            {
                position = Vector3.zero, radius = Vector3.one, rate = new Vector2(3f, 5f), life = new Vector2(2f, 3f), size = new Vector2(0.2f, 0.4f),
                speed = 1f, color = Color.white, texture = @"effect\smoke1.bmp", srcMode = 5, destMode = 2, maxCount = 30, zEnable = true,
            };
            var ps = MapEmitters.Create(emitter, root.transform);
            var texture = ps.GetComponent<ParticleSystemRenderer>().sharedMaterial.mainTexture;
            Assert.AreSame(Converted("smoke1.bmp"), texture);
            Assert.AreNotEqual("MapEmitterDisc", texture.name);
        }
    }
}
