using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Uninarok.ClientData
{
    // SPEC-0021 FR-9, FR-13, plano §4.2. Asset gerado pelo importador de itens.
    public sealed class ItemTableAsset : ScriptableObject
    {
        [Serializable]
        public struct Record
        {
            public uint Id;
            public string Name;
            public string UnidentifiedName;
            public int Slots;
            // Índices em Icons; -1: sem ícone.
            public int Icon;
            public int UnidentifiedIcon;
            // SPEC-0026 FR-9: linhas já em rich text.
            public string[] Description;
            public string[] UnidentifiedDescription;
            // Índices em Illustrations; -1: sem ilustração.
            public int Illustration;
            public int UnidentifiedIllustration;
        }

        // Ordenados por Id.
        public Record[] Records;
        // Sem repetição.
        public AssetReferenceSprite[] Icons;
        // Sem repetição.
        public AssetReferenceSprite[] Illustrations;
    }
}
