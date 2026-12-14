using System;
using System.Collections;
using System.Collections.Generic;

namespace Uninarok.World.Chat
{
    /// <summary>Uma aba do chat: nome, filtro e as últimas <see cref="ChatLog.MaxLines"/> linhas (SPEC-0022 FR-4, FR-6).</summary>
    public sealed class ChatTab
    {
        public string Name;
        /// <summary>Categorias que a aba mostra. Mudar o filtro vale para as linhas seguintes.</summary>
        public ChatCategory Filter;

        readonly Ring _lines = new Ring(ChatLog.MaxLines);

        internal ChatTab(string name, ChatCategory filter)
        {
            Name = name;
            Filter = filter;
        }

        /// <summary>Da mais antiga à mais nova.</summary>
        public IReadOnlyList<ChatLine> Lines => _lines;

        internal bool Accepts(ChatCategory category) => category == ChatCategory.None || (Filter & category) != 0;

        /// <summary>Devolve true quando a linha mais antiga foi descartada.</summary>
        internal bool Append(ChatLine line) => _lines.Add(line);

        internal void Clear() => _lines.Clear();

        sealed class Ring : IReadOnlyList<ChatLine>
        {
            readonly ChatLine[] _items;
            int _start;

            public Ring(int capacity) => _items = new ChatLine[capacity];

            public int Count { get; private set; }

            public ChatLine this[int index]
            {
                get
                {
                    if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                    return _items[(_start + index) % _items.Length];
                }
            }

            public bool Add(ChatLine line)
            {
                if (Count < _items.Length)
                {
                    _items[(_start + Count++) % _items.Length] = line;
                    return false;
                }
                _items[_start] = line;
                _start = (_start + 1) % _items.Length;
                return true;
            }

            public void Clear()
            {
                Array.Clear(_items, 0, _items.Length);
                _start = 0;
                Count = 0;
            }

            public IEnumerator<ChatLine> GetEnumerator()
            {
                for (int i = 0; i < Count; i++) yield return this[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }

    /// <summary>
    /// Histórico do chat separado por abas (SPEC-0022 FR-4, FR-6, FR-7; plano §4.2). Começa com as duas abas do FR-6 e
    /// nunca fica sem nenhuma.
    /// </summary>
    public sealed class ChatLog
    {
        public const int MaxLines = 400, MaxTabs = 6;

        const ChatCategory AllCategories = ChatCategory.Talk | ChatCategory.Whisper | ChatCategory.Notice |
                                           ChatCategory.Item | ChatCategory.Exp | ChatCategory.SkillFail;

        readonly List<ChatTab> _tabs = new List<ChatTab>(MaxTabs)
        {
            new ChatTab("Conversa", ChatCategory.Talk | ChatCategory.Whisper | ChatCategory.Notice | ChatCategory.Item),
            new ChatTab("Batalha", ChatCategory.Item | ChatCategory.Exp | ChatCategory.SkillFail),
        };

        public IReadOnlyList<ChatTab> Tabs => _tabs;

        /// <summary>Aba, linha e se a mais antiga da aba foi descartada; uma vez por aba que recebe a linha.</summary>
        public event Action<int, ChatLine, bool> Added;

        public void Add(ChatLine line)
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                var tab = _tabs[i];
                if (!tab.Accepts(line.Category)) continue;
                bool dropped = tab.Append(line);
                Added?.Invoke(i, line, dropped);
            }
        }

        /// <summary>A aba nova mostra tudo. False quando já há <see cref="MaxTabs"/>.</summary>
        public bool AddTab(string name)
        {
            if (_tabs.Count >= MaxTabs) return false;
            _tabs.Add(new ChatTab(name, AllCategories));
            return true;
        }

        /// <summary>False para índice inexistente ou para a última aba.</summary>
        public bool RemoveTab(int i)
        {
            if (_tabs.Count <= 1 || i < 0 || i >= _tabs.Count) return false;
            _tabs.RemoveAt(i);
            return true;
        }

        /// <summary>Apaga as linhas de todas as abas; abas e filtros ficam.</summary>
        public void ClearLines()
        {
            foreach (var tab in _tabs) tab.Clear();
        }
    }
}
