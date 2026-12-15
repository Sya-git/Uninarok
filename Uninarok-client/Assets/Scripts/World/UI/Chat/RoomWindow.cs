using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-26, FR-27; PLAN-0022 4.2 e 4.7. A janela da sala em que se está: título, ocupação, membros com o dono em
    // destaque, mensagens e campo; o dono altera a sala pelo botão e, com o botão direito num membro, passa a liderança ou
    // expulsa. Abre e fecha conforme OwnChatRooms.Current. O X e o Esc pedem a saída (FR-28); o servidor ignora o pedido de
    // quem está morto, em troca ou vendendo, então a janela volta enquanto a sala não acaba: sem ela o personagem ficaria
    // travado sem saber por quê. O gerente não remove janelas: um binder novo sobre o mesmo UiRoot reaproveita a que já
    // está registrada. Thread principal.
    internal sealed class RoomWindow : IDisposable
    {
        const string Id = "chat.room";
        const string MemberClass = "chat-room__member";
        static readonly Vector2 DefaultPosition = new Vector2(440f, 140f);

        readonly UiRoot _root;
        readonly Func<OwnChatRooms> _rooms;
        readonly Action<string, string> _send;
        readonly UiWindow _window;
        readonly Label _title, _occupancy;
        readonly Button _edit;
        readonly ScrollView _members;
        readonly ChatHistoryView _history;
        readonly TextField _field;
        // A sala desenhada e a versão do estado dela.
        RoomSession _shown;
        int _version;

        // rooms: as salas da sessão atual, ou null sem sessão; send e sent: como nas conversas 1:1; edit: abre o formulário.
        public RoomWindow(UiRoot root, StyleSheet styles, Func<OwnChatRooms> rooms, Action<string, string> send,
            Func<IReadOnlyList<string>> sent, Action edit)
        {
            _root = root;
            _rooms = rooms;
            _send = send;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, string.Empty, root.Skin);
            _window.AddToClassList("chat-room");
            if (styles != null) _window.styleSheets.Add(styles);
            // O campo do dono anterior chama o binder dele: é refeito.
            _window.Content.Clear();

            // Título e nomes vêm de fora: não viram marcação.
            _title = _window.Q<Label>("window-title");
            _title.enableRichText = false;

            var header = new VisualElement();
            header.AddToClassList("chat-room__header");
            _window.Content.Add(header);

            _occupancy = new Label { name = "room-occupancy" };
            _occupancy.AddToClassList("chat-room__occupancy");
            header.Add(_occupancy);

            _edit = new Button(edit) { name = "room-edit", text = "Editar", focusable = false };
            UiSkin.ApplyButton(_edit, null);
            _edit.AddToClassList("chat-room__edit");
            header.Add(_edit);

            _members = new ScrollView(ScrollViewMode.Vertical) { name = "room-members", focusable = false };
            _members.contentContainer.focusable = false;
            _members.AddToClassList("chat-room__members");
            _window.Content.Add(_members);

            _history = new ChatHistoryView();
            _history.Scroll.AddToClassList("chat-room__history");
            _window.Content.Add(_history.Scroll);

            _field = ChatWindowView.CreateField(ChatWindowView.MessageMaxLength);
            _field.AddToClassList(UiWorldBinder.AuxChatFieldClass);
            _field.AddToClassList("chat-room__field");
            _field.AddManipulator(new ChatFieldKeys(history: sent));
            _window.Content.Add(_field);

            if (registered == null) root.Windows.Add(_window, DefaultPosition);
            _history.Hook();
            root.Windows.Closed += OnClosed;
        }

        /// <summary>Uma vez por quadro: abre na entrada, fecha na saída e redesenha quando o estado muda.</summary>
        public void Sync()
        {
            OwnChatRooms rooms = _rooms();
            RoomSession room = rooms?.Current;
            if (room != _shown)
            {
                _shown = room;
                _history.Clear();
                _field.value = string.Empty;
                if (room == null)
                {
                    _root.Windows.Close(_window);
                    return;
                }

                _root.Windows.Open(_window);
            }
            else if (room == null) return;
            else
            {
                // Fechada pelo jogador e a sala continua: o pedido de saída ainda não foi (ou não será) atendido.
                if (!_window.IsOpen) _root.Windows.Open(_window);
                if (_version == rooms.Version) return;
            }

            _version = rooms.Version;
            Draw(room);
        }

        /// <summary>Uma fala ou um aviso da sala.</summary>
        public void Add(ChatLine line)
        {
            // A linha pode vir no mesmo quadro da entrada, antes do Update.
            Sync();
            if (_shown != null) _history.Add(line, Math.Min(_history.Count + 1, ChatLog.MaxLines));
        }

        /// <summary>O Enter: falso quando <paramref name="focused"/> não é o campo da sala.</summary>
        public bool TrySubmit(VisualElement focused)
        {
            if (focused != _field) return false;

            string text = _field.value;
            // FR-2: com o campo vazio, sai dele.
            if (text.Length == 0) _field.Blur();
            else
            {
                _field.value = string.Empty;
                _send(text, null);
            }

            return true;
        }

        // A janela fica na camada, fechada: é por lá que o próximo dono a encontra.
        public void Dispose()
        {
            // Antes de fechar: o fim do binder não é uma saída da sala.
            _root.Windows.Closed -= OnClosed;
            _field.Blur();
            _root.Windows.Close(_window);
        }

        void Draw(RoomSession room)
        {
            _title.text = room.Info.Title;
            _occupancy.text = $"{room.Info.Users}/{room.Info.Limit}";
            _edit.style.display = room.IsOwner ? DisplayStyle.Flex : DisplayStyle.None;
            _members.Clear();
            foreach (var (name, owner) in room.Members)
            {
                var member = new Label(name) { enableRichText = false };
                member.AddToClassList(MemberClass);
                if (owner) member.AddToClassList(MemberClass + "--owner");
                // Sendo o dono, os outros membros são exatamente os que não estão em destaque.
                else if (room.IsOwner) AddOwnerMenu(member, name);
                _members.Add(member);
            }
        }

        void AddOwnerMenu(Label member, string name) => member.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button != (int)MouseButton.RightMouse) return;

            evt.StopPropagation();
            UiContextMenu.Show(evt.position, new[]
            {
                new UiMenuItem("Passar liderança", () => _rooms()?.PassOwner(name)),
                new UiMenuItem("Expulsar", () => _rooms()?.Kick(name)),
            });
        });

        // Uma janela escondida não perde o foco sozinha: as teclas iriam para um campo que não se vê.
        void OnClosed(UiWindow window)
        {
            if (window != _window) return;

            _field.Blur();
            // Sem sala (o fechamento veio do Sync) nada é enviado.
            _rooms()?.Leave();
        }
    }
}
