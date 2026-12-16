using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-1, FR-4, FR-8, FR-11, FR-14 a FR-17; PLAN-0031 4.5 e 4.6. A janela de grupo e amigos na tela: título,
    // regras, linhas, abas, cadeado, redimensionamento, o duplo clique e o menu das linhas e a skill armada usada num membro. Só lê
    // o estado; redesenha quando a Version muda, e textos só são montados quando mudam. A hierarquia vem de PartyWindow.uxml
    // e PartyRow.uxml. Thread principal.
    internal sealed class PartyView
    {
        public const string WindowId = "party";

        const int ColumnStep = 20, RowHeight = 30;      // RowHeight: o mesmo de Party.uss
        const int MinColumns = 14, MaxColumns = 20, DefaultColumns = 14;
        const int MinRows = 3, MaxRows = 10, DefaultRows = 5;
        const string LeaderClass = "party-row__mark--leader", OnlineClass = "party-row__mark--online",
            OfflineClass = "party-row__mark--offline", PlainMarkClass = "party-row__mark--plain";

        // Uma linha, reaproveitada por posição.
        sealed class Row
        {
            public VisualElement Root, Mark, Hp, Fill;
            public Label Name, Map, HpText;
            public int ShownHp = -1, ShownMaxHp = -1;
            public bool Online;
            public PartyMember Member;   // nulo: linha de amigo
            public Friend Friend;        // nulo: linha de grupo
            public int SkillClicks;  // cliques da sequência atual gastos com skill armada
        }

        readonly PartyPrefs _prefs;
        readonly PartySkin _skin;
        readonly VisualTreeAsset _rowTree;
        readonly Action<string> _openWhisper;
        readonly VisualElement _body, _rules, _actions;
        readonly ScrollView _list;
        readonly Button _partyTab, _friendsTab;
        readonly Button _create, _invite, _options, _leave;
        readonly Label _title, _rulesExp, _rulesPickup, _rulesShare;
        readonly List<Row> _rows = new List<Row>();

        Action<Vector2, PartyMember> _memberMenu;
        Action<Vector2, Friend> _friendMenu;

        Vector2Int _size;   // x: colunas; y: linhas
        WorldSession _shownSession;
        int _shownPartyVersion = -1, _shownFriendsVersion = -1;
        PartyTab? _shownTab;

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

            _title = Window.Q<Label>("window-title");
            _title.enableRichText = false;   // o nome do grupo vem do servidor

            _rules = _body.Q("party-rules");
            _rulesExp = _body.Q<Label>("party-rules-exp");
            _rulesPickup = _body.Q<Label>("party-rules-pickup");
            _rulesShare = _body.Q<Label>("party-rules-share");
            _list = _body.Q<ScrollView>("party-list");
            _actions = _body.Q("party-actions");
            _create = _actions.Q<Button>("party-create");
            _invite = _actions.Q<Button>("party-invite");
            _options = _actions.Q<Button>("party-options");
            _leave = _actions.Q<Button>("party-leave");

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

        /// <summary>A aba lembrada, que é a mostrada.</summary>
        public PartyTab Tab => _prefs.Tab;

        /// <summary>FR-17: a marca mostra <paramref name="on"/> e avisa <paramref name="changed"/> quando o jogador a muda.</summary>
        public void BindWhisperMark(bool on, Action<bool> changed)
        {
            Toggle mark = Window.Q<Toggle>("party-whisper");
            mark.SetValueWithoutNotify(on);
            mark.RegisterValueChangedCallback(evt => changed(evt.newValue));
        }

        /// <summary>FR-2, FR-3, FR-7: os botões Criar, Convidar e Opções abrem os formulários.</summary>
        public void BindForms(PartyForms forms)
        {
            _create.clicked += forms.OpenCreate;
            _invite.clicked += forms.AskInvite;
            _options.clicked += forms.OpenOptions;
        }

        /// <summary>FR-6: o botão Sair pede a confirmação.</summary>
        public void BindLeave(Action leave) => _leave.clicked += leave;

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
            if (session == _shownSession && tab == _shownTab && party.Version == _shownPartyVersion &&
                friends.Version == _shownFriendsVersion) return;

            _shownSession = session;
            _shownTab = tab;
            _shownPartyVersion = party.Version;
            _shownFriendsVersion = friends.Version;

            bool partyTab = tab == PartyTab.Party;
            ApplyTabs(partyTab);
            Show(_rules, partyTab && party.InParty);
            Show(_actions, partyTab);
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
            _title.text = party.InParty ? $"Party({party.Name})" : "Party";
            _rulesExp.text = party.Exp == PartyExp.Even ? "EXP: Igual" : "EXP: Cada um";
            _rulesPickup.text = party.ItemPickupShared ? "Coleta: Grupo" : "Coleta: Cada um";
            _rulesShare.text = party.ItemShareShared ? "Divisão: Compartilhada" : "Divisão: Individual";

            // FR-6: sem permissão, o botão fica escondido; as regras continuam visíveis a todos.
            bool leader = party.InParty && party.IsLeader;
            Show(_create, !party.InParty);
            Show(_invite, leader);
            Show(_options, leader);
            Show(_leave, party.InParty);

            int own = session.CharacterId;
            int count = party.Members.Count;
            for (int i = 0; i < count; i++)
            {
                PartyMember member = party.Members[i];
                Row row = RowAt(i);
                row.Root.RemoveFromClassList("party-row--friend");
                row.Root.RemoveFromClassList("party-row--online");
                row.Root.EnableInClassList("party-row--offline", !member.Online);
                row.Online = member.Online;
                row.Member = member;
                row.Friend = null;
                row.Name.text = member.Name;
                row.Map.text = member.Map;
                SetMark(row.Mark, member.Leader ? LeaderClass : null, _skin != null ? _skin.LeaderMark : null);
                SetHp(row, member.CharId != (uint)own && member.MaxHp > 0, member.Hp, member.MaxHp);
            }

            HideFrom(count);
        }

        void DrawFriends(OwnFriends friends)
        {
            int count = friends.List.Count;
            _title.text = $"Friend({count}/{OwnFriends.Max})";
            for (int i = 0; i < count; i++)
            {
                Friend friend = friends.List[i];
                Row row = RowAt(i);
                row.Root.AddToClassList("party-row--friend");
                row.Root.RemoveFromClassList("party-row--offline");
                row.Root.EnableInClassList("party-row--online", friend.Online);
                row.Online = friend.Online;
                row.Member = null;
                row.Friend = friend;
                row.Name.text = friend.Name;
                SetMark(row.Mark, friend.Online ? OnlineClass : OfflineClass,
                    _skin == null ? null : friend.Online ? _skin.OnlineMark : _skin.OfflineMark);
                // Na linha de amigo o Party.uss esconde o HP; o estilo posto pela aba de grupo sai.
                row.Hp.style.display = StyleKeyword.Null;
            }

            HideFrom(count);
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
                    Mark = element.Q("party-row-mark"),
                    Name = element.Q<Label>("party-row-name"),
                    Map = element.Q<Label>("party-row-map"),
                    Hp = element.Q("party-row-hp"),
                    Fill = element.Q("party-row-hp-fill"),
                    HpText = element.Q<Label>("party-row-hp-text"),
                };
                element.RegisterCallback<ClickEvent>(evt => OnRowClick(row, evt));
                element.RegisterCallback<PointerDownEvent>(evt => OnRowPointerDown(row, evt));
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

        static void SetHp(Row row, bool shown, int hp, int maxHp)
        {
            Show(row.Hp, shown);
            if (!shown || (hp == row.ShownHp && maxHp == row.ShownMaxHp)) return;

            row.ShownHp = hp;
            row.ShownMaxHp = maxHp;
            row.Fill.style.width = Length.Percent(100f * Mathf.Clamp01((float)hp / maxHp));
            row.HpText.text = $"{hp}/{maxHp}";
        }

        // state nulo: linha sem marca. Sem a imagem, vale a cor do Party.uss.
        static void SetMark(VisualElement mark, string state, Sprite sprite)
        {
            mark.EnableInClassList(LeaderClass, state == LeaderClass);
            mark.EnableInClassList(OnlineClass, state == OnlineClass);
            mark.EnableInClassList(OfflineClass, state == OfflineClass);
            bool image = state != null && sprite != null;
            mark.EnableInClassList(PlainMarkClass, state != null && !image);
            mark.style.backgroundImage = image ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.Null);
        }

        // ---- abas, cadeado e tamanho ----

        void ApplyTabs(bool partyTab)
        {
            _partyTab.EnableInClassList("party-tab--selected", partyTab);
            _friendsTab.EnableInClassList("party-tab--selected", !partyTab);
            if (_skin == null) return;

            SetImage(_partyTab, partyTab ? _skin.PartyTabOn : _skin.PartyTabOff);
            SetImage(_friendsTab, partyTab ? _skin.FriendTabOff : _skin.FriendTabOn);
        }

        void ApplySkin(VisualElement footer)
        {
            if (_skin.PartyTabOff != null && _skin.PartyTabOn != null) _partyTab.RemoveFromClassList("party-tab--plain");
            if (_skin.FriendTabOff != null && _skin.FriendTabOn != null) _friendsTab.RemoveFromClassList("party-tab--plain");
            if (_skin.LockClosed != null && _skin.LockOpen != null)
                footer.Q("party-lock").RemoveFromClassList("party-lock--plain");

            SkinAction("party-create", _skin.CreateNormal, _skin.CreateOver, _skin.CreatePressed);
            SkinAction("party-invite", _skin.InviteNormal, _skin.InviteOver, _skin.InvitePressed);
            SkinAction("party-options", _skin.OptionsNormal, _skin.OptionsOver, _skin.OptionsPressed);
            SkinAction("party-leave", _skin.LeaveNormal, _skin.LeaveOver, _skin.LeavePressed);
        }

        void SkinAction(string name, Sprite normal, Sprite over, Sprite pressed) =>
            UiSkin.ApplyStates(_actions.Q(name), "ui-button--skinned", normal, over, pressed);

        void ToggleLock(Button button)
        {
            _prefs.Locked = !_prefs.Locked;
            ApplyLock(button);
        }

        void ApplyLock(Button button)
        {
            bool locked = _prefs.Locked;
            button.EnableInClassList("party-lock--on", locked);
            if (_skin != null && _skin.LockClosed != null && _skin.LockOpen != null)
                SetImage(button, locked ? _skin.LockClosed : _skin.LockOpen);
        }

        // Sem a imagem, o elemento fica com o estilo do Party.uss.
        static void SetImage(VisualElement element, Sprite sprite)
        {
            if (sprite != null && !element.ClassListContains("party-tab--plain")) element.style.backgroundImage = new StyleBackground(sprite);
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
