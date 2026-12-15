using System;

namespace Uninarok.World
{
    /// <summary>
    /// O estado da janela Atributos, sem cena (SPEC-0027 FR-11, FR-20; PLAN-0027 4.9). Thread principal.
    /// Esqueleto da T5.1: a implementação entra na T5.2.
    /// </summary>
    public sealed class StatusWindowModel
    {
        public StatusWindowModel(IStatusPrefs prefs, bool talentsEnabled) => throw new NotImplementedException();

        public bool Collapsed => throw new NotImplementedException();

        public void ToggleCollapsed() => throw new NotImplementedException();

        /// <summary>Fixo na criação; falso: a janela não tem a seção Talentos.</summary>
        public bool TalentsEnabled => throw new NotImplementedException();

        /// <summary>Sempre falso com <see cref="TalentsEnabled"/> falso.</summary>
        public bool TalentsExpanded => throw new NotImplementedException();

        /// <summary>Sem efeito com <see cref="TalentsEnabled"/> falso.</summary>
        public void ToggleTalents() => throw new NotImplementedException();
    }
}
