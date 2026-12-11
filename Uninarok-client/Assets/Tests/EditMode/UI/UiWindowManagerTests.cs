using NUnit.Framework;
using UnityEngine;

namespace Uninarok.UI.Tests
{
    // SPEC-0018 FR-1; PLAN-0018 4.1 e 6. Clamp mantém a janela inteira na área.
    [Ignore("T1.3")]
    public class UiWindowManagerTests
    {
        static readonly Vector2 Area = new Vector2(1920f, 1080f);
        static readonly Vector2 Size = new Vector2(200f, 150f);

        // Dentro da área: a posição não muda.
        [Test]
        public void Clamp_InsideArea_KeepsPosition()
        {
            var result = UiWindowManager.Clamp(new Vector2(100f, 100f), Size, Area);

            Assert.That(result, Is.EqualTo(new Vector2(100f, 100f)));
        }

        // Arrastar além da borda esquerda para na borda.
        [Test]
        public void Clamp_PastLeftEdge_StopsAtEdge()
        {
            var result = UiWindowManager.Clamp(new Vector2(-50f, 100f), Size, Area);

            Assert.That(result, Is.EqualTo(new Vector2(0f, 100f)));
        }

        // Arrastar além da borda de cima para na borda.
        [Test]
        public void Clamp_PastTopEdge_StopsAtEdge()
        {
            var result = UiWindowManager.Clamp(new Vector2(100f, -30f), Size, Area);

            Assert.That(result, Is.EqualTo(new Vector2(100f, 0f)));
        }

        // Arrastar além da borda direita: a janela inteira fica dentro da área.
        [Test]
        public void Clamp_PastRightEdge_KeepsWholeWindowInside()
        {
            var result = UiWindowManager.Clamp(new Vector2(1900f, 100f), Size, Area);

            Assert.That(result, Is.EqualTo(new Vector2(1720f, 100f)));
        }

        // Arrastar além da borda de baixo: a janela inteira fica dentro da área.
        [Test]
        public void Clamp_PastBottomEdge_KeepsWholeWindowInside()
        {
            var result = UiWindowManager.Clamp(new Vector2(100f, 1000f), Size, Area);

            Assert.That(result, Is.EqualTo(new Vector2(100f, 930f)));
        }

        // Canto de fora nas duas direções: prende nos dois eixos.
        [Test]
        public void Clamp_PastBottomRightCorner_ClampsBothAxes()
        {
            var result = UiWindowManager.Clamp(new Vector2(5000f, 5000f), Size, Area);

            Assert.That(result, Is.EqualTo(new Vector2(1720f, 930f)));
        }

        // Janela maior que a área: alinha no canto superior esquerdo.
        [Test]
        public void Clamp_WindowLargerThanArea_AlignsTopLeft()
        {
            var result = UiWindowManager.Clamp(new Vector2(500f, 500f), new Vector2(2000f, 1200f), Area);

            Assert.That(result, Is.EqualTo(new Vector2(0f, 0f)));
        }

        // Maior só em largura: o eixo que cabe não muda; o que não cabe vai para o canto.
        [Test]
        public void Clamp_WiderThanAreaOnly_AlignsLeftAndKeepsFittingY()
        {
            var result = UiWindowManager.Clamp(new Vector2(-10f, 900f), new Vector2(2000f, 100f), Area);

            Assert.That(result, Is.EqualTo(new Vector2(0f, 900f)));
        }

        // Janela do mesmo tamanho da área só tem uma posição válida.
        [Test]
        public void Clamp_WindowEqualToArea_OnlyTopLeftIsValid()
        {
            var result = UiWindowManager.Clamp(new Vector2(50f, 50f), Area, Area);

            Assert.That(result, Is.EqualTo(new Vector2(0f, 0f)));
        }
    }
}
