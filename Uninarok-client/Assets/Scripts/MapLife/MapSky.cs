using System.Collections.Generic;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Céu de runtime do mapa (plano §4.12, FR-30): uma camada de nuvens (<see cref="MapCloudField"/>) por <see cref="MapCloudLayer"/>
    /// do <c>mapskydata</c> e, só com <c>starEffect</c>, um sistema de pontos numa semiesfera distante que segue a câmera.
    /// <c>BG_Fog</c> (<c>backgroundFog</c>) não é desenhada (semântica não confirmada; vai ao owner). Thread principal.
    /// Sem alocação por quadro: <see cref="UpdateFocus"/> só move um transform.
    /// </summary>
    public sealed class MapSky
    {
        /// <summary>Textura das estrelas no cliente (rustnarok: <c>star01</c> a <c>star06</c>; usa-se a primeira).</summary>
        public const string StarTexturePath = "data\\texture\\effect\\star01.bmp";

        const int StarCount = 200;
        const float StarRadius = 200f;     // células, a esfera distante
        const float StarSize = 1.2f;       // células

        GameObject root;
        GameObject starsObject;
        readonly List<MapCloudField> clouds = new List<MapCloudField>();

        MapSky() { }

        /// <summary>
        /// Cria o céu sob <paramref name="parent"/>; nulo se <paramref name="sky"/> for nulo (mapa sem entrada) ou não tiver
        /// nuvens nem estrelas. <paramref name="cloudTexturePath"/> troca a textura das nuvens (nulo: a padrão da camada).
        /// </summary>
        public static MapSky Create(Transform parent, MapSkyData sky, string cloudTexturePath = null)
        {
            if (sky == null) return null;
            int layerCount = sky.clouds != null ? sky.clouds.Length : 0;
            if (layerCount == 0 && !sky.starEffect) return null;

            var made = new MapSky();
            made.root = new GameObject("MapSky");
            if (parent != null) made.root.transform.SetParent(parent, false);
            for (int i = 0; i < layerCount; i++)
                made.clouds.Add(MapCloudField.Create(made.root.transform, sky.clouds[i], cloudTexturePath));
            if (sky.starEffect) made.starsObject = BuildStars(made.root.transform);
            return made;
        }

        /// <summary>Quantidade de sistemas de nuvens criados (um por camada).</summary>
        public int CloudSystemCount => clouds.Count;

        /// <summary>Há o sistema de estrelas (só com <c>starEffect</c>).</summary>
        public bool HasStars => starsObject != null;

        /// <summary>Posição do sistema de estrelas (segue a câmera); zero sem estrelas.</summary>
        public Vector3 StarsPosition => starsObject != null ? starsObject.transform.position : Vector3.zero;

        /// <summary>Move as estrelas para a posição da câmera (chamado quando a câmera anda).</summary>
        public void UpdateFocus(Camera camera)
        {
            if (starsObject == null || camera == null) return;
            starsObject.transform.position = camera.transform.position;
        }

        /// <summary>Destrói tudo o que o céu criou.</summary>
        public void Destroy()
        {
            if (root != null)
            {
                if (Application.isPlaying) Object.Destroy(root);
                else Object.DestroyImmediate(root);
            }
            root = null;
            starsObject = null;
            clouds.Clear();
        }

        static GameObject BuildStars(Transform parent)
        {
            // inativo até configurar: um ParticleSystem tocando não aceita mudar a duração
            var go = new GameObject("MapSkyStars");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();

            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = StarCount;
            main.startLifetime = 1000000f;   // fixas: nascem uma vez e ficam
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(StarSize * 0.5f, StarSize);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.6f, 0.7f, 1f), Color.white);

            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)StarCount) });

            // semiesfera virada para cima (o céu, não o chão)
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = StarRadius;
            shape.radiusThickness = 0f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = MapCloudField.PuffMaterial(StarTexturePath, 5, 2, "estrela");   // aditivo
            MapCloudField.WatchPuff(StarTexturePath, renderer, 5, 2);

            go.SetActive(true);
            system.Play();
            return go;
        }
    }
}
