using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.UI;
using Uninarok.World.Chat;
using Uninarok.World.View;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-24, FR-25; PLAN-0022 4.7. As placas das salas sobre os donos, na UiRoot.WorldLayer: uma por
    // OwnChatRooms.Plates e a da própria sala. O texto só é refeito quando as salas mudam (Version); a posição vai em
    // translate, sem alocar por frame, depois de a câmera e as unidades andarem. O motivo da recusa é do OwnChatRooms.
    // Thread principal.
    [DefaultExecutionOrder(960)]
    internal sealed class RoomPlatesView : MonoBehaviour
    {
        const byte Private = 0, PkZone = 3;
        /// <summary>Largura da âncora, que centra a placa: metade dela fica de cada lado da unidade.</summary>
        const float AnchorWidth = 220f;
        /// <summary>Quanto a placa fica acima do topo da cabeça, em pixels de painel.</summary>
        const float Gap = 4f;

        sealed class Plate
        {
            public VisualElement Anchor, Lock;
            public Button Button;
            public Label Title, Occupancy;
            public RoomInfo Info;
            public Vector2 Position;
        }

        // Cresce até o maior número de salas visto; só as primeiras _used estão em uso.
        readonly List<Plate> _plates = new List<Plate>();
        int _used;
        VisualElement _layer;
        UiRoot _root;
        UnitHead _head;
        Func<Camera> _camera;
        Func<OwnChatRooms> _rooms;
        OwnChatRooms _drawn;
        int _version;

        /// <summary>Chamado uma vez, logo depois do AddComponent. rooms: as salas da sessão atual, ou null sem sessão.</summary>
        public void Init(UiRoot root, StyleSheet styles, UnitHead head, Func<Camera> camera, Func<OwnChatRooms> rooms)
        {
            _root = root;
            _head = head;
            _camera = camera;
            _rooms = rooms;
            _layer = new VisualElement { name = "chat-room-plates", pickingMode = PickingMode.Ignore };
            _layer.AddToClassList("chat-room-plates");
            if (styles != null) _layer.styleSheets.Add(styles);
            root.WorldLayer.Add(_layer);
        }

        void LateUpdate()
        {
            IPanel panel = _layer?.panel;
            if (panel == null) return;

            OwnChatRooms rooms = _rooms();
            if (rooms != _drawn || (rooms != null && rooms.Version != _version)) Redraw(rooms);

            Camera camera = _camera();
            for (int i = 0; i < _used; i++) Place(_plates[i], camera, panel);
        }

        void Redraw(OwnChatRooms rooms)
        {
            _drawn = rooms;
            _version = rooms?.Version ?? 0;
            int before = _used;
            _used = 0;
            if (rooms != null)
            {
                RoomInfo own = rooms.Current?.Info;
                foreach (var pair in rooms.Plates)
                {
                    if (pair.Value == own) own = null;
                    Draw(pair.Value);
                }

                // A sala recém-criada não está nas placas: o servidor não manda o 0x00D7 a quem a cria.
                if (own != null) Draw(own);
            }

            for (int i = _used; i < before; i++)
            {
                _plates[i].Info = null;
                _plates[i].Button.style.display = DisplayStyle.None;
            }
        }

        void Draw(RoomInfo info)
        {
            if (_used == _plates.Count) _plates.Add(Build(_used));
            Plate plate = _plates[_used++];
            // A vaga que muda de sala não aparece na posição da anterior.
            if (plate.Info != info) plate.Button.style.display = DisplayStyle.None;
            plate.Info = info;
            plate.Title.text = info.Title;
            plate.Occupancy.text = $"{info.Users}/{info.Limit}";
            plate.Lock.style.display = info.Type == Private ? DisplayStyle.Flex : DisplayStyle.None;
        }

        Plate Build(int slot)
        {
            var plate = new Plate
            {
                Anchor = new VisualElement { pickingMode = PickingMode.Ignore },
                Button = new Button(() => Click(slot)) { focusable = false },
                Lock = Part(new VisualElement(), "chat-room-plate__lock"),
                // O título é de jogador: sem marcação.
                Title = Part(new Label { enableRichText = false }, "chat-room-plate__title"),
                Occupancy = Part(new Label(), "chat-room-plate__occupancy"),
            };
            plate.Anchor.AddToClassList("chat-room-plates__anchor");
            plate.Anchor.style.width = AnchorWidth;
            plate.Button.AddToClassList("chat-room-plate");
            plate.Button.AddToClassList("ui-blocks-world");
            plate.Button.style.display = DisplayStyle.None;
            // A alça do cadeado, sobre o corpo dele.
            plate.Lock.Add(Part(new VisualElement(), "chat-room-plate__shackle"));
            plate.Button.Add(plate.Lock);
            plate.Button.Add(plate.Title);
            plate.Button.Add(plate.Occupancy);
            plate.Anchor.Add(plate.Button);
            _layer.Add(plate.Anchor);
            return plate;
        }

        static T Part<T>(T element, string className) where T : VisualElement
        {
            element.pickingMode = PickingMode.Ignore;
            element.AddToClassList(className);
            return element;
        }

        // FR-25: a sala privada pede a senha antes. Já numa sala, não há o que pedir.
        void Click(int slot)
        {
            RoomInfo info = _plates[slot].Info;
            OwnChatRooms rooms = _rooms();
            if (rooms == null || info == null || info.Type == PkZone || rooms.Current != null) return;

            // Lido agora: com a caixa aberta, a vaga pode passar a outra sala.
            uint chatId = info.ChatId;
            if (info.Type != Private) rooms.Join(chatId, string.Empty);
            else _root.Dialogs.Input("Senha da sala", true, ROOM_CREATE.PasswordBytes,
                password => _rooms()?.Join(chatId, password));
        }

        // Sem o dono à vista a placa fica escondida.
        void Place(Plate plate, Camera camera, IPanel panel)
        {
            Vector3 screen = default;
            bool seen = camera != null && _head(plate.Info.OwnerId, camera, out Vector3 head) &&
                        (screen = camera.WorldToScreenPoint(head)).z > camera.nearClipPlane;
            if (!seen)
            {
                plate.Button.style.display = DisplayStyle.None;
                return;
            }

            Vector2 at = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var position = new Vector2(Mathf.Round(at.x - AnchorWidth * 0.5f), Mathf.Round(at.y - Gap));
            if (position != plate.Position)
            {
                plate.Position = position;
                plate.Anchor.style.translate = new Translate(position.x, position.y);
            }

            plate.Button.style.display = DisplayStyle.Flex;
        }

        void OnDestroy() => _layer?.RemoveFromHierarchy();
    }
}
