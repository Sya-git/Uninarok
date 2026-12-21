using System.Collections.Generic;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// O fundo do mapa na câmera do jogo (PLAN-0006 4.12, SPEC-0006 FR-34): onde não há geometria a tela mostra a cor de
    /// limpeza, preta ou a <c>BG_Color</c>. <see cref="Apply"/> guarda o estado anterior da câmera; <see cref="Reset"/> o devolve.
    /// Só na thread principal (API do Unity).
    /// </summary>
    public static class MapBackdrop
    {
        struct Saved
        {
            public CameraClearFlags ClearFlags;
            public Color Background;
        }

        // Estado de antes do primeiro Apply, por câmera; um segundo Apply não o sobrescreve.
        static readonly Dictionary<Camera, Saved> SavedByCamera = new Dictionary<Camera, Saved>();

        /// <summary>Põe <c>clearFlags = SolidColor</c> e a cor de fundo dos settings na câmera, guardando o estado anterior.</summary>
        public static void Apply(Camera camera, MapSettings settings)
        {
            if (camera == null) return;
            if (!SavedByCamera.ContainsKey(camera))
                SavedByCamera[camera] = new Saved { ClearFlags = camera.clearFlags, Background = camera.backgroundColor };

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = settings != null ? settings.BackgroundColor : Color.black;
        }

        /// <summary>Devolve à câmera o estado guardado por <see cref="Apply"/>; sem estado guardado, não faz nada.</summary>
        public static void Reset(Camera camera)
        {
            if (camera == null) return;
            if (!SavedByCamera.TryGetValue(camera, out var saved)) return;
            SavedByCamera.Remove(camera);
            camera.clearFlags = saved.ClearFlags;
            camera.backgroundColor = saved.Background;
        }
    }
}
