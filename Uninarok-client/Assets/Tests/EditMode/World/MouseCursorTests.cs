using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Sprites;
using Uninarok.World.View;
using MouseCursor = Uninarok.World.View.MouseCursor;

namespace Uninarok.World.Tests
{
    public sealed class MouseCursorTests
    {
        GameObject _go;
        MouseCursor _mouse;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("mouse");
            _mouse = _go.AddComponent<MouseCursor>();
        }

        [TearDown]
        public void TearDown()
        {
            _mouse.Apply = (_, _, _) => { };
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void MouseCursor_Precedence_RotateOverUiSkillOnce()
        {
            _mouse.Kind = MouseCursorKind.Talk;
            _mouse.PlayOnce(MouseCursorKind.Pick);
            Assert.AreEqual((int)MouseCursorKind.Pick, _mouse.ActiveAction, "o PlayOnce cobre o alvo");
            _mouse.ShowAction(10);
            Assert.AreEqual(10, _mouse.ActiveAction, "a skill cobre o PlayOnce");
            _mouse.OverUi = true;
            Assert.AreEqual((int)MouseCursorKind.Default, _mouse.ActiveAction, "sobre a interface, mesmo com skill (FR-2)");
            _mouse.Kind = MouseCursorKind.Rotate;
            Assert.AreEqual((int)MouseCursorKind.Rotate, _mouse.ActiveAction, "a rotação cobre tudo");
        }

        [Test, Category("NeedsData")]
        public void MouseCursor_PlayOnce_OneCycleThenKind_PickStandsStill()
        {
            var animation = AssetDatabase.LoadAssetAtPath<SpriteAnimation>("Assets/Art/Imported/sprite/cursors.asset");
            if (animation == null) Assert.Ignore("no converted cursors");
            var shown = new List<string>();
            _mouse.Animation = animation;
            _mouse.Apply = (texture, _, _) => shown.Add(texture.name);

            _mouse.Kind = MouseCursorKind.Pick;
            for (double t = 10.0; t < 11.0; t += 0.01) _mouse.Step(t);
            CollectionAssert.AreEqual(new[] { "cursor 9 0" }, shown, "parado sobre o item");

            _mouse.Kind = MouseCursorKind.Default;
            _mouse.Step(19.0);
            shown.Clear();
            _mouse.PlayOnce(MouseCursorKind.Pick);
            for (double t = 20.0; t < 20.35; t += 0.01) _mouse.Step(t);
            CollectionAssert.AreEqual(new[] { "cursor 9 0", "cursor 9 1", "cursor 9 2", "cursor 0 0" }, shown, "uma vez e volta");
        }
    }
}
