using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Uninarok.UI.Tests
{
    // SPEC-0023 FR-11, FR-16; PLAN-0023 4.6 e 6. Captura do teclado, frame de liberação e pilha do Enter.
    [Ignore("pending T2.2")]
    public class UiKeyboardTests
    {
        int _frame;
        bool _textFocused;
        UiKeyboard _keyboard;

        [SetUp]
        public void SetUp()
        {
            _frame = 1;
            _textFocused = false;
            _keyboard = new UiKeyboard(() => _frame, () => _textFocused);
        }

        [Test]
        public void Captured_WithoutCaptureNorFocus_IsFalse()
        {
            Assert.That(_keyboard.Captured, Is.False);
        }

        [Test]
        public void Captured_WithActiveCapture_StaysTrueAcrossFrames()
        {
            _keyboard.Capture();
            _frame += 5;

            Assert.That(_keyboard.Captured, Is.True);
        }

        // A tecla que fecha quem capturava não pode acionar outra coisa no mesmo frame.
        [Test]
        public void Captured_ReleasedThisFrame_IsTrueUntilNextFrame()
        {
            IDisposable capture = _keyboard.Capture();
            _frame++;

            capture.Dispose();

            Assert.That(_keyboard.Captured, Is.True);
            _frame++;
            Assert.That(_keyboard.Captured, Is.False);
        }

        [Test]
        public void Captured_OneOfTwoCapturesReleased_StaysTrue()
        {
            IDisposable first = _keyboard.Capture();
            _keyboard.Capture();

            first.Dispose();
            _frame++;

            Assert.That(_keyboard.Captured, Is.True);
        }

        [Test]
        public void Dispose_Twice_DoesNotReleaseOtherCapture()
        {
            IDisposable first = _keyboard.Capture();
            _keyboard.Capture();

            first.Dispose();
            first.Dispose();
            _frame++;

            Assert.That(_keyboard.Captured, Is.True);
        }

        [Test]
        public void Captured_FollowsFocusedTextField()
        {
            _textFocused = true;
            Assert.That(_keyboard.Captured, Is.True);

            _textFocused = false;
            Assert.That(_keyboard.Captured, Is.False);
        }

        // Diálogo 0, NPC 10, chat 20, linha de dev 30, qualquer que seja a ordem de registro.
        [Test]
        public void Submit_RunsByPriority()
        {
            var order = new List<int>();
            foreach (int priority in new[] { 30, 10, 20, 0 })
            {
                _keyboard.Submit.Register(priority, () => { order.Add(priority); return false; });
            }

            Assert.That(_keyboard.Submit.Dispatch(), Is.False);
            Assert.That(order, Is.EqualTo(new[] { 0, 10, 20, 30 }));
        }

        // Quem não está ativo devolve false e passa a vez; o primeiro que consome encerra.
        [Test]
        public void Submit_FirstConsumerStopsChain()
        {
            var order = new List<int>();
            _keyboard.Submit.Register(30, () => { order.Add(30); return true; });
            _keyboard.Submit.Register(10, () => { order.Add(10); return false; });
            _keyboard.Submit.Register(20, () => { order.Add(20); return true; });

            Assert.That(_keyboard.Submit.Dispatch(), Is.True);
            Assert.That(order, Is.EqualTo(new[] { 10, 20 }));
        }
    }
}
