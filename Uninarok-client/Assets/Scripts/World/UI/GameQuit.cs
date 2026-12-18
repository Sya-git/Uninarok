using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Uninarok.World.UI
{
    /// <summary>
    /// Fecha o aplicativo quando o servidor aceita sair (SPEC-0024 FR-4; PLAN-0024 4.2): <c>Application.Quit()</c> e, no editor,
    /// sai do modo de jogo. O teste troca <see cref="Action"/> por <see cref="Override"/> para não fechar o editor.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class GameQuit
    {
        /// <summary>Ponto de injeção para teste: quando preenchido, <see cref="Run"/> chama só isto.</summary>
        internal static Action Override { get; set; }

        public static void Run()
        {
            if (Override != null)
            {
                Override();
                return;
            }

            Application.Quit();
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#endif
        }
    }
}
