using System;

namespace Uninarok.World
{
    /// <summary>
    /// O estado da janela Atributos, sem cena (SPEC-0027 FR-11, FR-20; PLAN-0027 4.9). Thread principal.
    /// </summary>
    public sealed class StatusWindowModel
    {
        readonly IStatusPrefs _prefs;

        public StatusWindowModel(IStatusPrefs prefs, bool talentsEnabled)
        {
            _prefs = prefs ?? throw new ArgumentNullException(nameof(prefs));
            TalentsEnabled = talentsEnabled;
            Collapsed = prefs.Collapsed;
            // Desligada: o valor lembrado nem é lido.
            TalentsExpanded = talentsEnabled && prefs.TalentsExpanded;
        }

        public bool Collapsed { get; private set; }

        public void ToggleCollapsed()
        {
            Collapsed = !Collapsed;
            _prefs.Collapsed = Collapsed;
        }

        /// <summary>Fixo na criação; falso: a janela não tem a seção Talentos.</summary>
        public bool TalentsEnabled { get; }

        /// <summary>Sempre falso com <see cref="TalentsEnabled"/> falso.</summary>
        public bool TalentsExpanded { get; private set; }

        /// <summary>Sem efeito com <see cref="TalentsEnabled"/> falso.</summary>
        public void ToggleTalents()
        {
            if (!TalentsEnabled) return;
            TalentsExpanded = !TalentsExpanded;
            _prefs.TalentsExpanded = TalentsExpanded;
        }
    }
}
