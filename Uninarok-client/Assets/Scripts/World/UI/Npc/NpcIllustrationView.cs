using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-7; PLAN-0028 4.5. A ilustração do NPC, no tamanho da imagem e atrás de toda a HUD: não pega o ponteiro
    // nem arrasta. Só exibe o que recebe: quem carrega é o NpcIllustrationCache. Thread principal.
    internal sealed class NpcIllustrationView
    {
        readonly VisualElement _image;

        // layer: a UiRoot.HudLayer; tree: NpcIllustration.uxml.
        public NpcIllustrationView(VisualElement layer, VisualTreeAsset tree)
        {
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            _image = tree.CloneTree().Q("npc-illustration");
            layer.Add(_image);
            _image.SendToBack();
            Refresh(null, 0);
        }

        internal VisualElement Image => _image;

        // position como no 0x01B3: 0 inferior esquerdo, 1 inferior centro, 2 inferior direito, 3 e 4 centro. Sprite nulo,
        // 255 (ou outro valor sem posição) esconde.
        public void Refresh(Sprite sprite, byte position)
        {
            if (sprite == null || position > 4)
            {
                _image.style.display = DisplayStyle.None;
                _image.style.backgroundImage = StyleKeyword.None;
                return;
            }

            _image.style.display = DisplayStyle.Flex;
            _image.style.backgroundImage = new StyleBackground(sprite);
            _image.style.width = sprite.rect.width;
            _image.style.height = sprite.rect.height;

            // No centro o elemento começa no meio da camada e volta metade do próprio tamanho.
            bool centerX = position == 1 || position >= 3, centerY = position >= 3;
            _image.style.left = centerX ? Length.Percent(50f) : position == 0 ? (StyleLength)0f : StyleKeyword.Auto;
            _image.style.right = position == 2 ? (StyleLength)0f : StyleKeyword.Auto;
            _image.style.top = centerY ? Length.Percent(50f) : (StyleLength)StyleKeyword.Auto;
            _image.style.bottom = centerY ? (StyleLength)StyleKeyword.Auto : 0f;
            _image.style.translate = new Translate(
                Length.Percent(centerX ? -50f : 0f), Length.Percent(centerY ? -50f : 0f));
        }
    }
}
