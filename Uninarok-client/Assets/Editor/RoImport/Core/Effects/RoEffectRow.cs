using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Effects
{
    /// <summary>Tipo de uma linha do <c>effects.txt</c> lida por <see cref="RoEffectRowParser"/> (PLAN-0012 4.13).</summary>
    public enum RoEffectRowKind : byte { Part, Ring, Spr, Quake }

    /// <summary>Uma linha <c>part</c>, <c>ring</c>, <c>spr</c> ou <c>func quake</c> ainda não convertida em dados.</summary>
    public sealed class RoEffectRow
    {
        public RoEffectRowKind Kind;
        public int EffectId;
        public int Index;                                                      // ordem da linha entre as do mesmo id e tipo, base 0
        public string Space;                                                   // part: "2D" ou "3D"
        public string Sprite;                                                  // spr: arquivo sob sprite/이팩트/
        public bool Follows;                                                   // spr: coluna "segue"
        public IReadOnlyList<KeyValuePair<string, string>> Parameters;         // na ordem da linha
        public int DelayMs, DurationMs;                                        // quake
        public int Line;
    }
}
