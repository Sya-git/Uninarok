using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// <c>/uisample</c> (SPEC-0018 FR-8, plano 4.7): duas janelas de exemplo para conferir no jogo a skin, o arrasto das
    /// janelas e dos ícones, o fechar e a posição lembrada. Só dev (guarda no assembly).
    /// </summary>
    internal sealed class UiSampleDevTools
    {
        internal const string IconsId = "dev.uisample.icons";
        internal const string SlotsId = "dev.uisample.slots";

        const float BodyWidth = 200f;

        UiRoot _root;
        UiWindow _icons;
        UiWindow _slots;

        /// <summary>Adiciona <c>/uisample</c> à linha de comando de um mundo.</summary>
        internal static void Register(DevCommandLine line) => line.Add("/uisample", new UiSampleDevTools().Toggle);

        /// <summary>Com as duas abertas, fecha as duas; senão, abre as duas. Devolve a mensagem a mostrar.</summary>
        internal string Toggle()
        {
            // Procurado só aqui: no registro o UiRoot pode ainda não ter acordado.
            if (_root == null)
            {
                _root = Object.FindAnyObjectByType<UiRoot>();
                if (_root == null) return "no UI Root in the scene";
                Build();
            }

            if (_icons.IsOpen && _slots.IsOpen)
            {
                _root.Windows.Close(_icons);
                _root.Windows.Close(_slots);
                return "uisample closed";
            }

            _root.Windows.Open(_icons);
            _root.Windows.Open(_slots);
            return "uisample open";
        }

        void Build()
        {
            UiSkin skin = _root.Skin;
            _icons = new UiWindow(IconsId, "Exemplo: ícones", skin) { ShowMinimize = true };
            _slots = new UiWindow(SlotsId, "Exemplo: slots", skin);

            Label status = Text("Solte um ícone aqui.");
            status.name = "uisample-status";

            BuildIcons(skin, status);
            BuildSlots(skin, status);

            _root.Windows.Add(_icons, new Vector2(80f, 80f));
            _root.Windows.Add(_slots, new Vector2(320f, 80f));
        }

        // Origens do arrasto (peças da skin) e uma lista com rolagem, para conferir que a roda e o clique não passam.
        void BuildIcons(UiSkin skin, Label status)
        {
            _icons.MinimizeClicked += () => Report(status, "Minimizar clicado (a base não minimiza).");

            VisualElement row = Row();
            row.Add(Source(skin, status, "A", skin != null ? skin.CloseNormal : null));
            row.Add(Source(skin, status, "B", skin != null ? skin.MinimizeNormal : null));
            Body(_icons).Add(row);
            Body(_icons).Add(Text("Arraste um ícone para a outra janela."));

            var scroll = new ScrollView { name = "uisample-scroll" };
            scroll.style.height = 60f;
            scroll.style.marginTop = 6f;
            for (int i = 1; i <= 15; i++) scroll.Add(Text("Linha " + i));
            Body(_icons).Add(scroll);
        }

        // Um slot que aceita (borda verde) e um que recusa (borda vermelha), o resultado e o botão da skin.
        void BuildSlots(UiSkin skin, Label status)
        {
            VisualElement accepting = Slot(skin, "uisample-accept", new Color(0f, 0.6f, 0f));
            accepting.userData = new Target(true, icon =>
            {
                accepting.Clear();
                accepting.Add(Icon(icon.Sprite, icon.Name));
                Report(status, "Recebido: " + icon.Name);
            });

            VisualElement refusing = Slot(skin, "uisample-refuse", new Color(0.8f, 0f, 0f));
            refusing.userData = new Target(false, icon => Report(status, "Recusado: " + icon.Name));

            VisualElement row = Row();
            row.Add(Captioned(accepting, "Aceita"));
            row.Add(Captioned(refusing, "Recusa"));
            Body(_slots).Add(row);
            Body(_slots).Add(status);

            // Com a skin, o texto vem na imagem (btn_close): por isso o botão fecha a janela.
            var close = new Button(() => _root.Windows.Close(_slots))
            {
                name = "uisample-close", text = "Fechar", focusable = false
            };
            UiSkin.ApplyButton(close, skin);
            close.style.alignSelf = Align.FlexEnd;
            close.style.marginTop = 30f;
            Body(_slots).Add(close);
        }

        VisualElement Source(UiSkin skin, Label status, string name, Sprite sprite)
        {
            VisualElement slot = Slot(skin, "uisample-source-" + name, null);
            slot.Add(Icon(sprite, name));
            var payload = new SampleIcon(name, sprite);
            _root.Drag.MakeDraggable(slot, () => (sprite, payload),
                _ => Report(status, "Solto fora da interface: " + name));
            return Captioned(slot, name);
        }

        static void Report(Label status, string message)
        {
            status.text = message;
            Debug.Log("[uisample] " + message);
        }

        static VisualElement Body(UiWindow window)
        {
            VisualElement content = window.Content;
            content.style.width = BodyWidth;
            content.style.paddingLeft = content.style.paddingRight = 6f;
            content.style.paddingTop = content.style.paddingBottom = 6f;
            content.style.color = Color.black;
            content.style.fontSize = 12f;
            return content;
        }

        static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            return row;
        }

        static Label Text(string text)
        {
            var label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        static VisualElement Slot(UiSkin skin, string name, Color? border)
        {
            var slot = new VisualElement { name = name };
            UiSkin.ApplySlot(slot, skin);
            slot.style.alignItems = Align.Center;
            slot.style.justifyContent = Justify.Center;
            if (border is Color color)
            {
                slot.style.borderLeftWidth = slot.style.borderRightWidth = 2f;
                slot.style.borderTopWidth = slot.style.borderBottomWidth = 2f;
                slot.style.borderLeftColor = slot.style.borderRightColor = color;
                slot.style.borderTopColor = slot.style.borderBottomColor = color;
            }

            return slot;
        }

        // Sem a imagem da skin, o ícone é só a letra.
        static VisualElement Icon(Sprite sprite, string name)
        {
            if (sprite == null) return new Label(name) { pickingMode = PickingMode.Ignore };

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.style.width = sprite.rect.width;
            icon.style.height = sprite.rect.height;
            icon.style.backgroundImage = new StyleBackground(sprite);
            return icon;
        }

        static VisualElement Captioned(VisualElement slot, string caption)
        {
            var column = new VisualElement();
            column.style.alignItems = Align.Center;
            column.style.marginRight = 8f;
            column.Add(slot);
            column.Add(Text(caption));
            return column;
        }

        sealed class SampleIcon
        {
            internal readonly string Name;
            internal readonly Sprite Sprite;

            internal SampleIcon(string name, Sprite sprite)
            {
                Name = name;
                Sprite = sprite;
            }
        }

        sealed class Target : IUiDropTarget
        {
            readonly bool _accepts;
            readonly Action<SampleIcon> _dropped;

            // dropped: chamado no soltar, tanto no destino que aceita quanto no que recusa.
            internal Target(bool accepts, Action<SampleIcon> dropped)
            {
                _accepts = accepts;
                _dropped = dropped;
            }

            // A base não avisa o destino que recusa; para o exemplo mostrar a recusa, o aviso sai daqui.
            public bool Accepts(object payload)
            {
                if (!(payload is SampleIcon icon)) return false;
                if (!_accepts) _dropped(icon);
                return _accepts;
            }

            public void Drop(object payload) => _dropped((SampleIcon)payload);
        }
    }
}
