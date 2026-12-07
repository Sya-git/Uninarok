using System;
using UnityEngine;

namespace Uninarok.Effects
{
    // sorted by key
    public sealed class EffectCatalogIndex : ScriptableObject
    {
        public string[] Keys; public EffectAssetRef[] Assets; public bool[] SourceMissing;

        /// <summary>Paralelo a <see cref="Keys"/>: o efeito tem um objeto por golpe (SPEC-0012 FR-13, D47).
        /// Um índice antigo não tem o array.</summary>
        public bool[] UsesHits;
    }

    // Addressables key = GUID, as PLAN-0008
    [Serializable]
    public struct EffectAssetRef { public string Guid; }
}
