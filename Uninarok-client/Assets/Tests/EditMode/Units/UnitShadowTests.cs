using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Units.Tests
{
    // TASKS-0009 T12.1 (FR-11; PLAN-0009 D41): com o projeto em Gamma, a sombra usa o alfa do ACT, 0x80, como o cliente.
    public class UnitShadowTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("UnitShadowTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void UnitShadow_Tint_IsTheActAlpha0x80()
        {
            var shadow = new UnitShadow(_root.transform, null);
            Assert.That(shadow.Renderer.color.a, Is.EqualTo(128f / 255f).Within(1e-4f));
            Assert.That((shadow.Renderer.color.r, shadow.Renderer.color.g, shadow.Renderer.color.b), Is.EqualTo((1f, 1f, 1f)), "sem tinta");
        }
    }
}
