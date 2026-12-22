using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Noite do mapa por <c>Volume</c> global do URP (plano §4.18, D32, FR-23). O <c>Volume</c> usa o perfil
    /// <c>Assets/Data/Map/NightProfile.asset</c> (<c>Color Adjustments</c>), leva o peso de 0 a 1 em <see cref="NightFadeSeconds"/>
    /// ao receber <c>SetNight(true)</c> e de volta a 0 com <c>false</c>. O <c>Volume</c> só existe quando há noite: nasce no
    /// <c>SetNight(true)</c> e é destruído ao voltar a peso 0 sem noite. Só a câmera do mundo o inclui (<see cref="EnablePostProcessing"/>),
    /// então a interface (UI Toolkit) e as câmeras de miniatura não escurecem.
    /// </summary>
    public sealed class MapNight
    {
        /// <summary>Segundos para o peso ir de 0 a 1 (e de 1 a 0). Ajustável aqui; a cor e a exposição ficam no <c>NightProfile</c>.</summary>
        public const float NightFadeSeconds = 3f;

        /// <summary>Camada em que o <c>Volume</c> da noite é criado (sem renderizador, a camada só serve de máscara de volume).</summary>
        public const int VolumeLayer = 10;

        readonly VolumeProfile profile;
        Volume volume;
        bool night;

        public MapNight(VolumeProfile nightProfile) => profile = nightProfile;

        /// <summary>Peso atual do <c>Volume</c> (0 a 1); 0 quando ele não existe.</summary>
        public float Weight { get; private set; }

        public bool Night => night;

        /// <summary>O <c>Volume</c> só existe enquanto há noite ou o fade de volta ainda não terminou.</summary>
        public bool HasVolume => volume != null;

        /// <summary>O <c>Volume</c> da noite só age sobre câmeras cuja máscara de camadas de volume inclui a camada dele.</summary>
        public static bool AppliesTo(int volumeLayer, int cameraVolumeMask) => (cameraVolumeMask & (1 << volumeLayer)) != 0;

        /// <summary>
        /// Liga o pós-processamento da câmera do mundo e restringe o volume dela à <see cref="VolumeLayer"/>: a câmera criada em
        /// execução nasce com <c>renderPostProcessing</c> falso, e só ela deve receber a noite.
        /// </summary>
        public static void EnablePostProcessing(Camera worldCamera)
        {
            var data = worldCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.volumeLayerMask = 1 << VolumeLayer;
        }

        public void SetNight(bool value)
        {
            night = value;
            if (night && volume == null && profile != null) CreateVolume();
        }

        /// <summary>Avança o peso em direção ao alvo. Sem alocação.</summary>
        public void Tick(float dt)
        {
            if (volume == null) return;
            Weight = Mathf.MoveTowards(Weight, night ? 1f : 0f, dt / NightFadeSeconds);
            volume.weight = Weight;
            if (!night && Weight <= 0f) DestroyVolume();
        }

        /// <summary>Troca de mapa: o servidor não envia o estado 0 ao sair de um mapa de noite, então zera sozinho e sem fade.</summary>
        public void Reset()
        {
            night = false;
            DestroyVolume();
        }

        void CreateVolume()
        {
            var go = new GameObject("MapNight") { layer = VolumeLayer };
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            volume.weight = Weight = 0f;
        }

        void DestroyVolume()
        {
            Weight = 0f;
            if (volume == null) return;
            var go = volume.gameObject;
            volume = null;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
