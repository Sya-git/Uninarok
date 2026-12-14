using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-23, FR-27; PLAN-0022 4.3 e 4.7. O formulário da sala de chat: criação (Alt+C e /chat) e alteração pelo
    // dono (botão da janela da sala), com título, limite, pública ou privada e senha. A recusa do servidor vira linha no chat
    // (OwnChatRooms e OwnChat). O gerente não remove janelas: um binder novo sobre o mesmo UiRoot reaproveita a que já está
    // registrada. Thread principal.
    internal sealed class RoomCreateWindow : IDisposable
    {
        const string Id = "chat.room.create";
        const string CreateTitle = "Criar sala de chat", ChangeTitle = "Alterar sala de chat";
        const int PasswordMaxLength = ROOM_CREATE.PasswordBytes;
        const int MinLimit = 2, MaxLimit = 20;
        static readonly Vector2 DefaultPosition = new Vector2(360f, 140f);

        readonly UiRoot _root;
        readonly Func<OwnChatRooms> _rooms;
        readonly UiWindow _window;
        readonly TextField _title, _limit, _password;
        readonly Button _type, _create;
        bool _private;
        // A sala que o formulário altera; null na criação.
        RoomSession _editing;

        // rooms: as salas da sessão atual, ou null sem sessão.
        public RoomCreateWindow(UiRoot root, StyleSheet styles, ChatSkin skin, Func<OwnChatRooms> rooms)
        {
            _root = root;
            _rooms = rooms;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, CreateTitle, root.Skin);
            _window.AddToClassList("chat-room-create");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os controles do dono anterior chamam o binder dele: são refeitos.
            _window.Content.Clear();
            _window.Footer.Q("room-create")?.RemoveFromHierarchy();

            var form = new VisualElement { name = "room-create-form" };
            form.AddToClassList("chat-room-create__form");
            // O desenho do cliente original já traz os rótulos; sem ele, valem os do Chat.uss.
            if (skin != null && skin.RoomCreateBackground != null)
            {
                form.AddToClassList("chat-room-create__form--skinned");
                form.style.backgroundImage = new StyleBackground(skin.RoomCreateBackground);
            }

            _title = Field("room-title", ROOM_CREATE.MaxTitle);
            _limit = Field("room-limit", 2);
            _type = new Button(() => SetPrivate(!_private)) { name = "room-type", focusable = false };
            _type.AddToClassList("chat-room-create__type");
            UiSkin.ApplyButton(_type, null);
            _password = Field("room-password", PasswordMaxLength);
            _password.isPasswordField = true;

            form.Add(Row("title", "Título", _title));
            form.Add(Row("limit", "Limite", _limit));
            form.Add(Row("type", "Tipo", _type));
            form.Add(Row("password", "Senha", _password));
            _window.Content.Add(form);

            _create = new Button(Submit) { name = "room-create", focusable = false };
            UiSkin.ApplyButton(_create, null);
            _window.Footer.Add(_create);

            // O Tab anda pelos campos; o da senha só existe na sala privada.
            _title.AddManipulator(new ChatFieldKeys(tab: () => _limit.Focus()));
            _limit.AddManipulator(new ChatFieldKeys(tab: () => (_private ? _password : _title).Focus()));
            _password.AddManipulator(new ChatFieldKeys(tab: () => _title.Focus()));
            _title.RegisterValueChangedCallback(_ => Refresh());
            _limit.RegisterValueChangedCallback(_ => KeepDigits());

            Clear();
            if (registered == null) root.Windows.Add(_window, DefaultPosition);
            root.Windows.Closed += OnClosed;
        }

        /// <summary>Abre o formulário em branco, ou o traz à frente. Dentro de uma sala não abre.</summary>
        public void Open()
        {
            OwnChatRooms rooms = _rooms();
            if (rooms == null || rooms.Current != null) return;

            if (!_window.IsOpen || _editing != null) Clear();
            Show();
        }

        /// <summary>O formulário com os dados da sala atual; só o dono. A senha não vem do servidor e começa vazia.</summary>
        public void Edit()
        {
            RoomSession room = _rooms()?.Current;
            if (room == null || !room.IsOwner) return;

            if (!_window.IsOpen || _editing != room)
            {
                Clear();
                SetMode(room);
                _title.SetValueWithoutNotify(room.Info.Title);
                _limit.SetValueWithoutNotify(room.Info.Limit.ToString());
                SetPrivate(room.Info.Type == 0);
                Refresh();
            }

            Show();
        }

        /// <summary>Uma vez por quadro: a alteração fecha quando se sai da sala ou se deixa de ser o dono.</summary>
        public void Sync()
        {
            if (_editing == null || !_window.IsOpen) return;

            RoomSession room = _rooms()?.Current;
            if (room != _editing || !room.IsOwner) Close();
        }

        public void Toggle()
        {
            if (_window.IsOpen) Close();
            else Open();
        }

        public void Close() => _root.Windows.Close(_window);

        /// <summary>O Enter: falso quando <paramref name="focused"/> não é um campo do formulário.</summary>
        public bool TrySubmit(VisualElement focused)
        {
            if (focused != _title && focused != _limit && focused != _password) return false;
            Submit();
            return true;
        }

        // A janela fica na camada, fechada: é por lá que o próximo dono a encontra.
        public void Dispose()
        {
            Close();
            _root.Windows.Closed -= OnClosed;
        }

        // Fora dos limites o botão fica desligado e o Enter não faz nada; um pedido que não sai mantém o formulário.
        void Submit()
        {
            if (!Valid(out int limit)) return;
            OwnChatRooms rooms = _rooms();
            if (rooms == null) return;

            string password = _private ? _password.value : string.Empty;
            bool sent = _editing == null
                ? rooms.Create(_title.value, limit, !_private, password)
                : rooms.Change(_title.value, limit, !_private, password);
            if (sent) Close();
        }

        void Show()
        {
            _root.Windows.Open(_window);
            _title.Focus();
        }

        void SetMode(RoomSession editing)
        {
            _editing = editing;
            _window.Q<Label>("window-title").text = editing == null ? CreateTitle : ChangeTitle;
            _create.text = editing == null ? "Criar" : "Alterar";
        }

        bool Valid(out int limit) =>
            int.TryParse(_limit.value, out limit) && limit >= MinLimit && limit <= MaxLimit &&
            !string.IsNullOrWhiteSpace(_title.value);

        void Refresh() => _create.SetEnabled(Valid(out _));

        void KeepDigits()
        {
            _limit.SetValueWithoutNotify(string.Concat(Array.FindAll(_limit.value.ToCharArray(), c => c >= '0' && c <= '9')));
            Refresh();
        }

        void SetPrivate(bool isPrivate)
        {
            _private = isPrivate;
            _type.text = isPrivate ? "Privada" : "Pública";
            _password.SetEnabled(isPrivate);
        }

        void Clear()
        {
            SetMode(null);
            _title.SetValueWithoutNotify(string.Empty);
            _limit.SetValueWithoutNotify(MaxLimit.ToString());
            _password.SetValueWithoutNotify(string.Empty);
            SetPrivate(false);
            Refresh();
        }

        // Uma janela escondida não perde o foco sozinha; a senha não fica guardada no campo.
        void OnClosed(UiWindow window)
        {
            if (window != _window) return;
            _title.Blur();
            _limit.Blur();
            _password.Blur();
            _password.SetValueWithoutNotify(string.Empty);
        }

        static TextField Field(string name, int maxLength)
        {
            TextField field = ChatWindowView.CreateField(maxLength);
            field.name = name;
            field.AddToClassList(UiWorldBinder.AuxChatFieldClass);
            return field;
        }

        static VisualElement Row(string key, string label, VisualElement control)
        {
            var row = new VisualElement();
            row.AddToClassList("chat-room-create__row");
            row.AddToClassList("chat-room-create__row--" + key);
            var text = new Label(label);
            text.AddToClassList("chat-room-create__label");
            row.Add(text);
            row.Add(control);
            return row;
        }
    }
}
