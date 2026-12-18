using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-1; PLAN-0029 4.6. A escolha Comprar/Vender/Cancelar (ShopChoice.uxml), um bloco na HudLayer arrastável pelo
    // fundo, com título azul (sem X), com a posição lembrada e a classe ui-blocks-world (no UXML). Só exibe e repassa o clique: o
    // estado é do OwnNpcShop e a abertura e o fechamento, do ShopBinder. Os botões não recebem foco, para o UI Toolkit não
    // os acionar com Enter ou Espaço. Peça de skin nula: cor lisa do USS. Thread principal.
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

            // Título azul do cliente (as peças do ShopSkin); sem elas, a cor lisa do Shop.uss.
            if (skin != null)
                UiSkin.ApplyStrip(_box.Q("shop-choice-title"), "shop-choice__title--skinned", skin.TitleLeft, skin.TitleMid,
                    skin.TitleRight);

            // Rodapé listrado como o das outras janelas da loja (moldura simples em Shop.uss).
            ShopStripes.Apply(_box.Q("shop-choice-footer"));

            _buy = Bind("shop-buy", () => BuyClicked?.Invoke());
            _sell = Bind("shop-sell", () => SellClicked?.Invoke());
            _cancel = Bind("shop-cancel", () => CancelClicked?.Invoke());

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

        // Liga o clique pelo nome; o botão é desenhado pelo Shop.uss.
        Button Bind(string name, Action clicked)
        {
            Button button = _box.Q<Button>(name);
            if (button == null) throw new InvalidOperationException($"ShopChoice.uxml sem o botão '{name}'.");

            button.focusable = false;
            button.clicked += clicked;
            return button;
        }
    }
}
