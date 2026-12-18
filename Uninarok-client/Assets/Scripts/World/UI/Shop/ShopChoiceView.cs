using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-1; PLAN-0029 4.6. A escolha Comprar/Vender/Cancelar (ShopChoice.uxml), um bloco na HudLayer arrastável pelo
    // fundo, sem título nem X, com a posição lembrada e a classe ui-blocks-world (no UXML). Só exibe e repassa o clique: o
    // estado é do OwnNpcShop e a abertura e o fechamento, do ShopBinder. Os botões não recebem foco, para o UI Toolkit não
    // os acionar com Enter ou Espaço. Peça de skin nula: rótulo simples do UXML. Thread principal.
    internal sealed class ShopChoiceView
    {
        internal const string PositionId = "Shop.Choice";

        // Onde o bloco começa sem posição lembrada, em unidades do painel.
        static readonly Vector2 DefaultPosition = new Vector2(300f, 200f);

        readonly VisualElement _box;
        readonly Button _buy, _sell, _cancel;

        // layer: a UiRoot.HudLayer; positions: UiRoot.Positions; tree: ShopChoice.uxml. skin e styles podem ser nulos.
        public ShopChoiceView(VisualElement layer, IWindowPositionStore positions, ShopSkin skin, StyleSheet styles,
            VisualTreeAsset tree)
        {
            if (layer == null) throw new ArgumentNullException(nameof(layer));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            TemplateContainer template = tree.CloneTree();
            _box = template.Q("shop-choice");
            if (styles != null) _box.styleSheets.Add(styles);

            _buy = Bind("shop-buy", skin != null ? skin.BuyNormal : null, skin != null ? skin.BuyOver : null,
                skin != null ? skin.BuyPressed : null, () => BuyClicked?.Invoke());
            _sell = Bind("shop-sell", skin != null ? skin.SellNormal : null, skin != null ? skin.SellOver : null,
                skin != null ? skin.SellPressed : null, () => SellClicked?.Invoke());
            _cancel = Bind("shop-cancel", skin != null ? skin.CancelNormal : null, skin != null ? skin.CancelOver : null,
                skin != null ? skin.CancelPressed : null, () => CancelClicked?.Invoke());

            layer.Add(_box);
            _box.AddManipulator(new UiDragMover(_box, PositionId, positions, DefaultPosition));
            Show(false);
        }

        public event Action BuyClicked;
        public event Action SellClicked;
        public event Action CancelClicked;

        public bool Visible => _box.style.display != DisplayStyle.None;

        internal VisualElement Box => _box;
        internal Button BuyButton => _buy;
        internal Button SellButton => _sell;
        internal Button CancelButton => _cancel;

        public void Show(bool visible)
        {
            _box.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Liga o clique pelo nome e, havendo a imagem normal, troca o rótulo por ela (hover e pressionado quando existirem).
        Button Bind(string name, Sprite normal, Sprite over, Sprite pressed, Action clicked)
        {
            Button button = _box.Q<Button>(name);
            if (button == null) throw new InvalidOperationException($"ShopChoice.uxml sem o botão '{name}'.");

            button.focusable = false;
            button.clicked += clicked;
            if (normal == null) return button;

            Sprite hover = over != null ? over : normal;
            Sprite down = pressed != null ? pressed : hover;
            bool isOver = false, isDown = false;

            button.text = string.Empty;
            button.style.width = normal.rect.width;
            button.style.height = normal.rect.height;
            button.style.minWidth = 0f;
            button.style.borderTopWidth = button.style.borderBottomWidth = 0f;
            button.style.borderLeftWidth = button.style.borderRightWidth = 0f;
            button.style.backgroundColor = Color.clear;

            void Paint() => button.style.backgroundImage = new StyleBackground(isDown ? down : isOver ? hover : normal);

            button.RegisterCallback<PointerEnterEvent>(_ => { isOver = true; Paint(); });
            button.RegisterCallback<PointerLeaveEvent>(_ => { isOver = false; isDown = false; Paint(); });
            button.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { isDown = true; Paint(); } });
            button.RegisterCallback<PointerUpEvent>(_ => { isDown = false; Paint(); });
            Paint();
            return button;
        }
    }
}
