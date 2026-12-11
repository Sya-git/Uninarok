using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI.Tests
{
    // SPEC-0018 FR-2; PLAN-0018 4.2 e 6. A posição guardada volta numa instância nova do armazenamento. Os ids são só de
    // teste, e as chaves são apagadas do PlayerPrefs de quem desenvolve.
    public class WindowPositionStoreTests
    {
        readonly List<string> _ids = new List<string>();

        [TearDown]
        public void TearDown()
        {
            foreach (string id in _ids) PlayerPrefs.DeleteKey(Key(id));
            _ids.Clear();
            PlayerPrefs.Save();
        }

        static string Key(string id) => "Uninarok.UI.Window." + id;

        string NewId()
        {
            string id = "test." + Guid.NewGuid().ToString("N");
            _ids.Add(id);
            return id;
        }

        // Id nunca salvo: não há posição.
        [Test]
        public void TryLoad_UnknownId_ReturnsFalse()
        {
            bool loaded = new WindowPositionStore().TryLoad(NewId(), out _);

            Assert.That(loaded, Is.False);
        }

        // O que foi salvo volta numa instância nova, pela chave do plano.
        [Test]
        public void Save_ThenLoadFromNewStore_ReturnsPosition()
        {
            string id = NewId();

            new WindowPositionStore().Save(id, new Vector2(123.456f, 0.1f));

            Assert.That(PlayerPrefs.HasKey(Key(id)), Is.True);
            Assert.That(new WindowPositionStore().TryLoad(id, out Vector2 position), Is.True);
            Assert.That(position.x, Is.EqualTo(123.456f));
            Assert.That(position.y, Is.EqualTo(0.1f));
        }

        // Vale a última posição, e cada id tem a sua.
        [Test]
        public void Save_Again_ReplacesOnlyThatId()
        {
            string first = NewId();
            string second = NewId();
            var store = new WindowPositionStore();
            store.Save(first, new Vector2(1f, 2f));
            store.Save(second, new Vector2(3f, 4f));

            store.Save(first, new Vector2(5f, 6f));

            store.TryLoad(first, out Vector2 firstPosition);
            store.TryLoad(second, out Vector2 secondPosition);
            Assert.That(firstPosition, Is.EqualTo(new Vector2(5f, 6f)));
            Assert.That(secondPosition, Is.EqualTo(new Vector2(3f, 4f)));
        }

        // Salvar com um separador decimal e ler com outro não muda a posição.
        [Test]
        public void Save_UnderCommaDecimalCulture_LoadsUnderInvariant()
        {
            string id = NewId();
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
                new WindowPositionStore().Save(id, new Vector2(12.5f, 700.25f));
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

                Assert.That(new WindowPositionStore().TryLoad(id, out Vector2 position), Is.True);
                Assert.That(position, Is.EqualTo(new Vector2(12.5f, 700.25f)));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        // Um valor que não é uma posição conta como nada guardado.
        [TestCase("")]
        [TestCase("lixo")]
        [TestCase("10")]
        [TestCase("10;abc")]
        public void TryLoad_InvalidValue_ReturnsFalse(string value)
        {
            string id = NewId();
            PlayerPrefs.SetString(Key(id), value);

            bool loaded = new WindowPositionStore().TryLoad(id, out _);

            Assert.That(loaded, Is.False);
        }

        // Uma janela e um bloco criados depois começam onde foram deixados, e não na posição padrão.
        [Test]
        public void SavedPosition_IsRestoredByWindowAndBlock()
        {
            string windowId = NewId();
            string blockId = NewId();
            var previousSession = new WindowPositionStore();
            previousSession.Save(windowId, new Vector2(55f, 66f));
            previousSession.Save(blockId, new Vector2(77f, 88f));

            var store = new WindowPositionStore();
            var window = new UiWindow(windowId, windowId, null);
            new UiWindowManager(new VisualElement(), store).Add(window, new Vector2(10f, 20f));
            var block = new VisualElement();
            block.AddManipulator(new UiDragMover(block, blockId, store, new Vector2(10f, 20f)));

            Assert.That(window.style.left.value.value, Is.EqualTo(55f));
            Assert.That(window.style.top.value.value, Is.EqualTo(66f));
            Assert.That(block.style.left.value.value, Is.EqualTo(77f));
            Assert.That(block.style.top.value.value, Is.EqualTo(88f));
        }
    }
}
