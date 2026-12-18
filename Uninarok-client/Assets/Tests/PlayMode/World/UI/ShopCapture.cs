using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.PlayTests
{
    // SPEC-0029 T4.6: grava a tela de jogo em docs/specs/0029-npc-shop/evidence/ para a comparação com o cliente original.
    // Só código de teste (assembly de testes do editor).
    internal static class ShopCapture
    {
        // Ícone de mentira (o item de teste não tem imagem): um quadrado colorido de 24 x 24 em cada linha visível.
        static void PaintIcons()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 24; x++)
                {
                    bool edge = x < 2 || y < 2 || x > 21 || y > 21;
                    tex.SetPixel(x, y, edge ? new Color(0.35f, 0.1f, 0.1f) : new Color(0.85f, 0.3f, 0.3f));
                }
            tex.Apply();
            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                document.rootVisualElement.Query(className: "shop-row__icon").ForEach(icon => icon.style.backgroundImage = new StyleBackground(tex));
        }

        // Desenha o painel numa RenderTexture própria (limpa a cada quadro), para a imagem não trazer restos de outros testes que
        // ficaram na Game View. O PanelSettings é copiado: o asset do projeto não muda.
        // area: recorte em pixels da tela (x, y de cima para baixo, largura, altura); nulo: a área da loja.
        public static IEnumerator Save(string fileName, Rect? area = null)
        {
            UIDocument[] documents = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
            var originals = new PanelSettings[documents.Length];
            var copies = new PanelSettings[documents.Length];
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            for (int i = 0; i < documents.Length; i++)
            {
                originals[i] = documents[i].panelSettings;
                if (originals[i] == null) continue;
                copies[i] = Object.Instantiate(originals[i]);
                copies[i].targetTexture = target;
                copies[i].clearColor = true;
                copies[i].colorClearValue = Color.white;
                documents[i].panelSettings = copies[i];
            }
            yield return null;
            yield return null;
            PaintIcons();
            yield return new WaitForEndOfFrame();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            // Só a área da interface da loja (esquerda e topo da tela, de cima para baixo).
            int x0 = 80, width = 840, height = 420, y0 = 1080 - 190 - height;
            if (area.HasValue)
            {
                x0 = (int)area.Value.x; width = (int)area.Value.width; height = (int)area.Value.height;
                y0 = 1080 - (int)area.Value.y - height;
            }
            var crop = new Texture2D(width, height, TextureFormat.RGB24, false);
            crop.ReadPixels(new Rect(x0, y0, width, height), 0, 0);
            crop.Apply();
            RenderTexture.active = previous;

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "specs", "0029-npc-shop", "evidence"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, fileName), crop.EncodeToPNG());

            for (int i = 0; i < documents.Length; i++)
                if (documents[i] != null && originals[i] != null) documents[i].panelSettings = originals[i];
            foreach (PanelSettings copy in copies) if (copy != null) Object.Destroy(copy);
            Object.Destroy(crop);
            target.Release();
            Object.Destroy(target);
        }
    }
}
