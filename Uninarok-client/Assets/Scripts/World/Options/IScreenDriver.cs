using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.World
{
    // SPEC-0024 FR-11, plan 4.5: a tela vista pelo VideoModel (o ScreenDriver real chega na T4.6).
    public interface IScreenDriver
    {
        // Sem repetição, da menor à maior.
        IReadOnlyList<Vector2Int> Resolutions { get; }
        Vector2Int Current { get; }
        bool Fullscreen { get; }
        void Apply(Vector2Int size, bool fullscreen);
    }

    // SPEC-0024 FR-11, FR-13, plan 4.5: armazenamento do vídeo escolhido.
    public interface IVideoPrefs
    {
        Vector2Int Size { get; set; }
        bool Fullscreen { get; set; }
        bool HasValue { get; }
    }
}
