using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-11, plano §4.5: a tela real vista pelo VideoModel. Resoluções sem repetição (largura x altura), da menor
    // à maior; no editor o SetResolution não muda a janela do Game view (vale o modelo; a prova real é num player).
    public sealed class ScreenDriver : IScreenDriver
    {
        List<Vector2Int> _resolutions;

        public IReadOnlyList<Vector2Int> Resolutions => _resolutions ??= Distinct(Screen.resolutions);

        public Vector2Int Current => new Vector2Int(Screen.width, Screen.height);

        public bool Fullscreen => Screen.fullScreenMode != FullScreenMode.Windowed;

        public void Apply(Vector2Int size, bool fullscreen) =>
            Screen.SetResolution(size.x, size.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

        // Screen.resolutions repete a mesma medida com taxas de atualização diferentes; sem nenhuma, vale a atual.
        static List<Vector2Int> Distinct(Resolution[] all)
        {
            var list = new List<Vector2Int>();
            foreach (Resolution r in all)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!list.Contains(size)) list.Add(size);
            }

            if (list.Count == 0) list.Add(new Vector2Int(Screen.width, Screen.height));
            list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return list;
        }
    }
}
