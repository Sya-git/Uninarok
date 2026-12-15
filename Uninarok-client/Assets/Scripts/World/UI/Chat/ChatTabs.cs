using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-6; PLAN-0022 4.6. As abas da janela: a que está na tela, o menu de contexto de cada uma (criar, renomear,
    // apagar e filtros) e o que é lembrado neste computador. O histórico e o filtro de cada aba são do ChatLog.
    internal sealed class ChatTabs
    {
        const int NameMaxLength = 16;

        readonly (ChatCategory Category, string Text)[] _filters =
        {
            (ChatCategory.Talk, "Falas"),
            (ChatCategory.Whisper, "Sussurros"),
            (ChatCategory.Notice, "Avisos"),
            (ChatCategory.Item, "Itens e zeny"),
            (ChatCategory.Exp, "EXP"),
            (ChatCategory.SkillFail, "Falhas de skill"),
        };

        readonly ChatWindowView _view;
        readonly UiDialogs _dialogs;
        readonly PlayerPrefsChatPrefs _prefs;
        ChatLog _log;

        /// <summary>Índice da aba na tela.</summary>
        public int Active { get; private set; }

        public ChatTabs(ChatWindowView view, UiDialogs dialogs, PlayerPrefsChatPrefs prefs)
        {
            _view = view;
            _dialogs = dialogs;
            _prefs = prefs;
            view.TabClicked += Select;
            view.TabMenuRequested += OpenMenu;
        }

        /// <summary>Passa a mostrar as abas de <paramref name="log"/>, com o que foi lembrado; null, nenhuma.</summary>
        public void Attach(ChatLog log)
        {
            _log = log;
            if (log != null) _prefs.LoadTabs(log);
            Show();
        }

        void Show()
        {
            _view.Clear();
            if (_log == null)
            {
                _view.ShowTabs(Array.Empty<ChatTab>(), 0);
                return;
            }

            Active = Mathf.Clamp(Active, 0, _log.Tabs.Count - 1);
            _view.ShowTabs(_log.Tabs, Active);
            IReadOnlyList<ChatLine> lines = _log.Tabs[Active].Lines;
            foreach (ChatLine line in lines) _view.Add(line, lines.Count);
        }

        void Select(int index)
        {
            if (index == Active) return;

            Active = index;
            Show();
        }

        /// <summary>FR-38: a engrenagem abre o menu da aba que está na tela.</summary>
        public void OpenActiveMenu(Vector2 position)
        {
            if (_log != null) OpenMenu(Active, position);
        }

        void OpenMenu(int index, Vector2 position)
        {
            // Pela aba, não pelo índice: o menu e a caixa de nome agem depois.
            ChatLog log = _log;
            ChatTab tab = log.Tabs[index];
            var items = new UiMenuItem[3 + _filters.Length];
            items[0] = new UiMenuItem("Nova aba", () => AskName(name => Create(log, name)),
                enabled: log.Tabs.Count < ChatLog.MaxTabs);
            items[1] = new UiMenuItem("Renomear", () => AskName(name => Rename(log, tab, name)));
            items[2] = new UiMenuItem("Apagar", () => Remove(log, tab), enabled: log.Tabs.Count > 1);
            for (int i = 0; i < _filters.Length; i++)
            {
                ChatCategory category = _filters[i].Category;
                items[3 + i] = new UiMenuItem(_filters[i].Text, () => Toggle(log, tab, category),
                    isChecked: (tab.Filter & category) != 0);
            }

            UiContextMenu.Show(position, items);
        }

        void AskName(Action<string> named) => _dialogs.Input("Nome da aba", false, NameMaxLength, text =>
        {
            string name = text.Trim();
            if (name.Length > 0) named(name);
        });

        void Create(ChatLog log, string name)
        {
            if (log != _log || !log.AddTab(name)) return;

            Active = log.Tabs.Count - 1;
            _prefs.SaveTabs(log);
            Show();
        }

        void Rename(ChatLog log, ChatTab tab, string name)
        {
            if (log != _log || IndexOf(tab) < 0) return;

            tab.Name = name;
            _prefs.SaveTabs(log);
            _view.ShowTabs(log.Tabs, Active);
        }

        void Remove(ChatLog log, ChatTab tab)
        {
            if (log != _log) return;

            int index = IndexOf(tab);
            if (!log.RemoveTab(index)) return;

            // A aba na tela continua a mesma; apagada ela, entra a que ficou no lugar.
            if (index < Active) Active--;
            _prefs.SaveTabs(log);
            Show();
        }

        // O filtro novo vale para as linhas seguintes: as que a aba já tem ficam.
        void Toggle(ChatLog log, ChatTab tab, ChatCategory category)
        {
            if (log != _log || IndexOf(tab) < 0) return;

            tab.Filter ^= category;
            _prefs.SaveTabs(log);
        }

        int IndexOf(ChatTab tab)
        {
            for (int i = 0; i < _log.Tabs.Count; i++)
            {
                if (_log.Tabs[i] == tab) return i;
            }

            return -1;
        }
    }
}
