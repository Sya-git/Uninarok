using UnityEditor;
using Uninarok.Map;

namespace Uninarok.Units.Editor
{
    /// <summary>
    /// No editor (fora do Play Mode, nas cenas abertas e nos testes) o global de shader das lâmpadas também precisa do
    /// padrão ligado (SPEC-0006 FR-25). Fica num assembly de Editor, e não em <c>MapLamps</c>, para o assembly de runtime
    /// não referenciar o Editor; não fica em <c>Uninarok.RoImport.Editor</c> porque ali nenhum gancho de carga é aceito (FR-3).
    /// </summary>
    static class MapLampsEditorInit
    {
        [InitializeOnLoadMethod]
        static void Initialize() => MapLamps.ApplyDefaults();
    }
}
