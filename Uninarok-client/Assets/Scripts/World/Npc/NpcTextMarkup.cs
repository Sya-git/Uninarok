using System;

namespace Uninarok.World
{
    // Tags de link do texto de NPC reduzidas ao nome (SPEC-0028 FR-3; PLAN-0028 4.4).
    public static class NpcTextMarkup
    {
        public static string StripLinks(string text, Func<uint, string> itemName) =>
            throw new NotImplementedException("T2.3");
    }
}
