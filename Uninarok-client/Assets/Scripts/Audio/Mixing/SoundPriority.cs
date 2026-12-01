using System;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-6, plan 4.7. UI is decided by place (PlayUi/StartUi), never by category (D12).
    public static class SoundPriority
    {
        const int Maximum = 256;

        public static int Of(in SoundPriorityRule rule, int cuePriority, bool ui, bool ownCharacter)
        {
            if (ui)
            {
                return rule.UiPriority;
            }

            int value = ownCharacter ? cuePriority - rule.OwnCharacterBoost : cuePriority;
            return Math.Min(Math.Max(value, rule.MostImportantNonUi), Maximum);
        }
    }
}
