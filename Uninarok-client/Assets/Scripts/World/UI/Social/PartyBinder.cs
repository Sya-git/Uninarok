using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;
using Uninarok.World.UI.Chat;
using Uninarok.World.View;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-1, FR-3, FR-4, FR-6, FR-8, FR-10, FR-11; PLAN-0031 4.5, 4.6 e 5. Liga a janela de grupo e amigos ao jogo (objeto da cena
    // Bootstrap): o estado vem do OwnParty e do OwnFriends da sessão e o LateUpdate mantém a vista em dia. X, Esc e saída do
    // mundo são os da base. A janela só nasce na primeira abertura: Root.Windows e Root.Skin só valem depois do Awake do
    // UiRoot. Também abre as caixas de convite, de pedido de amizade e de confirmação e os menus das linhas, e acrescenta as
    // opções dele ao menu do jogador. Thread principal.
    [DisallowMultipleComponent]
    public sealed class PartyBinder : MonoBehaviour
    {
        const float DefaultXRatio = 0.6f, DefaultYRatio = 0.2f;   // em fração da tela; a posição lembrada vale mais

        // Ids da msgstringtable (linha a partir de 0).
        const int InviteMessage = 94, FriendRequestMessage = 818;
        const int LeaveMessage = 357, ExpelMessage = 363, PassLeadershipMessage = 1533, RemoveFriendMessage = 356;

        const string TalkOption = "Abrir Chat particular", AddMiniOption = "Adicionar mini-janela de grupo",
            RemoveMiniOption = "Remover mini-janela de grupo";
        const string PartyActionName = "World/PartyWindow", FriendsActionName = "World/FriendsWindow",
            ConfigActionName = "World/PartyConfigWindow";

        public WorldBootstrap World;
        public UiWorldBinder Ui;
        public UiRoot Root;
        public OwnInput Input;
        public ChatBinder Chat;
        public StyleSheet Style;             // UI/Social/Party.uss
        public PartySkin Skin;               // Data/UI/PartySkin.asset
        public VisualTreeAsset WindowTree;   // UI/Social/PartyWindow.uxml
        public VisualTreeAsset RowTree;      // UI/Social/PartyRow.uxml
        public VisualTreeAsset ConfigTree;   // UI/Social/PartyConfigWindow.uxml
        public VisualTreeAsset ContactsTree; // UI/Social/PartyContactsWindow.uxml (a T16.1 liga na cena)
        public VisualTreeAsset MiniTree;     // UI/Social/PartyMini.uxml (a T16.1 liga na cena)
        public BasicInfoBinder BasicInfo;    // o bloco de informações básicas e menus: onde ficam as mini-janelas (a T16.1 liga)

        readonly PartyPrefs _prefs = new PartyPrefs();   // o cadeado é o mesmo da janela (PlayerPrefs)
        PartyView _view;
        // Nasce com a janela.
        PartyForms _forms;
        // FR-24: nascem no Start (a HudLayer só vale depois do Awake do UiRoot); independem da janela.
        PartyMiniWindows _mini;
        InputAction _partyAction, _friendsAction, _configAction;
        // Sessão cujos Invited e Requested estão assinados.
        WorldSession _listened;

        /// <summary>A janela de grupo e amigos está aberta.</summary>
        public bool IsOpen => _view != null && _view.Window.IsOpen;

        bool ShortcutsAllowed => Ui != null && Ui.ShortcutsAllowed && !UiWorldBinder.AltAndCtrlPressed;

        void OnEnable()
        {
            InputActionAsset actions = Input != null ? Input.Actions : null;
            _partyAction = actions != null ? actions.FindAction(PartyActionName) : null;
            _friendsAction = actions != null ? actions.FindAction(FriendsActionName) : null;
            _configAction = actions != null ? actions.FindAction(ConfigActionName) : null;
        }

        void Start()
        {
            if (World == null || Root == null || WindowTree == null || RowTree == null || ConfigTree == null)
            {
                Debug.LogWarning("[World] party binder without world, UI root or a window UXML: the party window is not shown");
                enabled = false;
                return;
            }

            World.WorldLeft += OnWorldLeft;
            if (MiniTree != null)
                _mini = new PartyMiniWindows(Root, Skin, Style, MiniTree, new PartyMiniPrefs(), () => Ui != null && Ui.InGame,
                    () => BasicInfo != null ? BasicInfo.Block : default, ShowMiniMenu, () => _prefs.Locked);
            if (Chat != null) AddPlayerMenuOptions();
        }

        void Update()
        {
            if (World.Session != _listened) Listen(World.Session);
            if (_partyAction != null && _partyAction.WasPressedThisFrame() && ShortcutsAllowed) Toggle(PartyTab.Party);
            if (_friendsAction != null && _friendsAction.WasPressedThisFrame() && ShortcutsAllowed) Toggle(PartyTab.Friends);
            if (_configAction != null && _configAction.WasPressedThisFrame() && ShortcutsAllowed) ToggleConfig();
        }

        void OnDestroy()
        {
            Listen(null);
            _mini?.Clear();
            if (World != null) World.WorldLeft -= OnWorldLeft;
        }

        // PLAN-0031 5: outro personagem. A janela e as caixas saem pelo fluxo do UiWorldBinder.
        void OnWorldLeft()
        {
            _forms?.Close();
            UiContextMenu.Hide();
        }

        // Só redesenha se a sessão ou uma das versões mudou (PartyView.Refresh).
        void LateUpdate()
        {
            if (IsOpen) _view.Refresh(World.Session);
            _forms?.Refresh();
            _mini?.Refresh(World.Session);
        }

        /// <summary>
        /// FR-23: abre a janela "Configurar Grupo", ou fecha se já está aberta. Sem grupo, nada. A lupa da barra e o Alt+P a
        /// chamam.
        /// </summary>
        internal void ToggleConfig()
        {
            UiWindowManager windows = Root != null ? Root.Windows : null;
            if (!enabled || windows == null || World.Session == null) return;
            if (_view == null) CreateWindow(windows);
            _forms.ToggleConfig();
        }

        /// <summary>FR-17, FR-22: abre a janela "Configurar Contatos", ou fecha se já está aberta. A lupa da barra de amigos a chama.</summary>
        internal void ToggleContacts()
        {
            UiWindowManager windows = Root != null ? Root.Windows : null;
            if (!enabled || windows == null || World.Session == null) return;
            if (_view == null) CreateWindow(windows);
            _forms.ToggleContacts();
        }

        /// <summary>FR-1: abre a janela na aba lembrada, ou fecha se já está aberta. Sem sessão, não abre.</summary>
        public void Toggle() => Toggle(null);

        /// <summary>
        /// FR-1: os atalhos e o botão do menu. Fechada ou em outra aba, abre em <paramref name="tab"/>; já nela, fecha. Sem
        /// aba, vale a lembrada.
        /// </summary>
        internal void Toggle(PartyTab? tab)
        {
            UiWindowManager windows = Root != null ? Root.Windows : null;
            if (!enabled || windows == null) return;
            if (IsOpen && (tab == null || tab == _view.Tab))
            {
                windows.Close(_view.Window);
                return;
            }

            WorldSession session = World.Session;
            if (session == null) return;
            if (_view == null) CreateWindow(windows);

            if (tab != null) _view.SelectTab(tab.Value);
            _view.Refresh(session);
            if (!IsOpen) windows.Open(_view.Window);
        }

        // ---- menus (FR-6, FR-9, FR-14) ----

        // Sempre presentes: o servidor responde quando não é permitido.
        void AddPlayerMenuOptions()
        {
            Chat.PlayerMenu.Add(300, target => new UiMenuItem("Convidar para grupo",
                () => Chat.WithName(target, name => World.Session?.Party.Invite(name))));
            Chat.PlayerMenu.Add(400, target => new UiMenuItem("Adicionar aos amigos",
                () => Chat.WithName(target, name => World.Session?.Friends.Add(name))));
        }

        // Na própria linha, deixar o grupo. Transferir a liderança vale só para quem está online. As duas últimas opções criam e
        // tiram a mini-janela do membro (FR-24).
        void ShowMemberMenu(Vector2 position, PartyMember member) => ShowMemberMenu(position, member, false);

        // FR-28: na própria mini-janela, só "Deixar grupo" e remover; na de outro membro, o menu da linha dele.
        void ShowMiniMenu(Vector2 position, PartyMember member, bool own) => ShowMemberMenu(position, member, own);

        void ShowMemberMenu(Vector2 position, PartyMember member, bool fromOwnMini)
        {
            WorldSession session = World.Session;
            if (session == null) return;

            var items = new List<UiMenuItem>(5);
            if (member.CharId == (uint)session.CharacterId)
                items.Add(new UiMenuItem("Deixar grupo", ConfirmLeave));
            else
            {
                items.Add(new UiMenuItem(TalkOption, () => OpenWhisper(member.Name)));
                if (session.Party.IsLeader)
                {
                    items.Add(new UiMenuItem("Excluir do grupo", () => ConfirmExpel(member)));
                    items.Add(new UiMenuItem("Transferir a liderança", () => ConfirmPassLeadership(member),
                        enabled: member.Online));
                }
            }

            if (!fromOwnMini) items.Add(new UiMenuItem(AddMiniOption, () => _mini?.Add(member)));
            items.Add(new UiMenuItem(RemoveMiniOption, () => _mini?.Remove(member.CharId)));

            UiContextMenu.Show(position, items);
        }

        void ShowFriendMenu(Vector2 position, Friend friend) => UiContextMenu.Show(position, new[]
        {
            new UiMenuItem(TalkOption, () => OpenWhisper(friend.Name)),
            new UiMenuItem("Deletar", () => ConfirmRemoveFriend(friend)),
        });

        // ---- caixas (FR-3, FR-10) ----

        void Listen(WorldSession session)
        {
            if (_listened != null)
            {
                _listened.Party.Invited -= OnInvited;
                _listened.Friends.Requested -= OnFriendRequested;
            }

            _listened = session;
            if (session == null) return;

            session.Party.Invited += OnInvited;
            session.Friends.Requested += OnFriendRequested;
        }

        // A msg 94 começa com espaço: o nome do grupo vem antes. Cancelar e Esc recusam.
        void OnInvited(uint partyId, string partyName)
        {
            OwnParty party = _listened.Party;
            Root.Dialogs.Confirm(partyName + Text(InviteMessage), () => party.ReplyInvite(partyId, true),
                () => party.ReplyInvite(partyId, false));
        }

        void OnFriendRequested(uint accountId, uint charId, string name)
        {
            OwnFriends friends = _listened.Friends;
            Root.Dialogs.Confirm(ClientText.Format(Text(FriendRequestMessage), name),
                () => friends.Reply(accountId, charId, true), () => friends.Reply(accountId, charId, false));
        }

        // ---- confirmações (FR-6, FR-8): o mesmo caminho para os botões e o menu da linha; o /leave não passa por aqui ----

        internal void ConfirmLeave() => Ask(LeaveMessage, session => session.Party.Leave());

        internal void ConfirmExpel(PartyMember member) => Ask(ExpelMessage, session => session.Party.Expel(member));

        internal void ConfirmPassLeadership(PartyMember member) =>
            Ask(PassLeadershipMessage, session => session.Party.PassLeadership(member));

        internal void ConfirmRemoveFriend(Friend friend) =>
            Ask(RemoveFriendMessage, session => session.Friends.Remove(friend));

        void Ask(int message, Action<WorldSession> ok)
        {
            WorldSession session = World.Session;
            if (session != null) Root.Dialogs.Confirm(Text(message), () => ok(session));
        }

        // Sem o chat ou antes de a tabela carregar, o número, como nas linhas do chat.
        string Text(int id) => (Chat != null ? Chat.Message(id) : null) ?? $"[msg {id}]";

        void OpenWhisper(string name)
        {
            if (Chat != null) Chat.OpenWhisper(name);
        }

        void CreateWindow(UiWindowManager windows)
        {
            _view = new PartyView(Root, new PartyPrefs(), Skin, Style, WindowTree, RowTree, OpenWhisper);
            _forms = new PartyForms(Root, ConfigTree, Style, () => World.Session?.Party, _view.Window, ContactsTree, Chat,
                PartySkin.TitleStyleOf(Skin));
            // PLAN-0031 4.12: as configurações acompanham a janela: fecham com ela e ao trocar de aba.
            windows.Closed += window =>
            {
                if (window == _view.Window) _forms.Close();
            };
            _view.TabChanged += tab =>
            {
                if (tab == PartyTab.Friends) _forms.CloseConfig();
                else _forms.CloseContacts();
            };
            _view.BindRowMenus(ShowMemberMenu, ShowFriendMenu);
            _view.BindCreate((name, pickup, share) => World.Session?.Party.Create(name, pickup, share) ?? false);
            _view.BindBar(() => _forms.AskInvite(), ConfirmLeave, ConfirmRemoveFriend, ToggleConfig, ToggleContacts,
                () => _mini?.Arrange());

            // O tamanho do painel em pixels de painel; antes do primeiro layout, o da tela.
            var panel = Root.HudLayer.panel;
            Vector2 size = panel != null ? panel.visualTree.layout.size : Vector2.zero;
            if (!(size.x > 0f && size.y > 0f)) size = new Vector2(Screen.width, Screen.height);
            windows.Add(_view.Window, new Vector2(DefaultXRatio * size.x, DefaultYRatio * size.y));
        }
    }
}
