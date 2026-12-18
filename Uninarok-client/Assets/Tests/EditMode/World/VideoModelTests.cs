using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-11, FR-13 (PLAN-0024 §4.5, §6): vídeo com prazo de confirmação.
    public class VideoModelTests
    {
        sealed class FakeScreen : IScreenDriver
        {
            public IReadOnlyList<Vector2Int> Resolutions { get; } = new[]
            {
                new Vector2Int(800, 600), new Vector2Int(1280, 720), new Vector2Int(1920, 1080),
            };
            public Vector2Int Current { get; private set; } = new Vector2Int(1280, 720);
            public bool Fullscreen { get; private set; }
            public int Calls;
            public void Apply(Vector2Int size, bool fullscreen) { Current = size; Fullscreen = fullscreen; Calls++; }
        }

        sealed class FakePrefs : IVideoPrefs
        {
            public Vector2Int Size { get; set; }
            public bool Fullscreen { get; set; }
            public bool HasValue { get; set; }
        }

        FakeScreen _screen;
        FakePrefs _prefs;
        VideoModel _model;

        [SetUp]
        public void SetUp()
        {
            _screen = new FakeScreen();
            _prefs = new FakePrefs();
            _model = new VideoModel(_screen, _prefs);
        }

        [Test]
        public void Apply_GuardaAAnteriorEAplicaEIniciaOPrazo()
        {
            _model.Select(2);
            _model.SetFullscreen(true);
            Assert.IsTrue(_model.Dirty);

            _model.Apply();

            Assert.AreEqual(new Vector2Int(1920, 1080), _screen.Current);
            Assert.IsTrue(_screen.Fullscreen);
            Assert.IsTrue(_model.Waiting);
            Assert.AreEqual(15f, _model.Remaining);
            Assert.IsFalse(_model.Dirty);
            Assert.IsFalse(_prefs.HasValue);
        }

        [Test]
        public void Keep_GravaNasPrefsEEncerraOPrazo()
        {
            _model.Select(0);
            _model.Apply();

            _model.Keep();

            Assert.IsFalse(_model.Waiting);
            Assert.AreEqual(new Vector2Int(800, 600), _prefs.Size);
            Assert.IsFalse(_prefs.Fullscreen);
            Assert.AreEqual(new Vector2Int(800, 600), _screen.Current);
        }

        [Test]
        public void Revert_ReaplicaAAnteriorENaoGrava()
        {
            _model.Select(2);
            _model.SetFullscreen(true);
            _model.Apply();

            _model.Revert();

            Assert.IsFalse(_model.Waiting);
            Assert.AreEqual(new Vector2Int(1280, 720), _screen.Current);
            Assert.IsFalse(_screen.Fullscreen);
            Assert.AreEqual(1, _model.Selected);
            Assert.IsFalse(_model.Fullscreen);
            Assert.IsFalse(_prefs.HasValue);
            Assert.AreEqual(default(Vector2Int), _prefs.Size);
        }

        [Test]
        public void Tick_PrazoDe15sAcabando_RevertEDevolveVerdadeiro()
        {
            _model.Select(2);
            _model.Apply();

            Assert.IsFalse(_model.Tick(14f));
            Assert.IsTrue(_model.Waiting);
            Assert.AreEqual(1f, _model.Remaining, 0.001f);

            Assert.IsTrue(_model.Tick(1f));
            Assert.IsFalse(_model.Waiting);
            Assert.AreEqual(new Vector2Int(1280, 720), _screen.Current);
            Assert.AreEqual(default(Vector2Int), _prefs.Size);
        }

        [Test]
        public void Tick_SemAplicar_NaoFazNada()
        {
            Assert.IsFalse(_model.Tick(100f));
            Assert.AreEqual(0, _screen.Calls);
            Assert.IsFalse(_model.Waiting);
        }

        [Test]
        public void ApplySaved_AplicaAsPrefsSemPrazo()
        {
            _prefs.HasValue = true;
            _prefs.Size = new Vector2Int(800, 600);
            _prefs.Fullscreen = true;

            _model.ApplySaved();

            Assert.AreEqual(new Vector2Int(800, 600), _screen.Current);
            Assert.IsTrue(_screen.Fullscreen);
            Assert.IsFalse(_model.Waiting);
            Assert.AreEqual(0, _model.Selected);
            Assert.IsFalse(_model.Dirty);
        }

        [Test]
        public void ApplySaved_SemPrefs_NaoMexe()
        {
            _model.ApplySaved();
            Assert.AreEqual(0, _screen.Calls);
        }
    }
}
