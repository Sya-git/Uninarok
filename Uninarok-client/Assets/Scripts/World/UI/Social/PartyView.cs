using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.UI;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-1, FR-4, FR-8, FR-11, FR-14 a FR-17, FR-20; PLAN-0031 4.5 e 4.6. A janela de grupo e amigos na tela: título,
    // regras, linhas, abas, cadeado, redimensionamento, o duplo clique e o menu das linhas e a skill armada usada num membro. Só lê
    // o estado; redesenha quando a Version muda, e textos só são montados quando mudam. A hierarquia vem de PartyWindow.uxml
    // e PartyRow.uxml. Thread principal.
    internal sealed class PartyView
    {
        public const string WindowId = "party";

        const int ColumnStep = 20, RowHeight = 33;      // passos do UiResizer (PLAN-0031 4.5)
        const int MinColumns = 14, MaxColumns = 20, DefaultColumns = 14;
        const int MinRows = 3, MaxRows = 10, DefaultRows = 7;
        const int MaxMembers = 12;
        const string BadgeMe = "party-row__badge--me", BadgeOn = "party-row__badge--on", BadgeOff = "party-row__badge--off",
            BadgePlain = "party-row__badge--plain";

        // Uma linha, reaproveitada por posição.
        sealed class Row
        {
            public VisualElement Root, Hp, Fill;
            public PartyJobIcon Icon;
            public Label Level, Name, Map, HpText, Badge;
            public long ShownHp = -1, ShownMaxHp = -1;
            public int ShownLevel = -1;
            public string ShownName, ShownMap, ShownBadge;
            public string Tip;   // "Nome(Mapa)" inteiro da dica (FR-20); nulo na linha de amigo
            public bool Online;
            public PartyMember Member;   // nulo: linha de amigo
            public Friend Friend;        // nulo: linha de grupo
            public int SkillClicks;  // cliques da sequência atual gastos com skill armada
        }

        readonly PartyPrefs _prefs;
        readonly PartySkin _skin;
        readonly VisualTreeAsset _rowTree;
        readonly Action<string> _openWhisper;
        readonly VisualElement _body, _artTop, _artBottom, _barParty, _barFriends;
        Lock[] _locks;
        readonly ScrollView _list;
        readonly Button _partyTab, _friendsTab;
        readonly Label _title, _count, _countLabel;
        // FR-2: o formulário de criação, no lugar da lista quando a aba de grupo está sem grupo.
        readonly VisualElement _createForm;
        readonly TextField _createName;
        readonly RadioButtonGroup _createPickup, _createShare;
        Func<string, bool, bool, bool> _create;
        readonly List<Row> _rows = new List<Row>();
        readonly HotbarTooltip _tooltip;

        // FR-8: o amigo selecionado vale por AID e CID; o membro, pelo AID.
        bool _hasFriendSelection, _hasMemberSelection;
        uint _selectedFriendAid, _selectedFriendCid, _selectedMemberAid;
        Row _hovered;
        Vector2 _pointer;   // no painel

        Action<Vector2, PartyMember> _memberMenu;
        Action<Vector2, Friend> _friendMenu;

        Vector2Int _size;   // x: colunas; y: linhas
        WorldSession _shownSession;
        int _shownPartyVersion = -1, _shownFriendsVersion = -1;
        PartyTab? _shownTab;
        int _shownCount = -1;
        long _shownOwnHp = -1, _shownOwnMaxHp = -1;

        public PartyView(UiRoot root, PartyPrefs prefs, PartySkin skin, StyleSheet style, VisualTreeAsset windowTree,
            VisualTreeAsset rowTree, Action<string> openWhisper)
        {
            _prefs = prefs;
            _skin = skin;
            _rowTree = rowTree;
            _openWhisper = openWhisper;

            Window = new UiWindow(WindowId, "Party", root.Skin, PartySkin.TitleStyleOf(skin));
            Window.AddToClassList("party-window");
            if (style != null) Window.styleSheets.Add(style);

            // FR-1: o "-" recolhe a janela até o título; o estado não é gravado (sem PartyPrefs).
            Window.ShowMinimize = true;
            Window.MinimizeClicked += () => Window.Collapsed = !Window.Collapsed;

            TemplateContainer template = windowTree.CloneTree();
            _body = template.Q("party-body");
            VisualElement footer = template.Q("party-footer");
            Window.Content.Add(_body);
            Window.Footer.Add(footer);

            // FR-20: o Label da dica vem do UXML e passa para a camada acima das janelas.
            _tooltip = new HotbarTooltip(template.Q<Label>("hotbar-tooltip"), root.Overlay);
            if (style != null) _tooltip.Label.styleSheets.Add(style);

            _title = Window.Q<Label>("window-title");
            _title.enableRichText = false;   // o nome do grupo vem do servidor

            _list = _body.Q<ScrollView>("party-list");
            _artTop = _body.Q("party-friend-art-top");
            _artBottom = _body.Q("party-friend-art-bottom");
            if (skin != null)
            {
                SetArt(_artTop, skin.FriendArtTop);
                SetArt(_artBottom, skin.FriendArtBottom);
            }

            _createForm = _body.Q("party-create-form");
            _createName = _body.Q<TextField>("party-create-name");
            // Como os campos do chat: o Esc continua fechando a janela com o campo focado.
            _createName.AddToClassList(UiWorldBinder.ChatFieldClass);
            _createName.AddToClassList(UiWorldBinder.AuxChatFieldClass);
            _createPickup = _body.Q<RadioButtonGroup>("party-create-pickup");
            _createShare = _body.Q<RadioButtonGroup>("party-create-share");
            _body.Q<Button>("party-create-confirm").clicked += Create;
            // Uma janela escondida não perde o foco sozinha.
            root.Windows.Closed += window =>
            {
                if (window == Window) _createName.Blur();
            };

            _count = footer.Q<Label>("party-count");
            _countLabel = footer.Q<Label>("party-count-label");

            _partyTab = footer.Q<Button>("party-tab-party");
            _friendsTab = footer.Q<Button>("party-tab-friends");
            _partyTab.clicked += () => SelectTab(PartyTab.Party);
            _friendsTab.clicked += () => SelectTab(PartyTab.Friends);

            _barParty = footer.Q("party-bar-party");
            _barFriends = footer.Q("party-bar-friends");
            SetupBars();
            _locks = new[] { new Lock(_barParty.Q<Button>("party-lock")), new Lock(_barFriends.Q<Button>("party-lock-friends")) };
            foreach (Lock padlock in _locks) padlock.Wire(this);
            ApplyLock();

            _size = new Vector2Int(Stored(prefs.Columns, MinColumns, MaxColumns, DefaultColumns),
                Stored(prefs.Rows, MinRows, MaxRows, DefaultRows));
            ApplySize();
            footer.Q("party-resize").AddManipulator(new UiResizer(new Vector2(ColumnStep, RowHeight),
                new Vector2Int(MinColumns, MinRows), new Vector2Int(MaxColumns, MaxRows), () => _size, OnResized));
        }

        public UiWindow Window { get; }

        /// <summary>FR-8: o amigo selecionado (por AID e CID), ou nulo.</summary>
        internal Friend SelectedFriend
        {
            get
            {
                if (!_hasFriendSelection || _shownSession == null) return null;
                foreach (Friend friend in _shownSession.Friends.List)
                    if (friend.AccountId == _selectedFriendAid && friend.CharId == _selectedFriendCid) return friend;
                return null;
            }
        }

        /// <summary>A aba lembrada, que é a mostrada.</summary>
        public PartyTab Tab => _prefs.Tab;

        /// <summary>FR-14: o botão direito numa linha pede o menu dela, na posição do painel; com o cadeado fechado, não.</summary>
        public void BindRowMenus(Action<Vector2, PartyMember> member, Action<Vector2, Friend> friend)
        {
            _memberMenu = member;
            _friendMenu = friend;
        }

        /// <summary>
        /// FR-21, FR-22: as ações dos botões das barras. Configurar, convidar e sair são da aba de grupo; o 1:1 abre a conversa do amigo
        /// selecionado e a lixeira pede a remoção dele. A lupa dos amigos abre "Configurar Contatos"; ordenar (FR-27) volta as
        /// mini-janelas ao canto. Agência, folha e "?" ficam sem ação.
        /// </summary>
        public void BindBar(Action invite, Action leave, Action<Friend> removeFriend, Action config,
            Action contacts = null, Action arrange = null)
        {
            _barParty.Q<Button>("party-btn-sort").clicked += () => arrange?.Invoke();
            _barFriends.Q<Button>("party-btn-contacts").clicked += () => contacts?.Invoke();
            _barParty.Q<Button>("party-btn-config").clicked += () => config?.Invoke();
            _barParty.Q<Button>("party-btn-invite").clicked += () => invite?.Invoke();
            _barParty.Q<Button>("party-btn-leave").clicked += () => leave?.Invoke();
            _barFriends.Q<Button>("party-btn-chat").clicked += () =>
            {
                Friend friend = SelectedFriend;
                if (friend != null) _openWhisper(friend.Name);
            };
            _barFriends.Q<Button>("party-btn-delete").clicked += () =>
            {
                Friend friend = SelectedFriend;
                if (friend != null) removeFriend?.Invoke(friend);
            };
        }

        /// <summary>FR-2: a ação do botão "Criar" (nome, coleta compartilhada, divisão compartilhada); devolve se o pedido saiu.</summary>
        public void BindCreate(Func<string, bool, bool, bool> create) => _create = create;

        void Create()
        {
            if (_create != null && _create(_createName.value, _createPickup.value == 1, _createShare.value == 1))
                _createName.SetValueWithoutNotify(string.Empty);
        }

        /// <summary>Desenha a sessão, se ela, a aba ou uma das versões mudou.</summary>
        public void Refresh(WorldSession session)
        {
            if (session == null) return;

            PartyTab tab = _prefs.Tab;
            OwnParty party = session.Party;
            OwnFriends friends = session.Friends;
            // O HP do próprio vem do Status, que não mexe na Version do grupo: dois long por frame.
            OwnStatus status = session.Status;
            if (session == _shownSession && tab == _shownTab && party.Version == _shownPartyVersion &&
                friends.Version == _shownFriendsVersion && status.Hp == _shownOwnHp && status.MaxHp == _shownOwnMaxHp) return;

            _shownOwnHp = status.Hp;
            _shownOwnMaxHp = status.MaxHp;

            _shownSession = session;
            _shownTab = tab;
            _shownPartyVersion = party.Version;
            _shownFriendsVersion = friends.Version;

            bool partyTab = tab == PartyTab.Party;
            ApplyTabs(partyTab);
            // FR-2: sem grupo, a aba de grupo oferece o formulário no lugar da lista.
            bool createForm = partyTab && !party.InParty;
            Show(_createForm, createForm);
            Show(_list, !createForm);
            if (partyTab) DrawParty(session, party);
            else DrawFriends(friends);
        }

        /// <summary>FR-17, FR-23: a aba mudou de verdade (clique, atalho ou ciclo); traz a aba nova.</summary>
        public event Action<PartyTab> TabChanged;

        public void SelectTab(PartyTab tab)
        {
            bool changed = _prefs.Tab != tab;
            _prefs.Tab = tab;
            if (changed) TabChanged?.Invoke(tab);
            Refresh(_shownSession);
        }

        void DrawParty(WorldSession session, OwnParty party)
        {
            _title.text = party.InParty ? $"Grupo ({party.Name})" : "Grupo";

            int own = session.CharacterId;
            int count = party.Members.Count;
            if (count != _shownCount)
            {
                _shownCount = count;
                _count.text = $"{count}/{MaxMembers}";
            }

            for (int i = 0; i < count; i++)
            {
                PartyMember member = party.Members[i];
                Row row = RowAt(i);
                row.Root.RemoveFromClassList("party-row--friend");
                row.Root.RemoveFromClassList("party-row--online");
                row.Root.RemoveFromClassList("party-row--alt");
                row.Root.EnableInClassList("party-row--offline", !member.Online);
                bool isOwn = member.CharId == (uint)own;
                row.Root.EnableInClassList("party-row--own", isOwn);
                row.Online = member.Online;
                row.Member = member;
                row.Friend = null;
                if (row.ShownLevel != member.Level)
                {
                    row.ShownLevel = member.Level;
                    row.Level.text = "Lv." + member.Level;
                }
                if (row.ShownName != member.Name || row.ShownMap != member.Map)
                {
                    row.ShownName = member.Name;
                    row.ShownMap = member.Map;
                    row.Name.text = member.Name;
                    row.Map.text = "(" + member.Map + ")";
                    row.Tip = member.Name + "(" + member.Map + ")";
                }
                SetBadge(row, isOwn ? BadgeMe : member.Online ? BadgeOn : BadgeOff);
                row.Icon.Set(member.Job, member.Leader, member.Online, member.Dead);
                // FR-4: o HP do próprio vem do Status; dos outros, do último valor recebido. Sem máximo, sem barra.
                if (isOwn) SetHp(row, session.Status.MaxHp > 0, session.Status.Hp, session.Status.MaxHp);
                else SetHp(row, member.MaxHp > 0, member.Hp, member.MaxHp);
            }

            HideFrom(count);
            AfterDraw(count);
        }

        void DrawFriends(OwnFriends friends)
        {
            int count = friends.List.Count;
            _title.text = $"Amigos ({count}/{OwnFriends.Max})";
            for (int i = 0; i < count; i++)
            {
                Friend friend = friends.List[i];
                Row row = RowAt(i);
                row.Root.AddToClassList("party-row--friend");
                row.Root.RemoveFromClassList("party-row--offline");
                row.Root.RemoveFromClassList("party-row--own");
                row.Root.EnableInClassList("party-row--online", friend.Online);
                // FR-8: o amigo online alterna as duas cores por linha.
                row.Root.EnableInClassList("party-row--alt", (i & 1) == 1);
                row.Online = friend.Online;
                row.Member = null;
                row.Friend = friend;
                row.Tip = null;
                if (row.ShownName != friend.Name)
                {
                    row.ShownName = friend.Name;
                    row.Name.text = friend.Name;
                }
                // Na linha de amigo o Party.uss esconde ícone, nível, mapa, HP e selo; o estilo posto pela aba de grupo sai.
                row.Hp.style.display = StyleKeyword.Null;
            }

            // A seleção do amigo que saiu da lista não fica guardada.
            if (_hasFriendSelection && SelectedFriend == null) _hasFriendSelection = false;
            HideFrom(count);
            AfterDraw(count);
        }

        // Seleção e dica seguem o que as linhas mostram agora.
        void AfterDraw(int count)
        {
            ApplySelection();
            if (_hovered == null) return;
            if (_hovered.Tip == null || !_hovered.Root.visible || _rows.IndexOf(_hovered) >= count) HideTip();
            else _tooltip.Show(_hovered.Tip, _pointer);
        }

        void ApplySelection()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                bool selected = row.Friend != null
                    ? _hasFriendSelection && row.Friend.AccountId == _selectedFriendAid && row.Friend.CharId == _selectedFriendCid
                    : row.Member != null && _hasMemberSelection && row.Member.AccountId == _selectedMemberAid;
                row.Root.EnableInClassList("party-row--selected", selected);
            }

            UpdateBars();   // o 1:1 depende da seleção do amigo
        }

        void Select(Row row)
        {
            if (row.Friend != null)
            {
                _hasFriendSelection = true;
                _selectedFriendAid = row.Friend.AccountId;
                _selectedFriendCid = row.Friend.CharId;
            }
            else if (row.Member != null)
            {
                _hasMemberSelection = true;
                _selectedMemberAid = row.Member.AccountId;
            }
            ApplySelection();
        }

        void Hover(Row row, Vector2 position)
        {
            _hovered = row;
            _pointer = position;
            if (row.Tip == null) _tooltip.Hide();
            else _tooltip.Show(row.Tip, position);
        }

        void HideTip()
        {
            _hovered = null;
            _tooltip.Hide();
        }

        Row RowAt(int index)
        {
            while (_rows.Count <= index)
            {
                VisualElement element = _rowTree.CloneTree().Q("party-row");
                _list.Add(element);
                var row = new Row
                {
                    Root = element,
                    Icon = new PartyJobIcon(element.Q("party-icon"), _skin),
                    Level = element.Q<Label>("party-row-level"),
                    Name = element.Q<Label>("party-row-name"),
                    Map = element.Q<Label>("party-row-map"),
                    Hp = element.Q("party-row-hp"),
                    Fill = element.Q("party-row-hp-fill"),
                    HpText = element.Q<Label>("party-row-hp-text"),
                    Badge = element.Q<Label>("party-row-badge"),
                };
                element.RegisterCallback<ClickEvent>(evt => OnRowClick(row, evt));
                element.RegisterCallback<PointerDownEvent>(evt => OnRowPointerDown(row, evt));
                element.RegisterCallback<PointerEnterEvent>(evt => Hover(row, evt.position));
                element.RegisterCallback<PointerMoveEvent>(evt => Hover(row, evt.position));
                element.RegisterCallback<PointerLeaveEvent>(_ => { if (_hovered == row) HideTip(); });
                _rows.Add(row);
            }

            Show(_rows[index].Root, true);
            return _rows[index];
        }

        void HideFrom(int index)
        {
            for (int i = index; i < _rows.Count; i++) Show(_rows[i].Root, false);
        }

        // FR-16: com uma skill de unidade armada, o clique num membro online a usa nele, mesmo com o cadeado fechado; recusado,
        // ela segue armada. FR-14, FR-15: o duplo clique num nome online abre a conversa 1:1, a não ser com o cadeado fechado.
        // O clique da skill não conta para o duplo clique. A linha é reaproveitada: nome, alvo e estado valem na hora do clique.
        void OnRowClick(Row row, ClickEvent evt)
        {
            if (evt.button != 0) return;
            if (evt.clickCount == 1) row.SkillClicks = 0;   // começa outra sequência de cliques
            Select(row);

            OwnSkillUse skill = _shownSession.SkillUse;
            if (row.Member != null && row.Online && skill.State == SkillUseState.Armed && skill.ArmedTarget == SkillTarget.Unit)
            {
                row.SkillClicks = evt.clickCount;
                skill.UseOnUnit(row.Member.AccountId, evt.shiftKey);
                return;
            }

            if (evt.clickCount - row.SkillClicks != 2 || _prefs.Locked || !row.Online) return;
            _openWhisper(row.Name.text);
        }

        // FR-6, FR-14, FR-15. A linha é reaproveitada: o membro ou amigo é o que está nela na hora do aperto.
        void OnRowPointerDown(Row row, PointerDownEvent evt)
        {
            if (evt.button != (int)MouseButton.RightMouse) return;

            evt.StopPropagation();
            if (_prefs.Locked) return;
            if (row.Member != null) _memberMenu?.Invoke(evt.position, row.Member);
            else _friendMenu?.Invoke(evt.position, row.Friend);
        }

        static void SetHp(Row row, bool shown, long hp, long maxHp)
        {
            Show(row.Hp, shown);
            if (!shown || (hp == row.ShownHp && maxHp == row.ShownMaxHp)) return;

            row.ShownHp = hp;
            row.ShownMaxHp = maxHp;
            row.Fill.style.width = Length.Percent(100f * Mathf.Clamp01((float)((double)hp / maxHp)));
            row.HpText.text = $"{hp}/{maxHp}";
        }

        // Selo ME/ON/OFF: a imagem do PartySkin; sem ela, o texto sobre uma cor do Party.uss. Só muda quando o estado muda.
        void SetBadge(Row row, string state)
        {
            if (row.ShownBadge == state) return;

            row.ShownBadge = state;
            Sprite sprite = _skin == null ? null : state == BadgeMe ? _skin.BadgeMe : state == BadgeOn ? _skin.BadgeOn : _skin.BadgeOff;
            row.Badge.EnableInClassList(BadgeMe, state == BadgeMe);
            row.Badge.EnableInClassList(BadgeOn, state == BadgeOn);
            row.Badge.EnableInClassList(BadgeOff, state == BadgeOff);
            row.Badge.EnableInClassList(BadgePlain, sprite == null);
            row.Badge.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.Null);
            row.Badge.text = sprite != null ? string.Empty : state == BadgeMe ? "ME" : state == BadgeOn ? "ON" : "OFF";
        }

        // ---- abas, cadeado e tamanho ----

        void ApplyTabs(bool partyTab)
        {
            _partyTab.EnableInClassList("party-tab--selected", partyTab);
            _friendsTab.EnableInClassList("party-tab--selected", !partyTab);
            Show(_count, partyTab);
            Show(_countLabel, partyTab);
            Show(_artTop, !partyTab && _skin != null && _skin.FriendArtTop != null);
            Show(_artBottom, !partyTab && _skin != null && _skin.FriendArtBottom != null);
            Show(_barParty, partyTab);
            Show(_barFriends, !partyTab);
        }

        // ---- barras de botões (FR-21, FR-22) ----

        // O cadeado das duas barras: o mesmo estado, a imagem de fechado ou aberto e os estados do ponteiro.
        sealed class Lock
        {
            public readonly Button Button;
            bool _over, _down;

            public Lock(Button button) => Button = button;

            public void Wire(PartyView view)
            {
                Button.clicked += view.ToggleLock;
                Button.RegisterCallback<PointerEnterEvent>(_ => { _over = true; view.ApplyLock(); });
                Button.RegisterCallback<PointerLeaveEvent>(_ => { _over = false; view.ApplyLock(); });
                Button.RegisterCallback<PointerDownEvent>(evt => { _down = evt.button == 0; view.ApplyLock(); },
                    TrickleDown.TrickleDown);
                Button.RegisterCallback<PointerUpEvent>(_ => { _down = false; view.ApplyLock(); }, TrickleDown.TrickleDown);
                Button.RegisterCallback<PointerCaptureOutEvent>(_ => { _down = false; view.ApplyLock(); });
            }

            // Sem a imagem de um estado, vale a do anterior, como no UiSkin.ApplyStates.
            public Sprite Pick(PartyButtonArt art)
            {
                Sprite over = art.Over != null ? art.Over : art.Normal;
                Sprite pressed = art.Pressed != null ? art.Pressed : over;
                return _down ? pressed : _over ? over : art.Normal;
            }
        }

        // Cria os botões na ordem da arte; o desabilitado é só classe e SetEnabled (SetBarButtons).
        const float BarCapWidth = 6f;

        void SetupBars()
        {
            if (_skin == null) return;

            // FR-21: a moldura cinza de borda a borda atrás dos botões; sem as três peças, vale o estilo atual.
            UiSkin.ApplyStrip(_barParty, "party-bar--skinned", _skin.BarLeft, _skin.BarMid, _skin.BarRight);
            UiSkin.ApplyStrip(_barFriends, "party-bar--skinned", _skin.BarLeft, _skin.BarMid, _skin.BarRight);

            AddFill(_barParty);
            AddFill(_barFriends);

            Bar(_barParty, ("party-btn-agency", _skin.Agency), ("party-btn-config", _skin.Config),
                ("party-btn-invite", _skin.Invite), ("party-btn-leave", _skin.Leave), ("party-btn-sort", _skin.Sort));
            Bar(_barFriends, ("party-btn-leaf", _skin.Leaf), ("party-btn-chat", _skin.PrivateChat),
                ("party-btn-help", _skin.Help), ("party-btn-contacts", _skin.Config), ("party-btn-delete", _skin.Delete));
        }

        // FR-21, D18, T18.12: o fundo do botão à direita do último botão, de x 0 até a ponta direita (6 px), sem a listra.
        // As peças btnbar_left/right viram pontas de 6 px (o recorte à esquerda/direita da arte; USS .party-bar__cap--*) e o
        // meio fica sob o fundo; as pontas arredondadas de cima vêm do recorte arredondado da barra (USS .party-bar--skinned).
        // Entra depois das três peças e antes dos botões (moldura, fundo, botões); só em barra com moldura.
        void AddFill(VisualElement bar)
        {
            if (!bar.ClassListContains("party-bar--skinned")) return;

            VisualElement capLeft = bar.Q("piece-left");
            VisualElement capRight = bar.Q("piece-right");
            capLeft.AddToClassList("party-bar__cap--left");
            capRight.AddToClassList("party-bar__cap--right");
            capLeft.style.width = BarCapWidth;
            capRight.style.width = BarCapWidth;
            bar.Q("piece-mid").style.left = BarCapWidth;
            bar.Q("piece-mid").style.right = BarCapWidth;

            var fill = new VisualElement { name = "party-bar-fill", pickingMode = PickingMode.Ignore };
            fill.AddToClassList("party-bar__fill");
            if (_skin.BarFill != null) fill.style.backgroundImage = new StyleBackground(_skin.BarFill);
            bar.Insert(3, fill);
        }

        // Com a imagem normal, o botão ganha as três imagens por UiSkin.ApplyStates e, se existir, o overlay da _disable;
        // sem a _disable, a classe --gray faz o cinza e o esmaecido. Sem a normal, o botão fica liso (--plain).
        static void Bar(VisualElement bar, params (string Name, PartyButtonArt Art)[] buttons)
        {
            foreach ((string name, PartyButtonArt art) in buttons)
            {
                Button button = bar.Q<Button>(name);
                if (button == null || art.Normal == null) continue;

                button.RemoveFromClassList("party-bar__button--plain");
                UiSkin.ApplyStates(button, "party-bar__button--skinned", art.Normal, art.Over, art.Pressed);
                if (art.Disabled != null)
                {
                    var overlay = new VisualElement { pickingMode = PickingMode.Ignore };
                    overlay.AddToClassList("party-bar__disabled-art");
                    overlay.style.backgroundImage = new StyleBackground(art.Disabled);
                    button.Add(overlay);
                }
                else button.AddToClassList("party-bar__button--gray");
            }
        }

        static void Disable(VisualElement element, bool disabled)
        {
            element.EnableInClassList("party-bar__button--disabled", disabled);
            element.SetEnabled(!disabled);
        }

        // FR-21, FR-22: agência, folha e "?" sempre; configurar, sair e ordenar sem grupo; convidar sem liderança; 1:1 sem seleção.
        void UpdateBars()
        {
            WorldSession session = _shownSession;
            if (session == null) return;

            bool inParty = session.Party.InParty;
            Disable(_barParty.Q("party-btn-agency"), true);
            Disable(_barParty.Q("party-btn-config"), !inParty);
            Disable(_barParty.Q("party-btn-invite"), !inParty || !session.Party.IsLeader);
            Disable(_barParty.Q("party-btn-leave"), !inParty);
            Disable(_barParty.Q("party-btn-sort"), !inParty);
            Disable(_barFriends.Q("party-btn-leaf"), true);
            Disable(_barFriends.Q("party-btn-help"), true);
            Disable(_barFriends.Q("party-btn-chat"), SelectedFriend == null);
        }

        static void SetArt(VisualElement element, Sprite sprite)
        {
            if (sprite == null) return;
            element.style.backgroundImage = new StyleBackground(sprite);
            element.style.width = sprite.rect.width;
            element.style.height = sprite.rect.height;
        }

        void ToggleLock()
        {
            _prefs.Locked = !_prefs.Locked;
            ApplyLock();
        }

        void ApplyLock()
        {
            bool locked = _prefs.Locked;
            bool art = _skin != null && _skin.LockClosed.Normal != null && _skin.LockOpen.Normal != null;
            foreach (Lock padlock in _locks)
            {
                Button button = padlock.Button;
                button.EnableInClassList("party-lock--on", locked);
                // Sem as imagens, o botão fica com o estilo do Party.uss.
                button.EnableInClassList("party-bar__button--plain", !art);
                if (art) button.style.backgroundImage = new StyleBackground(padlock.Pick(locked ? _skin.LockClosed : _skin.LockOpen));
            }
        }

        static int Stored(int value, int min, int max, int fallback) => value == 0 ? fallback : Mathf.Clamp(value, min, max);

        void OnResized(Vector2Int size)
        {
            _size = size;
            _prefs.Columns = size.x;
            _prefs.Rows = size.y;
            ApplySize();
        }

        void ApplySize()
        {
            _body.style.width = _size.x * ColumnStep;
            _list.style.height = _size.y * RowHeight;
        }

        static void Show(VisualElement element, bool shown) =>
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
