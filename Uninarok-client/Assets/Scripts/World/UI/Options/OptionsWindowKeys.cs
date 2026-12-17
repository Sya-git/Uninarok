using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-15 a FR-17; plano §4.8, §4.10. A janela de atalhos: três abas (Barras, Interface, Emotes), uma lista rolável com
    // uma linha por ação (ação, tecla e botão Mudar, clonada de KeyRow.uxml) e o botão Padrão da aba (confirma antes). Mudar marca a
    // linha ("Pressione a tecla…") e lê o teclado por quadro até uma tecla valer; Esc cancela; tecla reservada mostra um aviso de uma
    // linha e a captura segue; combinação já usada pergunta antes de tirar da outra ação. Durante a captura o teclado fica preso no
    // UiKeyboard, para a tecla apertada não acionar outro atalho (nem o Esc abrir o menu). Relê no KeyBindings.Changed, só
    // escrevendo no texto quando difere (sem alocação por frame). Thread principal.
    internal sealed class OptionsWindowKeys : IDisposable
    {
        public const string Id = "options.keys";
        public const string Capturing = "Pressione a tecla…";
        static readonly Vector2 DefaultPosition = new Vector2(360f, 140f);

        static readonly KeyTab[] Tabs = { KeyTab.Bars, KeyTab.Interface, KeyTab.Emotes };
        static readonly string[] TabButtons = { "tab-bars", "tab-interface", "tab-emotes" };

        readonly UiRoot _root;
        readonly KeyBindings _keys;
        readonly IKeyboardState _keyboard = new InputKeyboardState();
        readonly UiWindow _window;
        readonly ScrollView _list;
        readonly Label _notice;
        readonly VisualElement[] _rows = new VisualElement[KeyActions.Count];
        readonly Label[] _keyLabels = new Label[KeyActions.Count];
        readonly Button[] _tabButtons = new Button[Tabs.Length];

        KeyTab _tab = KeyTab.Bars;
        int _capturing = -1;
        IDisposable _hold;
        // A captura do teclado só solta no quadro seguinte ao fim: os atalhos do mesmo quadro ainda não veem a tecla.
        int _releaseAfterFrame = -1;

        // tree: UI/Options/OptionsKeys.uxml; rowTree: UI/Options/KeyRow.uxml.
        public OptionsWindowKeys(UiRoot root, VisualTreeAsset tree, VisualTreeAsset rowTree, StyleSheet styles, KeyBindings keys)
        {
            _root = root;
            _keys = keys;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, "Teclas de atalho", root.Skin);
            _window.AddToClassList("options-window");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os controles do dono anterior ligam no KeyBindings dele: são refeitos.
            _window.Content.Clear();
            tree.CloneTree(_window.Content);

            _list = _window.Content.Q<ScrollView>("list");
            _notice = _window.Content.Q<Label>("notice");
            for (int i = 0; i < Tabs.Length; i++)
            {
                KeyTab tab = Tabs[i];
                _tabButtons[i] = _window.Content.Q<Button>(TabButtons[i]);
                _tabButtons[i].clicked += () => ShowTab(tab);
            }
            _window.Content.Q<Button>("reset").clicked += AskReset;

            // Só as ações da tabela: uma linha por id, criada uma vez e posta na lista da aba aberta.
            for (int action = 0; action < KeyActions.Count; action++)
            {
                int id = action;
                VisualElement row = rowTree.CloneTree();
                row.Q<Label>("action").text = KeyActions.Title(id);
                _keyLabels[id] = row.Q<Label>("key");
                row.Q<Button>("change").clicked += () => BeginCapture(id);
                _rows[id] = row;
            }

            if (registered == null) root.Windows.Add(_window, DefaultPosition);
            root.Windows.Closed += OnClosed;
            keys.Changed += Refresh;
            Fill();
            Refresh();
        }

        public bool IsOpen => _window.IsOpen;

        /// <summary>A linha em captura (id da ação), ou -1.</summary>
        public int CapturingAction => _capturing;

        public void Open()
        {
            Refresh();
            _root.Windows.Open(_window);
        }

        public void Toggle()
        {
            if (_window.IsOpen) _root.Windows.Close(_window);
            else Open();
        }

        public void Dispose()
        {
            _keys.Changed -= Refresh;
            _root.Windows.Closed -= OnClosed;
            EndCapture();
            ReleaseKeyboard();
            _root.Windows.Close(_window);
        }

        /// <summary>Por quadro, chamado pelo GameOptionsBinder: sem captura só confere se há teclado a soltar.</summary>
        public void Update()
        {
            if (_capturing < 0)
            {
                if (_hold != null && Time.frameCount > _releaseAfterFrame) ReleaseKeyboard();
                return;
            }

            // Esc cancela a captura (e só ela: o teclado preso impede o resto do Esc do jogo neste quadro).
            if (_keyboard.WasPressedThisFrame(Key.Escape))
            {
                EndCapture();
                return;
            }

            if (_keys.TryCapture(out KeyChord chord))
            {
                Commit(chord);
                return;
            }

            // TryCapture recusa Shift e tecla reservada sem dizer qual: aqui só vira o aviso, e a captura segue.
            if (_keyboard.TryReadPressed(out Key key))
            {
                if (_keyboard.Shift) Notice("Shift não pode fazer parte da tecla.");
                else Notice("A tecla " + new KeyChord(key, _keyboard.Alt, _keyboard.Ctrl) + " é reservada.");
            }
        }

        // FR-16: marca a linha e prende o teclado.
        void BeginCapture(int action)
        {
            if (_capturing == action) return;
            if (_capturing >= 0) EndCapture();
            _capturing = action;
            _notice.text = "";
            _keyLabels[action].text = Capturing;
            if (_hold == null) _hold = _root.Keyboard.Capture();
            _releaseAfterFrame = int.MaxValue;
        }

        void EndCapture()
        {
            if (_capturing < 0) return;
            int action = _capturing;
            _capturing = -1;
            _releaseAfterFrame = Time.frameCount;
            string label = _keys.Label(action);
            if (_keyLabels[action].text != label) _keyLabels[action].text = label;
        }

        void ReleaseKeyboard()
        {
            _hold?.Dispose();
            _hold = null;
        }

        void Commit(KeyChord chord)
        {
            int action = _capturing;
            switch (_keys.Assign(action, chord))
            {
                case KeyAssign.Assigned:
                    EndCapture();
                    break;
                case KeyAssign.Reserved:
                    Notice("A tecla " + chord + " é reservada.");
                    break;
                case KeyAssign.NeedsConfirmation:
                    _keys.TryFindOwner(chord, action, out int other);
                    EndCapture();
                    _root.Dialogs.Confirm("A tecla já é de " + KeyActions.Title(other) + ". Trocar?",
                        () => _keys.Assign(action, chord, takeFromOther: true));
                    break;
            }
        }

        void Notice(string text)
        {
            if (_notice.text != text) _notice.text = text;
        }

        void OnClosed(UiWindow window)
        {
            if (ReferenceEquals(window, _window)) EndCapture();
        }

        void ShowTab(KeyTab tab)
        {
            if (_tab == tab) return;
            EndCapture();
            _tab = tab;
            Fill();
            Refresh();
        }

        // As linhas da aba aberta na lista.
        void Fill()
        {
            _list.Clear();
            for (int action = 0; action < KeyActions.Count; action++)
                if (KeyActions.Tab(action) == _tab) _list.Add(_rows[action]);
            for (int i = 0; i < Tabs.Length; i++)
                _tabButtons[i].EnableInClassList("options__tab--active", Tabs[i] == _tab);
            _notice.text = "";
        }

        // FR-13: só restaura a aba depois do OK.
        void AskReset()
        {
            KeyTab tab = _tab;
            _root.Dialogs.Confirm("Restaurar as teclas desta aba para o padrão?", () => _keys.Reset(tab));
        }

        // Só escreve no texto quando difere; a linha em captura mantém o pedido.
        void Refresh()
        {
            for (int action = 0; action < KeyActions.Count; action++)
            {
                if (action == _capturing) continue;
                string label = _keys.Label(action);
                if (_keyLabels[action].text != label) _keyLabels[action].text = label;
            }
        }
    }
}
