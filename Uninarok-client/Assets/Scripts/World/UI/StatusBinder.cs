using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-1, FR-8, FR-9, FR-11, FR-20; PLAN-0027 4.9. Liga a janela Atributos ao jogo (objeto da cena Bootstrap).
    // Thread principal. Esqueleto da T5.1: a implementação entra na T5.7.
    [DefaultExecutionOrder(974)]
    [DisallowMultipleComponent]
    public sealed class StatusBinder : MonoBehaviour
    {
        public WorldBootstrap World;
        public UiWorldBinder Ui;          // ShortcutsAllowed
        public UiRoot Root;
        public OwnInput Input;
        public StyleSheet Style;          // Status.uss
        public StatusSkin Skin;           // Data/UI/StatusSkin.asset
        public VisualTreeAsset WindowTree;

        /// <summary>Abre a janela, ou fecha se já está aberta (FR-1).</summary>
        public void ToggleWindow() => throw new NotImplementedException();

        // ---- para os testes ----

        // Antes de ativar o componente: troca as fontes do jogo (sessão, ação, atalhos e preferências).
        internal void UseSources(WorldSession session, InputAction action, Func<bool> hotkeys, IStatusPrefs prefs) =>
            throw new NotImplementedException();

        internal StatusView View => throw new NotImplementedException();
        internal StatusWindowModel Model => throw new NotImplementedException();
    }
}
