using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-2; PLAN-0029 4.6. O fundo listrado do corpo e do rodapé das janelas da loja, o mesmo padrão do rodapé da
    // UiSkin (skill_botbar_mid: duas linhas 242 e duas 255, período de 4 px), repetido. A lista branca fica por cima do corpo.
    // A textura é uma só.
    internal static class ShopStripes
    {
        static Texture2D _texture;

        static Texture2D Texture
        {
            get
            {
                if (_texture != null) return _texture;
                _texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
                {
                    name = "ShopStripes", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave,
                };
                var dark = new Color32(242, 242, 242, 255);
                var light = new Color32(255, 255, 255, 255);
                _texture.SetPixels32(new[] { light, light, light, light, light, light, light, light, dark, dark, dark, dark, dark, dark, dark, dark });
                _texture.Apply(false, true);
                return _texture;
            }
        }

        public static void Apply(VisualElement element)
        {
            element.style.backgroundImage = new StyleBackground(Texture);
            element.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            element.style.backgroundSize = new BackgroundSize(new Length(4f, LengthUnit.Pixel), new Length(4f, LengthUnit.Pixel));
        }
    }
}
