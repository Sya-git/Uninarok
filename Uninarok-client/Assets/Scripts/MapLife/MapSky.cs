using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Céu de runtime do mapa (plano §4.12, FR-30): uma camada de nuvens (<see cref="MapCloudField"/>) por <see cref="MapCloudLayer"/>
    /// do <c>mapskydata</c> e, só com <c>starEffect</c>, um sistema de pontos numa esfera distante que segue a câmera.
    /// <c>BG_Fog</c> (<c>backgroundFog</c>) não é desenhada. Esqueleto da T18.2; a implementação é da T18.3. Thread principal.
    /// </summary>
    public sealed class MapSky
    {
        /// <summary>Cria o céu sob <paramref name="parent"/>; nulo se <paramref name="sky"/> for nulo (mapa sem entrada) ou não tiver nuvens nem estrelas.</summary>
        public static MapSky Create(Transform parent, MapSkyData sky, string cloudTexturePath = null) => throw new System.NotImplementedException("T18.3");

        /// <summary>Quantidade de sistemas de nuvens criados (um por camada).</summary>
        public int CloudSystemCount => throw new System.NotImplementedException("T18.3");

        /// <summary>Há o sistema de estrelas (só com <c>starEffect</c>).</summary>
        public bool HasStars => throw new System.NotImplementedException("T18.3");

        /// <summary>Posição do sistema de estrelas (segue a câmera).</summary>
        public Vector3 StarsPosition => throw new System.NotImplementedException("T18.3");

        /// <summary>Move as estrelas para a posição da câmera (chamado quando a câmera anda).</summary>
        public void UpdateFocus(Camera camera) => throw new System.NotImplementedException("T18.3");

        /// <summary>Destrói tudo o que o céu criou.</summary>
        public void Destroy() => throw new System.NotImplementedException("T18.3");
    }
}
