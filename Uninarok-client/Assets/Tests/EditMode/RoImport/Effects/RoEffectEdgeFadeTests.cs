using System;
using NUnit.Framework;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Imaging;
using Uninarok.RoImport.Core.Paths;

namespace Uninarok.RoImport.Tests.Effects
{
    /// <summary>
    /// TASKS-0012 T21.2 (FR-2, FR-3; PLAN-0012 4.3, D69): a borda esmaecida de uma textura de efeito zera o texel da borda, sobe
    /// suave até a faixa e deixa o miolo como está; a lista vem do <c>EdgeFade</c> das regras.
    /// </summary>
    public class RoEffectEdgeFadeTests
    {
        static RoImage White(int w, int h)
        {
            var image = new RoImage(w, h);
            for (int i = 0; i < image.Rgba32.Length; i++) image.Rgba32[i] = 255;
            return image;
        }

        [Test]
        public void Apply_ZeroesTheBorder_RampsInsideTheBand_AndKeepsTheMiddle()
        {
            var image = White(16, 16);
            RoEdgeFade.Apply(image, 0.25f);   // 4 texels

            Assert.AreEqual(0, image.GetPixel(0, 7).a, "borda");
            Assert.AreEqual(0, image.GetPixel(7, 15).r, "borda de baixo, RGB também");
            int a1 = image.GetPixel(1, 7).a, a2 = image.GetPixel(2, 7).a, a3 = image.GetPixel(3, 7).a;
            Assert.That(a1, Is.GreaterThan(0).And.LessThan(a2), "sobe");
            Assert.That(a2, Is.LessThan(a3));
            Assert.AreEqual(255, image.GetPixel(4, 7).a, "fora da faixa");
            Assert.AreEqual(255, image.GetPixel(8, 8).g, "miolo");
        }

        [Test]
        public void Apply_RefusesABandOutsideTheRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RoEdgeFade.Apply(White(4, 4), 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => RoEdgeFade.Apply(White(4, 4), 0.6f));
        }

        [Test]
        public void Rules_ReadTheEdgeFadeList_AndRefuseABadBand()
        {
            var rules = RoEffectKeyRules.FromJson("{\"DefaultOpaque\":\"Pink\",\"EdgeFade\":[{\"Path\":\"texture/effect/ring_b.bmp\",\"Band\":0.125}]}");
            Assert.AreEqual(0.125f, rules.EdgeFadeFor(RoPath.Parse("texture/effect/ring_b.bmp")));
            Assert.AreEqual(0f, rules.EdgeFadeFor(RoPath.Parse("texture/effect/pok1.bmp")), "fora da lista");
            Assert.AreEqual(0f, RoEffectKeyRules.FromJson("{}").EdgeFadeFor(RoPath.Parse("texture/effect/ring_b.bmp")), "sem lista");

            Assert.Throws<FormatException>(() => RoEffectKeyRules.FromJson("{\"EdgeFade\":[{\"Path\":\"texture/effect/ring_b.bmp\",\"Band\":0.9}]}"));
        }
    }
}
