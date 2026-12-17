using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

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
        readonly VisualElement _body, _artTop, _artBottom;
        readonly ScrollView _list;
        readonly Button _partyTab, _friendsTab;
        readonly Label _title, _count, _countLabel;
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

            Window = new UiWindow(WindowId, "Party", root.Skin);
            Window.AddToClassList("party-window");
            if (style != null) Window.styleSheets.Add(style);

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

            _count = footer.Q<Label>("party-count");
            _countLabel = footer.Q<Label>("party-count-label");

            _partyTab = footer.Q<Button>("party-tab-party");
            _friendsTab = footer.Q<Button>("party-tab-friends");
            _partyTab.clicked += () => SelectTab(PartyTab.Party);
            _friendsTab.clicked += () => SelectTab(PartyTab.Friends);

            if (skin != null) ApplySkin(footer);
            Button lockButton = footer.Q<Button>("party-lock");
            lockButton.clicked += () => ToggleLock(lockButton);
            ApplyLock(lockButton);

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
            if (partyTab) DrawParty(session, party);
            else DrawFriends(friends);
        }

        public void SelectTab(PartyTab tab)
        {
            _prefs.Tab = tab;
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
        }

        void ApplySkin(VisualElement footer)
        {
            if (_skin.LockClosed.Normal != null && _skin.LockOpen.Normal != null)
                footer.Q("party-lock").RemoveFromClassList("party-lock--plain");
        }

        static void SetArt(VisualElement element, Sprite sprite)
        {
            if (sprite == null) return;
            element.style.backgroundImage = new StyleBackground(sprite);
            element.style.width = sprite.rect.width;
            element.style.height = sprite.rect.height;
        }

        void ToggleLock(Button button)
        {
            _prefs.Locked = !_prefs.Locked;
            ApplyLock(button);
        }

        void ApplyLock(Button button)
        {
            bool locked = _prefs.Locked;
            button.EnableInClassList("party-lock--on", locked);
            // Sem as imagens, o botão fica com o estilo do Party.uss.
            if (_skin != null && _skin.LockClosed.Normal != null && _skin.LockOpen.Normal != null)
                button.style.backgroundImage = new StyleBackground(locked ? _skin.LockClosed.Normal : _skin.LockOpen.Normal);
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
