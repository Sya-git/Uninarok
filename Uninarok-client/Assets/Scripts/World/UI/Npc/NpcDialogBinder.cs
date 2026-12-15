using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-1 a FR-7, FR-9, FR-12; PLAN-0028 4.6 e 5. Liga a conversa com NPCs à tela
    // (objeto da cena Bootstrap): o clique no NPC vai ao modelo, o Changed do modelo atualiza as vistas e as ações delas
    // voltam ao modelo, assim como o teclado (Enter, Espaço, setas e Esc; FR-4 a FR-6). O texto e as opções são formatados
    // só quando mudam. As vistas nascem no Start: HudLayer, Keyboard e Positions só valem depois do Awake do UiRoot. Thread
    // principal.
    [DisallowMultipleComponent]
    public sealed class NpcDialogBinder : MonoBehaviour
    {
        // PLAN-0028 4.6: no Enter, depois dos diálogos (0); no Esc, depois deles (5) e antes das janelas (10).
        const int SubmitPriority = 10;
        const int EscapePriority = 8;

        public WorldBootstrap World;
        public OwnInput Input;
        public UiRoot Root;
        public UiWorldBinder Ui;
        public NpcSkin Skin;
        /// <summary><c>UI/Npc/NpcDialog.uss</c>.</summary>
        public StyleSheet Styles;
        /// <summary><c>UI/Npc/NpcTextBox.uxml</c>.</summary>
        public VisualTreeAsset TextBoxTree;
        /// <summary><c>UI/Npc/NpcMenu.uxml</c>.</summary>
        public VisualTreeAsset MenuTree;
        /// <summary><c>UI/Npc/NpcMenuRow.uxml</c>.</summary>
        public VisualTreeAsset MenuRowTree;
        /// <summary><c>UI/Npc/NpcInput.uxml</c>.</summary>
        public VisualTreeAsset InputTree;
        /// <summary><c>UI/Npc/NpcIllustration.uxml</c>.</summary>
        public VisualTreeAsset IllustrationTree;

        NpcTextBoxView _textBox;
        NpcMenuView _menu;
        NpcInputView _input;
        NpcIllustrationView _illustrationView;
        NpcIllustrationCache _illustrations;
        InputAction _space, _up, _down;
        // Sessão à qual o Changed está assinado: a do WorldBootstrap só existe depois do Start dele.
        WorldSession _listened;
        AsyncOperationHandle<ItemDatabase> _itemLoad;
        ItemDatabase _items;
        Func<uint, string> _itemName;
        // O que o modelo tinha quando o texto e as opções foram formatados; nulo: formatar de novo.
        string _rawText;
        string _richText = "";
        IReadOnlyList<string> _rawOptions;
        string[] _richOptions = Array.Empty<string>();
        bool _destroyed;

        internal NpcTextBoxView TextBox => _textBox;
        internal NpcMenuView Menu => _menu;
        internal NpcInputView InputBox => _input;
        internal NpcIllustrationView IllustrationView => _illustrationView;

        // Só para os testes, antes do Start: troca o cache que carrega do GRF importado.
        internal void UseIllustrations(NpcIllustrationCache illustrations) => _illustrations = illustrations;

        OwnNpcDialog Dialog => _listened?.NpcDialog;

        void Start()
        {
            if (World == null || Root == null)
            {
                Debug.LogWarning("[World] NPC dialog binder without world or UI root: NPC dialogs are not shown");
                enabled = false;
                return;
            }

            _textBox = new NpcTextBoxView(Root.HudLayer, Root.Positions, Skin, Styles, TextBoxTree);
            _menu = new NpcMenuView(Root.HudLayer, Root.Positions, Skin, Styles, MenuTree, MenuRowTree);
            _input = new NpcInputView(Root.HudLayer, Root.Positions, Root.Keyboard, Skin, Styles, InputTree);
            _illustrationView = new NpcIllustrationView(Root.HudLayer, IllustrationTree);
            _illustrations ??= new NpcIllustrationCache();
            _illustrations.Changed += OnIllustrationLoaded;

            _textBox.NextClicked += OnNext;
            _textBox.CloseClicked += OnClose;
            _menu.Chosen += OnChosen;
            _menu.CancelClicked += OnMenuCancelled;
            _input.NumberEntered += OnNumber;
            _input.TextEntered += OnText;

            if (Input != null) Input.NpcPressed += OnNpcPressed;
            World.WorldLeft += OnWorldLeft;

            // As pilhas não têm remoção: o registro é um só, e os tratadores consultam o estado.
            Root.Keyboard.Submit.Register(SubmitPriority, OnSubmit);
            if (Ui != null) Ui.Escape.Register(EscapePriority, OnEscape);
            // Quem liga o mapa World, com estas ações, é o OwnInput.
            InputActionAsset actions = Input != null ? Input.Actions : null;
            if (actions != null)
            {
                _space = actions.FindAction("World/DialogSpace");
                _up = actions.FindAction("World/DialogUp");
                _down = actions.FindAction("World/DialogDown");
            }

            _itemName = ItemName;
            _itemLoad = ItemDatabase.LoadAsync();
            _itemLoad.Completed += OnItemsLoaded;
        }

        void Update()
        {
            WorldSession session = World != null ? World.Session : null;
            if (session != _listened) Listen(session);
            // FR-12: a barra de progresso é respondida pelo modelo, no relógio real.
            Dialog?.Tick(Time.realtimeSinceStartupAsDouble);
            ReadKeys();
        }

        void Listen(WorldSession session)
        {
            Unlisten();
            _listened = session;
            if (session == null) return;
            session.NpcDialog.Changed += Refresh;
            Refresh();
        }

        void Unlisten()
        {
            if (_listened != null) _listened.NpcDialog.Changed -= Refresh;
            _listened = null;
        }

        // ---- modelo para as vistas ----

        void Refresh()
        {
            OwnNpcDialog dialog = Dialog;
            if (dialog == null) return;

            if (dialog.Text != _rawText)
            {
                _rawText = dialog.Text;
                _richText = Format(_rawText);
            }
            if (!ReferenceEquals(dialog.Options, _rawOptions))
            {
                _rawOptions = dialog.Options;
                _richOptions = new string[_rawOptions.Count];
                for (int i = 0; i < _richOptions.Length; i++) _richOptions[i] = Format(_rawOptions[i]);
            }

            _textBox.Refresh(dialog.BoxOpen, _richText, dialog.Prompt);
            _menu.Refresh(dialog.Prompt, _richOptions);
            _input.Refresh(dialog.Prompt);
            _illustrations.Show(dialog.Illustration);
            _illustrationView.Refresh(_illustrations.Sprite, dialog.IllustrationPosition);
        }

        // Os links saem antes das cores: a troca de cor escapa todo '<' que sobrar (PLAN-0028 4.4).
        string Format(string raw) => RoColorText.ToRichText(NpcTextMarkup.StripLinks(raw, _itemName));

        // Sem o banco (carregando ou com falha), o nome é o mesmo de um item desconhecido.
        string ItemName(uint id) => _items != null ? _items.Name(id, true) : "#" + id;

        void OnIllustrationLoaded()
        {
            if (Dialog != null) _illustrationView.Refresh(_illustrations.Sprite, Dialog.IllustrationPosition);
        }

        // ---- entrada para o modelo ----

        void OnNpcPressed(uint npcId) => World.Session?.NpcDialog.Talk(npcId);

        void OnNext() => Dialog?.Next();

        void OnClose() => Dialog?.PressClose();

        void OnChosen(int index) => Dialog?.Choose(index);

        void OnMenuCancelled() => Dialog?.CancelMenu();

        void OnNumber(int value) => Dialog?.AnswerNumber(value);

        void OnText(string value) => Dialog?.AnswerText(value);

        // ---- teclado ----

        // Sem conversa, com um diálogo modal (ou fechado neste frame) ou com a entrada do jogo desligada, as teclas são de outro.
        bool AcceptsKeys => Dialog is { IsOpen: true } && !Root.Dialogs.BlocksInput && (Input == null || Input.InputEnabled);

        void ReadKeys()
        {
            // O Espaço só aciona o Avançar ou o Fechar: no menu e na entrada não faz nada.
            if (Pressed(_space)) PressTextButton();
            if (Pressed(_up)) _menu.MoveSelection(-1);
            if (Pressed(_down)) _menu.MoveSelection(1);
        }

        bool Pressed(InputAction action) =>
            action != null && action.WasPressedThisFrame() && AcceptsKeys && !AuxChatFieldFocused;

        // SPEC-0022 FR-33: com o campo de 1:1 ou de sala focado, Enter, Espaço e setas são dele. O foco pode estar num filho.
        bool AuxChatFieldFocused
        {
            get
            {
                IPanel panel = Root.HudLayer.panel;
                for (var element = panel?.focusController?.focusedElement as VisualElement; element != null; element = element.parent)
                {
                    if (element.ClassListContains(UiWorldBinder.AuxChatFieldClass)) return true;
                }

                return false;
            }
        }

        void PressTextButton()
        {
            switch (Dialog.Prompt)
            {
                case NpcPrompt.Next: Dialog.Next(); break;
                case NpcPrompt.Close: Dialog.PressClose(); break;
            }
        }

        // FR-4: o Enter é da conversa aberta, mesmo sem nada a acionar (à espera do servidor).
        bool OnSubmit()
        {
            if (!AcceptsKeys || AuxChatFieldFocused) return false;

            switch (Dialog.Prompt)
            {
                case NpcPrompt.Menu: _menu.Confirm(); break;
                case NpcPrompt.Number:
                case NpcPrompt.Text: _input.Confirm(); break;
                default: PressTextButton(); break;
            }
            return true;
        }

        bool OnEscape()
        {
            if (!AcceptsKeys) return false;

            switch (Dialog.Prompt)
            {
                case NpcPrompt.Close: Dialog.PressClose(); return true;
                case NpcPrompt.Menu: Dialog.CancelMenu(); return true;
                default: return false;
            }
        }

        // ---- ciclo de vida ----

        void OnWorldLeft()
        {
            _illustrations.Release();
            _illustrationView.Refresh(null, 0);
        }

        void OnItemsLoaded(AsyncOperationHandle<ItemDatabase> load)
        {
            if (_destroyed) ReleaseItems();
            else if (load.Status == AsyncOperationStatus.Succeeded)
            {
                _items = load.Result;
                // Uma conversa já na tela troca os ids pelos nomes.
                _rawText = null;
                _rawOptions = null;
                Refresh();
            }
            else Debug.LogError("[World] no item data, item links in NPC dialogs are not named: " + load.OperationException?.Message);
        }

        void OnDestroy()
        {
            _destroyed = true;
            // O que ainda está carregando é solto pelo próprio Completed.
            if (!_itemLoad.IsValid() || _itemLoad.IsDone) ReleaseItems();
            // Start não rodou ou desistiu: nada mais foi criado.
            if (_textBox == null) return;

            if (Input != null) Input.NpcPressed -= OnNpcPressed;
            if (World != null) World.WorldLeft -= OnWorldLeft;
            Unlisten();
            _illustrations.Changed -= OnIllustrationLoaded;
            _illustrations.Release();
            // Solta a captura do teclado, se a entrada estava aberta.
            _input.Refresh(NpcPrompt.None);
            _textBox.Box.RemoveFromHierarchy();
            _menu.Box.RemoveFromHierarchy();
            _input.Box.RemoveFromHierarchy();
            _illustrationView.Image.RemoveFromHierarchy();
        }

        // O banco segura o handle da tabela e o handle da carga segura o seu: os dois são soltos.
        void ReleaseItems()
        {
            _items = null;
            if (!_itemLoad.IsValid()) return;
            if (_itemLoad.Status == AsyncOperationStatus.Succeeded) _itemLoad.Result.Release();
            Addressables.Release(_itemLoad);
            _itemLoad = default;
        }
    }
}
