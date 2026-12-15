using System;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela Atributos na tela (SPEC-0027 FR-1, FR-8, FR-9, FR-11, FR-20; PLAN-0027 4.9). Desenha o
    /// <see cref="StatusWindowModel"/> e avisa por evento os pedidos. Thread principal.
    /// Esqueleto da T5.1: a implementação entra na T5.6.
    /// </summary>
    public sealed class StatusView
    {
        public StatusView(UiRoot root, StatusSkin skin, StyleSheet style, VisualTreeAsset windowTree) =>
            throw new NotImplementedException();

        public UiWindow Window => throw new NotImplementedException();

        public void Bind(StatusWindowModel model, OwnStatus status, OwnAttributes attributes) =>
            throw new NotImplementedException();

        /// <summary>Guild do próprio personagem; vazio esconde a linha.</summary>
        public void SetGuild(string name) => throw new NotImplementedException();

        public void Refresh() => throw new NotImplementedException();

        /// <summary>Botão <c>+</c> de um atributo (FR-8).</summary>
        public event Action<AttributeKind> RaiseRequested
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        // ---- para os testes ----

        internal Label ValueText(AttributeKind kind) => throw new NotImplementedException();
        internal Label BonusText(AttributeKind kind) => throw new NotImplementedException();
        internal Label CostText(AttributeKind kind) => throw new NotImplementedException();
        internal Label AtkText => throw new NotImplementedException();
        internal Label MatkText => throw new NotImplementedException();
        internal Label DefText => throw new NotImplementedException();
        internal Label MdefText => throw new NotImplementedException();
        internal Label HitText => throw new NotImplementedException();
        internal Label FleeText => throw new NotImplementedException();
        internal Label CriticalText => throw new NotImplementedException();
        internal Label AspdText => throw new NotImplementedException();
        internal Label PointsText => throw new NotImplementedException();
        internal Label GuildText => throw new NotImplementedException();
    }
}
