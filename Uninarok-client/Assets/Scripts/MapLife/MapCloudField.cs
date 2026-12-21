using System;
using UnityEngine;

namespace Uninarok.MapLife
{
    /// <summary>Camada de nuvens de runtime dos efeitos 233 e 516 (plano §4.12 e §4.18). Esqueleto da T17.2; a lógica vem na T17.9.</summary>
    public sealed class MapCloudField : MonoBehaviour
    {
        public int EffectId { get; private set; }

        public int CloudCount => throw new NotImplementedException("T17.9");

        public static MapCloudField Create(Transform parent, int effectId) => throw new NotImplementedException("T17.9");
    }
}
