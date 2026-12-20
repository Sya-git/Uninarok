namespace Uninarok.RoImport.Core.Results
{
    /// <summary>
    /// Kinds of issue (plan 4.9). Every code except <see cref="Unexpected"/> is an expected condition
    /// and is reported as a warning (SPEC-0002 FR-11); <see cref="Unexpected"/> is a bug.
    /// </summary>
    public enum RoIssueCode
    {
        SourceMissing,
        TextureMissing,
        UnsupportedTextureFormat,
        CorruptFile,
        OutputCollision,
        SourceDuplicate,
        ShaderMissing,
        DependencyCycle,
        /// <summary>An RSM version that the rules table has no row for (SPEC-0003 FR-8, PLAN-0003 4.1).</summary>
        UnsupportedRsmVersion,
        /// <summary>An RSM node names a parent that no node has; the node becomes a root (PLAN-0003 4.2).</summary>
        RsmParentMissing,
        /// <summary>RSM nodes whose parents form a cycle; the model is not converted (PLAN-0003 4.2).</summary>
        RsmCycle,
        /// <summary>Two RSM nodes share a name; later ones are renamed <c>_2</c>, <c>_3</c> (PLAN-0003 4.2).</summary>
        RsmDuplicateName,
        /// <summary>An RSM face refers to a vertex, texture coordinate or texture slot that does not exist (PLAN-0003 4.3).</summary>
        RsmBadIndex,
        /// <summary>A GND tile or texture index outside its table; reported once per map with a count, treated as none (PLAN-0004 4.1).</summary>
        GndBadIndex,
        /// <summary>A GND version that GRF cannot read or the rules table has no row for (PLAN-0004 4.1, 4.6).</summary>
        UnsupportedGndVersion,
        /// <summary>A GAT grid that is not exactly twice its GND in both directions; the map data is not written (PLAN-0005 D7).</summary>
        GatGndMismatch,
        /// <summary>GAT cells whose raw type is not 0 to 6; reported once per map with the values and a count (PLAN-0005 4.2).</summary>
        GatUnknownType,
        /// <summary>A GAT file whose header GRF or the adapter rejects (magic, size, length) (PLAN-0005 4.1).</summary>
        GatBadHeader,
        /// <summary>An RSW version GRF reads but the rules table has no row for; the map is not converted (PLAN-0006 4.1).</summary>
        UnsupportedRswVersion,
        /// <summary>The ground or walkability file named in the RSW differs from the map's and does not exist (PLAN-0006 4.1).</summary>
        RswFileMismatch,
        /// <summary>RSW model instances whose node name is a child node of the model; reported once per map with a count (PLAN-0006 4.3).</summary>
        RswNodeNameIgnored,
        /// <summary>RSW model instances with an animation type other than 0 or 2; reported once per map, treated as 2 (PLAN-0006 4.3).</summary>
        RswUnknownAnimType,
        /// <summary>A model a map places cannot be converted; reported once per model and map, a placeholder keeps the instance (PLAN-0006 4.2).</summary>
        ModelMissing,
        /// <summary>An SPR version GRF reads but the sprite rules do not support; nothing is written (PLAN-0007 4.4).</summary>
        UnsupportedSprVersion,
        /// <summary>An ACT version GRF reads but the sprite rules do not support; nothing is written (PLAN-0007 4.4).</summary>
        UnsupportedActVersion,
        /// <summary>An ACT layer points at an image its sheet does not have; nothing is written (PLAN-0007 4.4, SPEC-0007 FR-8).</summary>
        SpriteIndexOutOfRange,
        /// <summary>An SPR whose frames do not fit one 4096 × 4096 sheet; nothing is written (PLAN-0007 4.2).</summary>
        SpriteSheetTooLarge,
        /// <summary>A catalog table names a sprite that has no SPR/ACT file (SPEC-0008 FR-10, PLAN-0008 4.3).</summary>
        CatalogNameWithoutFile,
        /// <summary>A sprite file in a catalog folder that no table names (SPEC-0008 FR-10, PLAN-0008 4.3).</summary>
        CatalogFileWithoutName,
        /// <summary>An ACT whose SPR is missing; the record is not planned (SPEC-0008 FR-10, PLAN-0008 4.3).</summary>
        CatalogOrphanAct,
        /// <summary>An SPR whose ACT is missing where an ACT is needed (SPEC-0008 FR-10, PLAN-0008 4.3).</summary>
        CatalogOrphanSpr,
        /// <summary>A legacy, misspelt or out-of-pattern file or folder in a catalog folder (SPEC-0008 FR-10, OQ-6).</summary>
        CatalogStrayFile,
        /// <summary>An STR whose magic GRF accepts but whose version is not 0x94; nothing is written (PLAN-0012 4.1, SPEC-0012 FR-2).</summary>
        UnsupportedStrVersion,
        /// <summary>Two effect assets with one catalog key; the ordinal-first asset path wins (PLAN-0012 4.4, SPEC-0012 FR-5).</summary>
        EffectKeyDuplicate,
        /// <summary>An authored effect asset whose Path disagrees with its file location Data/Effects/Authored/&lt;key&gt;.asset (PLAN-0012 4.4).</summary>
        EffectKeyPathMismatch,
        /// <summary>An STR key whose blend factor pair has no known mapping; reported by the effect data check (PLAN-0012 4.5, 7).</summary>
        EffectBlendUnknown,
        /// <summary>A map whose water is not in the RSW (RSW 2.6 or later) or in the GND zones; converted without water, reported once (PLAN-0006 4.10, D22).</summary>
        WaterSourceUnsupported,
        /// <summary>Um dos 32 quadros de textura de um tipo de água não está na fonte; o tipo não vira array e o mapa converte sem água, um aviso por tipo (PLAN-0006 4.10, SPEC-0006 FR-32).</summary>
        WaterTextureMissing,
        /// <summary>Mapa de RSW 2.6 ou posterior sem GND nos dados, ou com GND sem zonas de água: converte sem água, um aviso (PLAN-0006 4.11, D26). Substitui <see cref="WaterSourceUnsupported"/> na T12.5.</summary>
        WaterSourceMissing,
        Unexpected
    }
}
