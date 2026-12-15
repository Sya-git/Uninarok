using System;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-11, FR-20; PLAN-0027 4.9. O minimizado e a seção Talentos da janela Atributos, lembrados neste computador;
    // a posição é a da base (id "status"). Esqueleto da T5.1: a implementação entra na T5.2.
    public sealed class PlayerPrefsStatusPrefs : IStatusPrefs
    {
        public const string CollapsedKey = "Uninarok.Status.Collapsed";
        public const string TalentsExpandedKey = "Uninarok.Status.TalentsExpanded";

        public bool Collapsed
        {
            get => throw new NotImplementedException();
            set => throw new NotImplementedException();
        }

        public bool TalentsExpanded
        {
            get => throw new NotImplementedException();
            set => throw new NotImplementedException();
        }
    }
}
