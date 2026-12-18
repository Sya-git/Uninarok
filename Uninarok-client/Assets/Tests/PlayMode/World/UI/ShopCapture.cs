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
        public static IEnumerator Save(string fileName)
        {
            // O painel só repinta o que mudou: esconder e mostrar a raiz limpa os restos de janelas que já fecharam.
            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                document.rootVisualElement.style.display = DisplayStyle.None;
            yield return null;
            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                document.rootVisualElement.style.display = StyleKeyword.Null;
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "specs", "0029-npc-shop", "evidence"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, fileName), shot.EncodeToPNG());
            Object.Destroy(shot);
        }
    }
}
