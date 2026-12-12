using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Networking.Data;
using Uninarok.Units;
using Object = UnityEngine.Object;

namespace Uninarok.World.UI
{
    /// <summary>
    /// O personagem sentado no canto da janela de skills (SPEC-0019 FR-8; PLAN-0019 4.8, D20-D22): uma segunda cópia de
    /// <see cref="UnitView"/>, longe do mapa e na camada do portrait, filmada por uma câmera própria que grava numa
    /// <see cref="RenderTexture"/> mostrada num <see cref="Image"/>. Só a cópia se mexe: o personagem do mapa, o modelo e a rede
    /// não são tocados. Câmera e textura existem só com a janela aberta; nada aloca por frame. Thread principal.
    /// </summary>
    public sealed class SkillWindowPortrait : IDisposable
    {
        /// <summary>A área do portrait em pixels de referência (a textura é essa área vezes a escala do painel).</summary>
        public const float AreaWidth = 56f, AreaHeight = 96f;
        /// <summary>Pixels de sprite por unidade do Unity (<c>RoSpriteRules.PixelsPerUnit</c>).</summary>
        public const float PixelsPerUnit = 70f;
        /// <summary>A posição da cópia no mundo: longe de qualquer mapa (D22).</summary>
        public const float FarY = -10000f;
        /// <summary>FR-8: o /doridori é um ciclo único de 0,3 s: esquerda 150 ms, direita 150 ms, depois reta.</summary>
        public const float DoridoriSeconds = 0.3f, DoridoriStepSeconds = 0.15f;

        // Câmera ortográfica (D36): 1 pixel do sprite = 1 pixel da interface, qualquer que seja a escala do painel (a textura cresce com
        // a escala; o tamanho ortográfico não). LookHeight põe os pés ~13 px acima da base da área; ShiftX (0,10 = 7 px) encosta à esquerda o corpo olhando a sudeste: sentado, o noviço mede ~56 px de largura (as pernas vão para a direita), a própria largura da área, e a ponta do pé fica no limite da direita.
        const float Pitch = 50f, Distance = 12f, LookHeight = 0.440f, ShiftX = 0.10f;
        static readonly Quaternion CameraRotation = Quaternion.Euler(Pitch, 0f, 0f);

        readonly UnitLoader _loader;
        readonly Material _material;
        readonly int _layer;

        GameObject _root;          // raiz longe do mapa: a cópia e a câmera
        UnitView _view;            // criado na primeira abertura e reaproveitado
        Camera _camera;            // só com a janela aberta
        RenderTexture _texture;    // idem
        Image _target;
        int _textureWidth, _textureHeight;
        readonly System.Collections.Generic.List<SpriteRenderer> _renderers = new System.Collections.Generic.List<SpriteRenderer>(32);
        UnitLook _look;
        bool _hasLook;
        float _doridoriElapsed = DoridoriSeconds;   // >= DoridoriSeconds: parado

        public SkillWindowPortrait(UnitLoader loader, Material unitMaterial, int layer)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _material = unitMaterial;
            _layer = layer;
        }

        public bool IsOpen => _camera != null;

        // ---- para os testes ----

        internal Camera Camera => _camera;
        internal RenderTexture Texture => _texture;
        internal UnitView View => _view;

        /// <summary>Cria a câmera e a <see cref="RenderTexture"/> e mostra o resultado em <paramref name="target"/>.</summary>
        public void Open(Image target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (IsOpen) Close();
            _target = target;

            EnsureView();
            _view.gameObject.SetActive(true);
            UnitSystem.Unregister(_view);   // o OnEnable registra no UnitSystem; só o portrait passa esta cópia
            if (_hasLook) _view.SetLook(in _look);

            var go = new GameObject("Skill Window Portrait Camera") { layer = _layer };
            go.transform.SetParent(_root.transform, false);
            go.transform.localRotation = CameraRotation;
            go.transform.localPosition = new Vector3(ShiftX, LookHeight, 0f) - go.transform.forward * Distance;
            _camera = go.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = AreaHeight * 0.5f / PixelsPerUnit;
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 150f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = 1 << _layer;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.depth = -50f;

            BuildTexture();
            _doridoriElapsed = DoridoriSeconds;   // abrir não vira a cabeça
            _view.HeadFacing = HeadFacing.Straight;
            Step(0f);
            KeepLayer();
        }

