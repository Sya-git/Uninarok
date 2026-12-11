using System.Collections.Generic;
using NUnit.Framework;

namespace Uninarok.UI.Tests
{
    // SPEC-0018 FR-3; PLAN-0018 4.4 e 6. Menor prioridade roda antes; true consome.
    [Ignore("T1.2")]
    public class UiEscapeStackTests
    {
        // Sem handlers, ninguém consome.
        [Test]
        public void Dispatch_WithoutHandlers_ReturnsFalse()
        {
            var stack = new UiEscapeStack();

            Assert.That(stack.Dispatch(), Is.False);
        }

        // Um handler que consome: Dispatch devolve true e o handler roda uma vez.
        [Test]
        public void Dispatch_HandlerReturnsTrue_ReturnsTrueAndRunsOnce()
        {
            var stack = new UiEscapeStack();
            int calls = 0;
            stack.Register(0, () => { calls++; return true; });

            Assert.That(stack.Dispatch(), Is.True);
            Assert.That(calls, Is.EqualTo(1));
        }

        // Menor prioridade roda antes, mesmo registrada depois. Handlers sem consumir, para ver a ordem toda.
        [Test]
        public void Dispatch_RunsLowerPriorityFirst()
        {
            var stack = new UiEscapeStack();
            var order = new List<int>();
            stack.Register(20, () => { order.Add(20); return false; });
            stack.Register(0, () => { order.Add(0); return false; });
            stack.Register(10, () => { order.Add(10); return false; });

            stack.Dispatch();

            Assert.That(order, Is.EqualTo(new[] { 0, 10, 20 }));
        }

        // Um handler que devolve true interrompe a cadeia: os de prioridade maior não rodam.
        [Test]
        public void Dispatch_HandlerReturnsTrue_StopsChain()
        {
            var stack = new UiEscapeStack();
            int laterCalls = 0;
            stack.Register(0, () => true);
            stack.Register(10, () => { laterCalls++; return true; });

            Assert.That(stack.Dispatch(), Is.True);
            Assert.That(laterCalls, Is.EqualTo(0));
        }

        // Quando ninguém consome, Dispatch devolve false e todos os handlers rodaram.
        [Test]
        public void Dispatch_NobodyConsumes_ReturnsFalseAndRunsAll()
        {
            var stack = new UiEscapeStack();
            int calls = 0;
            stack.Register(0, () => { calls++; return false; });
            stack.Register(10, () => { calls++; return false; });
            stack.Register(20, () => { calls++; return false; });

            Assert.That(stack.Dispatch(), Is.False);
            Assert.That(calls, Is.EqualTo(3));
        }
    }
}
