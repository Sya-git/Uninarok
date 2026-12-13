using System;
using UnityEngine.AddressableAssets;

namespace Uninarok.ClientData
{
    // SPEC-0021 FR-9, FR-13, plano §4.2. Stub: implementado na T1.3.
    public sealed class ItemDatabase
    {
        internal ItemDatabase(ItemTableAsset table)
        {
        }

        public string Name(uint id, bool identified) => throw new NotImplementedException();

        // Exemplo: "+7 Faca [3]".
        public string FullName(uint id, bool identified, int refine) => throw new NotImplementedException();

        // Null: sem ícone.
        public AssetReferenceSprite Icon(uint id, bool identified) => throw new NotImplementedException();
    }
}