        /// <summary>Libera a câmera e a textura e desativa a cópia.</summary>
        public void Close()
        {
            if (_target != null) _target.image = null;
            _target = null;
            if (_camera != null)
            {
                _camera.targetTexture = null;
                Object.Destroy(_camera.gameObject);
                _camera = null;
            }
            ReleaseTexture();
            if (_view != null) _view.gameObject.SetActive(false);
        }

        /// <summary>A aparência do personagem próprio; vale já se a janela está fechada (a cópia a recebe ao abrir).</summary>
        public void SetLook(in UnitLook look)
        {
            _look = look;
            _hasLook = true;
            if (_view != null && IsOpen) _view.SetLook(in look);
        }

        /// <summary>Recomeça o giro de cabeça, só na cópia (D21).</summary>
        public void Doridori()
        {
            _doridoriElapsed = 0f;
            DoridoriCalls++;
        }

        /// <summary>Quantas vezes o giro foi pedido (só para os testes medirem se ele se repete).</summary>
        internal int DoridoriCalls { get; private set; }

        /// <summary>Anda a cópia e o giro de cabeça (tempo não escalado).</summary>
        public void Tick(float seconds)
        {
            if (!IsOpen) return;
            if (_doridoriElapsed < DoridoriSeconds) _doridoriElapsed += seconds;
            _view.HeadFacing = HeadFacingAt(_doridoriElapsed);
            Step(seconds);
            KeepLayer();
            if (!HasRightSize()) BuildTexture();
        }

        public void Dispose()
        {
            Close();
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _view = null;
        }

        // Esquerda nos primeiros 150 ms, direita nos 150 ms seguintes, reta depois.
        static HeadFacing HeadFacingAt(float elapsed)
        {
            if (elapsed >= DoridoriSeconds) return HeadFacing.Straight;
            return (int)(elapsed / DoridoriStepSeconds) % 2 == 0 ? HeadFacing.Left : HeadFacing.Right;
        }

        void EnsureView()
        {
            if (_view != null) return;
            _root = new GameObject("Skill Window Portrait") { layer = _layer };
            _root.transform.position = new Vector3(0f, FarY, 0f);
            _view = UnitView.Create(_loader, _material, _root.transform, "Portrait Unit");
            // As peças herdam a camada do objeto que as cria: a camada vai na raiz da cópia e no que o Create já fez, antes do primeiro SetLook.
            foreach (Transform t in _view.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = _layer;
            UnitSystem.Unregister(_view);
            _view.ShadowEnabled = false;
            _view.Facing = UninarokDirection.SouthEast;   // baixo e à direita na tela (captura 3.png)
            _view.Play(PcAnimation.Sit);
        }

        // O SpriteActor cria as camadas de desenho (Layer_n) na camada padrão, não na do pai: depois de cada carga elas voltam para a do
        // portrait. A lista é reaproveitada e só se escreve o que difere.
        void KeepLayer()
        {
            _view.GetComponentsInChildren(true, _renderers);
            for (int i = 0; i < _renderers.Count; i++)
            {
                GameObject go = _renderers[i].gameObject;
                if (go.layer != _layer) go.layer = _layer;
            }
        }

        void Step(float seconds) => UnitSystem.StepOne(_view, seconds, CameraRotation);

        // ---- textura ----

        // A escala do painel (UiRoot) multiplica a área de referência; antes de o elemento estar no painel vale 1.
        void WantedSize(out int width, out int height)
        {
            float scale = _target != null && _target.panel != null ? Mathf.Max(0.5f, _target.scaledPixelsPerPoint) : 1f;
            width = Mathf.Max(1, Mathf.CeilToInt(AreaWidth * scale));
            height = Mathf.Max(1, Mathf.CeilToInt(AreaHeight * scale));
        }

        bool HasRightSize()
        {
            WantedSize(out int w, out int h);
            return w == _textureWidth && h == _textureHeight;
        }

        void BuildTexture()
        {
            ReleaseTexture();
            WantedSize(out _textureWidth, out _textureHeight);
            _texture = new RenderTexture(_textureWidth, _textureHeight, 24, RenderTextureFormat.ARGB32) { name = "Skill Window Portrait", antiAliasing = 1, filterMode = FilterMode.Point };
            _texture.Create();
            _camera.targetTexture = _texture;
            _camera.aspect = (float)_textureWidth / _textureHeight;
            if (_target != null) _target.image = _texture;
        }

        void ReleaseTexture()
        {
            if (_texture == null) return;
            _texture.Release();
            Object.Destroy(_texture);
            _texture = null;
            _textureWidth = _textureHeight = 0;
        }
    }
}
