using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI.Tests
{
    // SPEC-0018 FR-1, FR-3; PLAN-0018 4.1 e 6. Clamp mantém a janela inteira na área; o gerenciador abre, ordena e fecha.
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

        // Posições em memória, sem PlayerPrefs.
        sealed class MemoryStore : IWindowPositionStore
        {
            public readonly Dictionary<string, Vector2> Positions = new Dictionary<string, Vector2>();

            public bool TryLoad(string id, out Vector2 position) => Positions.TryGetValue(id, out position);

            public void Save(string id, Vector2 position) => Positions[id] = position;
        }

        VisualElement _layer;
        MemoryStore _store;
        UiWindowManager _manager;
        List<UiWindow> _closed;

        [SetUp]
        public void SetUp()
        {
            _layer = new VisualElement();
            _store = new MemoryStore();
            _manager = new UiWindowManager(_layer, _store);
            _closed = new List<UiWindow>();
            _manager.Closed += _closed.Add;
        }

        UiWindow NewWindow(string id)
        {
            var window = new UiWindow(id, id, null);
            _manager.Add(window, new Vector2(10f, 20f));
            return window;
        }

        UiWindow Front => (UiWindow)_layer[_layer.childCount - 1];

        // A janela entra fechada, na posição padrão.
        [Test]
        public void Add_StartsClosedAtDefaultPosition()
        {
            var window = NewWindow("a");

            Assert.That(window.IsOpen, Is.False);
            Assert.That(window.style.left.value.value, Is.EqualTo(10f));
            Assert.That(window.style.top.value.value, Is.EqualTo(20f));
        }

        // A posição guardada vale mais que a padrão.
        [Test]
        public void Add_WithSavedPosition_UsesIt()
        {
            _store.Save("a", new Vector2(55f, 66f));

            var window = NewWindow("a");

            Assert.That(window.style.left.value.value, Is.EqualTo(55f));
            Assert.That(window.style.top.value.value, Is.EqualTo(66f));
        }

        // Id repetido é erro.
        [Test]
        public void Add_RepeatedId_Throws()
        {
            NewWindow("a");

            Assert.Throws<ArgumentException>(() => NewWindow("a"));
            Assert.That(_layer.childCount, Is.EqualTo(1));
        }

        // Abrir traz para a frente, inclusive uma janela já aberta.
        [Test]
        public void Open_BringsToFront()
        {
            var first = NewWindow("a");
            var second = NewWindow("b");

            _manager.Open(second);
            _manager.Open(first);
            Assert.That(first.IsOpen, Is.True);
            Assert.That(Front, Is.SameAs(first));

            _manager.Open(second);
            Assert.That(Front, Is.SameAs(second));
        }

        // Close avisa uma vez; fechar o que já está fechado não avisa.
        [Test]
        public void Close_RaisesClosedOnce()
        {
            var window = NewWindow("a");
            _manager.Open(window);

            _manager.Close(window);
            _manager.Close(window);

            Assert.That(window.IsOpen, Is.False);
            Assert.That(_closed, Is.EqualTo(new[] { window }));
        }

        // CloseFront fecha uma por vez, da frente para trás, e devolve false sem nenhuma aberta.
        [Test]
        public void CloseFront_ClosesFrontmostOneAtATime()
        {
            var first = NewWindow("a");
            var second = NewWindow("b");
            NewWindow("c"); // nunca aberta: não conta
            _manager.Open(second);
            _manager.Open(first);

            Assert.That(_manager.CloseFront(), Is.True);
            Assert.That(first.IsOpen, Is.False);
            Assert.That(second.IsOpen, Is.True);
            Assert.That(_manager.CloseFront(), Is.True);
            Assert.That(_manager.CloseFront(), Is.False);
            Assert.That(_closed, Is.EqualTo(new[] { first, second }));
        }

        // CloseAll fecha todas as abertas e avisa cada uma.
        [Test]
        public void CloseAll_ClosesEveryOpenWindow()
        {
            var first = NewWindow("a");
            var second = NewWindow("b");
            var closed = NewWindow("c");
            _manager.Open(first);
            _manager.Open(second);

            _manager.CloseAll();

            Assert.That(first.IsOpen || second.IsOpen || closed.IsOpen, Is.False);
            Assert.That(_closed, Is.EquivalentTo(new[] { first, second }));
        }
    }
}
