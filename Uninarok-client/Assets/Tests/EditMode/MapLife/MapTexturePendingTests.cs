using NUnit.Framework;
using UnityEngine;
using Uninarok.MapLife;

namespace Uninarok.MapLife.Tests
{
    // SPEC-0006 FR-29: a textura de efeito que chega depois (carregamento assíncrono) troca o material do sistema já criado
    public sealed class MapTexturePendingTests
    {
        GameObject _go;
        ParticleSystemRenderer _renderer;
        Texture2D _texture;
        Material _real;
        Texture2D _arrived;

        [SetUp]
        public void SetUp()
        {
            MapTexturePending.Clear();
            _go = new GameObject("pending-test");
            _renderer = _go.AddComponent<ParticleSystemRenderer>();
            _texture = new Texture2D(2, 2);
            _real = new Material(Shader.Find("Sprites/Default"));
            _arrived = null;
        }

        [TearDown]
        public void TearDown()
        {
            MapTexturePending.Clear();
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_texture);
            Object.DestroyImmediate(_real);
        }

        System.Func<string, Texture2D> Lookup => path => path == "effect\\smoke1.bmp" ? _arrived : null;

        [Test]
        public void Watch_TextureAlreadyThere_RegistersNothing()
        {
            _arrived = _texture;
            MapTexturePending.Watch(() => Lookup, "effect\\smoke1.bmp", _renderer, t => _real);
            Assert.AreEqual(0, MapTexturePending.Count);
        }

        [Test]
        public void Watch_EmptyPath_RegistersNothing()
        {
            MapTexturePending.Watch(() => Lookup, "", _renderer, t => _real);
            Assert.AreEqual(0, MapTexturePending.Count);
        }

        [Test]
        public void Tick_WhenTheTextureArrives_SwapsTheMaterial_AndStopsWaiting()
        {
            MapTexturePending.Watch(() => Lookup, "effect\\smoke1.bmp", _renderer, t => _real);
            Assert.AreEqual(1, MapTexturePending.Count);
            MapTexturePending.Tick(1000u);
            Assert.AreEqual(1, MapTexturePending.Count, "ainda não chegou");
            Assert.AreNotSame(_real, _renderer.sharedMaterial);

            _arrived = _texture;
            MapTexturePending.Tick(1100u);   // dentro dos 250 ms: não confere
            Assert.AreEqual(1, MapTexturePending.Count);
            MapTexturePending.Tick(1000u + MapTexturePending.RecheckMs);
            Assert.AreEqual(0, MapTexturePending.Count);
            Assert.AreSame(_real, _renderer.sharedMaterial);
        }

        [Test]
        public void Tick_DestroyedRenderer_IsDropped()
        {
            MapTexturePending.Watch(() => Lookup, "effect\\smoke1.bmp", _renderer, t => _real);
            Object.DestroyImmediate(_renderer);
            MapTexturePending.Tick(5000u);
            Assert.AreEqual(0, MapTexturePending.Count);
        }

        [Test]
        public void Tick_LookupConfiguredLater_IsReadAtEachCheck()
        {
            System.Func<string, Texture2D> late = null;
            MapTexturePending.Watch(() => late, "effect\\smoke1.bmp", _renderer, t => _real);
            Assert.AreEqual(1, MapTexturePending.Count);
            late = Lookup;
            _arrived = _texture;
            MapTexturePending.Tick(7000u);
            Assert.AreEqual(0, MapTexturePending.Count);
            Assert.AreSame(_real, _renderer.sharedMaterial);
        }
    }
}
