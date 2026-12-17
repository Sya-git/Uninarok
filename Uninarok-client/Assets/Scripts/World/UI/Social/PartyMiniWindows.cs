using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-24, FR-25, FR-26; PLAN-0031 4.9 e 5. As mini-janelas flutuantes dos membros do grupo, na HudLayer (abaixo
    // das janelas), com ui-blocks-world, escondidas fora de jogo. Uma mini-janela existe quando o jogador está em grupo, o
    // CharId está no registro (PartyMiniPrefs) e é de um membro: quem sai do grupo perde a janela, não o registro; só Remove
    // apaga o registro. Trocar de personagem recarrega o registro pelo CharId novo. A hierarquia vem de PartyMini.uxml. O
    // Refresh roda todo frame: só mexe em texto e estilo quando o valor muda. Thread principal.
    internal sealed class PartyMiniWindows
    {
        const string BlocksWorldClass = "ui-blocks-world", OfflineClass = "party-mini--offline";
        const float Width = 151f, Height = 37f, Margin = 4f;
        const int MaxSlots = 96;
        const float ClickSlop = 4f;   // FR-16: deslocamento máximo entre o aperto e a soltura para ainda ser clique

        // Uma mini-janela, com o último valor mostrado de cada campo.
        sealed class Mini
        {
            public uint CharId;
            public VisualElement Root, Fill;
            public Label Text;
            public PartyJobIcon Icon;
            public PartyMember Member;
            public Vector2 Position;
            public UiDragMover Mover;
            public Vector2 DownAt;
            public bool Down;
            public int Level = -1, Job = -1;
            public string Name;
            public bool Leader, Online, Dead, Drawn;
            public long Hp = -1, MaxHp = -1;
        }

        readonly UiRoot _root;
        readonly PartySkin _skin;
        readonly StyleSheet _style;
        readonly VisualTreeAsset _tree;
        readonly PartyMiniPrefs _prefs;
        readonly Func<bool> _inGame;
        readonly Func<Rect> _block;
        readonly Action<Vector2, PartyMember, bool> _menu;   // posição, membro, é a própria; null: sem menu
        readonly Func<bool> _locked;
        readonly Dictionary<uint, Mini> _minis = new Dictionary<uint, Mini>();
        readonly List<Mini> _list = new List<Mini>();   // a mesma coleção, sem alocar para percorrer
        readonly List<Mini> _gone = new List<Mini>();

        WorldSession _session;
        uint _own;
        bool _loaded;
        int _shownVersion = -1;
        bool _shownVisible, _hasVisible;

        public PartyMiniWindows(UiRoot root, PartySkin skin, StyleSheet style, VisualTreeAsset tree, PartyMiniPrefs prefs,
            Func<bool> inGame, Func<Rect> block, Action<Vector2, PartyMember, bool> menu = null, Func<bool> locked = null)
        {
            _menu = menu;
            _locked = locked;
            _root = root;
            _skin = skin;
            _style = style;
            _tree = tree;
            _prefs = prefs;
            _inGame = inGame;
            _block = block;
        }

        /// <summary>Quantas mini-janelas estão na tela (existentes, mesmo escondidas fora de jogo).</summary>
        public int Count => _list.Count;

        /// <summary>A raiz da mini-janela do membro <paramref name="charId"/>, ou nulo.</summary>
        public VisualElement RootOf(uint charId) => _minis.TryGetValue(charId, out Mini mini) ? mini.Root : null;

        /// <summary>
        /// FR-24: registra a mini-janela do membro, no primeiro lugar livre, e a mostra. Sem duplicar: já registrado, nada muda.
        /// Antes do primeiro <see cref="Refresh"/> (sem personagem), nada.
        /// </summary>
        public void Add(PartyMember member)
        {
            if (member == null || !_loaded || _prefs.Contains(member.CharId)) return;

            _prefs.Add(member.CharId, FreePosition());
            Reconcile(_session);
        }

        /// <summary>FR-24: apaga o registro e tira a mini-janela.</summary>
        public void Remove(uint charId)
        {
            _prefs.Remove(charId);
            if (_minis.TryGetValue(charId, out Mini mini)) Destroy(mini);
        }

        /// <summary>
        /// FR-27: volta todas as mini-janelas à posição inicial (canto superior esquerdo, abaixo dos menus), na ordem de
        /// <see cref="OwnParty.Members"/>, sem sobrepor, e grava as posições.
        /// </summary>
        public void Arrange()
        {
            if (_session == null || !_loaded) return;

            SlotArea(out float top, out float panelHeight);
            IReadOnlyList<PartyMember> members = _session.Party.Members;
            int index = 0;
            for (int i = 0; i < members.Count; i++)
            {
                if (!_minis.TryGetValue(members[i].CharId, out Mini mini)) continue;

                Vector2 slot = PartyMiniLayout.Slot(index++, top, panelHeight);
                mini.Mover.MoveTo(slot);
                mini.Position = new Vector2(mini.Root.style.left.value.value, mini.Root.style.top.value.value);
                _prefs.Add(mini.CharId, mini.Position);
            }
        }

        /// <summary>Tira todas as mini-janelas da tela, sem mexer no registro.</summary>
        public void Clear()
        {
            for (int i = _list.Count - 1; i >= 0; i--) Destroy(_list[i]);
            _loaded = false;
            _session = null;
            _shownVersion = -1;
        }

        /// <summary>Chamado no LateUpdate do PartyBinder.</summary>
        public void Refresh(WorldSession session)
        {
            if (session == null || session.CharacterId <= 0)
            {
                if (_session != null || _list.Count > 0) Clear();
                return;
            }

            uint own = (uint)session.CharacterId;
            if (session != _session || own != _own || !_loaded)
            {
                // Outro personagem (ou sessão): o registro dele, e nenhuma janela do anterior.
                for (int i = _list.Count - 1; i >= 0; i--) Destroy(_list[i]);
                _session = session;
                _own = own;
                _prefs.Load(own);
                _loaded = true;
                _shownVersion = -1;
            }

            if (session.Party.Version != _shownVersion) Reconcile(session);

            bool visible = _inGame == null || _inGame();
            if (!_hasVisible || visible != _shownVisible)
            {
                _hasVisible = true;
                _shownVisible = visible;
                for (int i = 0; i < _list.Count; i++) SetVisible(_list[i], visible);
            }

            OwnStatus status = session.Status;
            for (int i = 0; i < _list.Count; i++) Draw(_list[i], status, own);
        }

        // FR-26: as janelas são as do registro cujos CharIds são de membros do grupo agora.
        void Reconcile(WorldSession session)
        {
            if (session == null) return;

            OwnParty party = session.Party;
            _shownVersion = party.Version;

            _gone.Clear();
            for (int i = 0; i < _list.Count; i++)
            {
                Mini mini = _list[i];
                mini.Member = FindMember(party, mini.CharId);
                if (mini.Member == null || !_prefs.Contains(mini.CharId)) _gone.Add(mini);
            }
            for (int i = 0; i < _gone.Count; i++) Destroy(_gone[i]);

            if (!party.InParty) return;
            IReadOnlyList<PartyMember> members = party.Members;
            for (int i = 0; i < members.Count; i++)
            {
                PartyMember member = members[i];
                if (_minis.ContainsKey(member.CharId) || !_prefs.Contains(member.CharId)) continue;
                Create(member);
            }
        }

        static PartyMember FindMember(OwnParty party, uint charId)
        {
            IReadOnlyList<PartyMember> members = party.Members;
            for (int i = 0; i < members.Count; i++)
                if (members[i].CharId == charId) return members[i];
            return null;
        }

        void Create(PartyMember member)
        {
            VisualElement element = _tree.CloneTree().Q("party-mini");
            element.AddToClassList(BlocksWorldClass);
            if (_style != null) element.styleSheets.Add(_style);
            if (_skin != null && _skin.MiniBackground != null)
            {
                element.style.backgroundImage = new StyleBackground(_skin.MiniBackground);
                element.AddToClassList("party-mini--skinned");   // sem o background-color: a translucidez é da imagem
            }

            var mini = new Mini
            {
                CharId = member.CharId,
                Root = element,
                Fill = element.Q("party-mini-hp-fill"),
                Text = element.Q<Label>("party-mini-text"),
                Icon = new PartyJobIcon(element.Q("party-icon"), _skin),
                Member = member,
            };

            // FR-25: a chave é o CharId do membro; o registro já tem a posição (Add grava) e o mover grava ao soltar.
            string key = member.CharId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _prefs.TryLoad(key, out mini.Position);
            mini.Mover = new UiDragMover(element, key, _prefs, mini.Position);
            element.AddManipulator(mini.Mover);
            // Antes do mover (TrickleDown): o clique x arrasto e o menu veem o ponteiro primeiro.
            element.RegisterCallback<PointerDownEvent>(evt => OnPointerDown(mini, evt), TrickleDown.TrickleDown);
            element.RegisterCallback<PointerUpEvent>(evt => OnPointerUp(mini, evt), TrickleDown.TrickleDown);
            SetVisible(mini, !_hasVisible || _shownVisible);

            _root.HudLayer.Add(element);
            _minis.Add(member.CharId, mini);
            _list.Add(mini);
        }

        // FR-15, FR-28: o botão direito abre o menu, a não ser com o cadeado fechado. O esquerdo só anota onde apertou.
        void OnPointerDown(Mini mini, PointerDownEvent evt)
        {
            if (evt.button == (int)MouseButton.RightMouse)
            {
                evt.StopPropagation();
                if (_menu == null || (_locked != null && _locked()) || mini.Member == null) return;
                _menu(evt.position, mini.Member, mini.CharId == _own);
            }
            else if (evt.button == (int)MouseButton.LeftMouse)
            {
                mini.Down = true;
                mini.DownAt = evt.position;
            }
        }

        // FR-16: até 4 px do aperto é clique e usa a skill de unidade armada (cadeado aberto ou fechado); mais é arrasto.
        void OnPointerUp(Mini mini, PointerUpEvent evt)
        {
            if (evt.button != (int)MouseButton.LeftMouse || !mini.Down) return;
            mini.Down = false;

            // A posição vale a do arrasto, para a próxima mini-janela não cair em cima.
            mini.Position = new Vector2(mini.Root.style.left.value.value, mini.Root.style.top.value.value);

            PartyMember member = mini.Member;
            OwnSkillUse skill = _session?.SkillUse;
            if (member == null || skill == null || !member.Online) return;
            if (((Vector2)evt.position - mini.DownAt).magnitude > ClickSlop) return;
            if (skill.State == SkillUseState.Armed && skill.ArmedTarget == SkillTarget.Unit)
                skill.UseOnUnit(member.AccountId, evt.shiftKey);
        }

        void Destroy(Mini mini)
        {
            mini.Root.RemoveFromHierarchy();
            _minis.Remove(mini.CharId);
            _list.Remove(mini);
        }

        static void SetVisible(Mini mini, bool visible) =>
            mini.Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        // Só escreve o que mudou.
        static void Draw(Mini mini, OwnStatus status, uint own)
        {
            PartyMember member = mini.Member;
            if (member == null) return;

            bool isOwn = mini.CharId == own;
            long hp = isOwn ? status.Hp : member.Hp, maxHp = isOwn ? status.MaxHp : member.MaxHp;

            if (!mini.Drawn || mini.Level != member.Level || mini.Name != member.Name)
            {
                mini.Level = member.Level;
                mini.Name = member.Name;
                mini.Text.text = "Lv." + member.Level + " " + member.Name;
            }

            if (!mini.Drawn || mini.Online != member.Online)
                mini.Root.EnableInClassList(OfflineClass, !member.Online);

            if (!mini.Drawn || mini.Job != member.Job || mini.Leader != member.Leader || mini.Dead != member.Dead ||
                mini.Online != member.Online)
            {
                mini.Job = member.Job;
                mini.Leader = member.Leader;
                mini.Dead = member.Dead;
                mini.Online = member.Online;
                mini.Icon.Set(member.Job, member.Leader, member.Online, member.Dead);
            }

            if (!mini.Drawn || mini.Hp != hp || mini.MaxHp != maxHp)
            {
                mini.Hp = hp;
                mini.MaxHp = maxHp;
                mini.Fill.parent.style.display = maxHp > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (maxHp > 0) mini.Fill.style.width = Length.Percent(100f * Mathf.Clamp01((float)((double)hp / maxHp)));
            }

            mini.Drawn = true;
        }

        // O primeiro lugar da grade (PartyMiniLayout.Slot) que não cruza outra mini-janela.
        Vector2 FreePosition()
        {
            SlotArea(out float top, out float panelHeight);

            for (int i = 0; i < MaxSlots; i++)
            {
                Vector2 slot = PartyMiniLayout.Slot(i, top, panelHeight);
                if (!Overlaps(slot)) return slot;
            }
            return PartyMiniLayout.Slot(_list.Count, top, panelHeight);
        }

        // A base do bloco de menus quando ele está sobre a coluna (senão 0) e a altura do painel.
        void SlotArea(out float top, out float panelHeight)
        {
            Rect block = _block != null ? _block() : default;
            top = block.width > 0f && block.xMin < Margin + Width && block.xMax > Margin ? block.yMax : 0f;
            VisualElement hud = _root.HudLayer;
            panelHeight = hud.layout.height > 0f ? hud.layout.height : Screen.height;
        }

        bool Overlaps(Vector2 slot)
        {
            for (int i = 0; i < _list.Count; i++)
            {
                Vector2 other = _list[i].Position;
                if (slot.x < other.x + Width && other.x < slot.x + Width && slot.y < other.y + Height && other.y < slot.y + Height)
                    return true;
            }
            return false;
        }
    }
}
