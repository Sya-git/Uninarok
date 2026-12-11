using System;
using System.Collections.Generic;

namespace Uninarok.UI
{
    // SPEC-0018 FR-3; PLAN-0018 4.4. Pilha de prioridades do Esc.
    public sealed class UiEscapeStack
    {
        readonly struct Entry
        {
            public readonly int Priority;
            public readonly Func<bool> Handler;

            public Entry(int priority, Func<bool> handler)
            {
                Priority = priority;
                Handler = handler;
            }
        }

        // Ordenada por prioridade já no registro, para o Dispatch não alocar.
        readonly List<Entry> _entries = new List<Entry>();

        // menor roda antes; true consome
        public void Register(int priority, Func<bool> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            // Prioridades iguais mantêm a ordem de registro.
            int index = _entries.Count;
            while (index > 0 && _entries[index - 1].Priority > priority) index--;
            _entries.Insert(index, new Entry(priority, handler));
        }

        public bool Dispatch()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Handler()) return true;
            }

            return false;
        }
    }
}
