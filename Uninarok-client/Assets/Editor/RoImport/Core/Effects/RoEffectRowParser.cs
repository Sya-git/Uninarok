using System;
using System.Collections.Generic;
using Uninarok.Effects;

namespace Uninarok.RoImport.Core.Effects
{
    /// <summary>
    /// SPEC-0012 FR-12 (PLAN-0012 4.13): converte as linhas de partes do <c>effects.txt</c> em dados. Referência normativa
    /// dos parâmetros: docs/specs/0012-effects/effect-parameters.md.
    /// </summary>
    public static class RoEffectRowParser
    {
        /// <summary>Os nomes do effect-parameters.md.</summary>
        public static IReadOnlyList<string> KnownParameters => throw new NotImplementedException();

        /// <summary>false sem erro: linha de outro tipo (str, skill, ...) ou comentário.</summary>
        public static bool TryParseLine(string line, int lineNumber, out RoEffectRow row, out string error)
            => throw new NotImplementedException();

        /// <summary>Preenche também <see cref="EffectRowData.Unhandled"/>.</summary>
        public static EffectRowData ToData(RoEffectRow row, List<string> textureSources, List<string> doubtful)
            => throw new NotImplementedException();

        /// <summary><c>texture/effect/_imported/&lt;id&gt;/&lt;index&gt;.&lt;part|ring|spr|shake&gt;</c></summary>
        public static string KeyFor(RoEffectRow row) => throw new NotImplementedException();
    }
}
