using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.Units;
using Object = UnityEngine.Object;

namespace Uninarok.Front
{
    // SPEC-0023 FR-9, FR-13; PLAN-0023 4.9. Os retratos da seleção e da criação, no padrão do SkillWindowPortrait: cópias de UnitView longe
    // do mapa, na camada do retrato e fora do UnitSystem, filmadas por uma única câmera ortográfica que grava todas as células numa só
    // RenderTexture. As células seguem a grade (5 colunas, da esquerda para a direita e de cima para baixo). Nada aloca por frame.
    public sealed class CharacterPortraits : IDisposable
    {
        // Célula em pixels da textura; 1 pixel de sprite = 1 pixel da textura.
        internal const int CellWidth = 112, CellHeight = 144;
        internal const float FarY = -20000f;   // longe do retrato da janela de habilidades (-10000)

        const int MaxColumns = CharacterGridModel.Columns;
        const float FootMargin = 16f;          // pés acima da base da célula, em pixels
        const float PixelsPerUnit = 70f;       // RoSpriteRules.PixelsPerUnit
        const float Pitch = 50f, Distance = 12f;
        static readonly Quaternion CameraRotation = Quaternion.Euler(Pitch, 0f, 0f);

        readonly UnitLoader _loader;           // a fonte de assets é de quem criou o carregador
        readonly Material _material;
        readonly int _layer;
        readonly int _columns, _rows;
        readonly UnitView[] _views;            // criada no primeiro Set da célula e reaproveitada
        readonly bool[] _shown;
        readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>(256);
        GameObject _root;                      // nulo depois do Dispose
        Camera _camera;
        RenderTexture _texture;

        public CharacterPortraits(UnitLoader loader, Material material, int layer, int cells)
        {
            if (cells <= 0) throw new ArgumentOutOfRangeException(nameof(cells));
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _material = material;
            _layer = layer;
            _columns = Mathf.Min(cells, MaxColumns);
            _rows = (cells + _columns - 1) / _columns;
            _views = new UnitView[cells];
            _shown = new bool[cells];

            _root = new GameObject("Character Portraits") { layer = layer };
            _root.transform.position = new Vector3(0f, FarY, 0f);
            _texture = new RenderTexture(_columns * CellWidth, _rows * CellHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "Character Portraits", antiAliasing = 1, filterMode = FilterMode.Point,
            };
            _texture.Create();
            BuildCamera();
        }

        public Texture Texture => _texture;

        // A área da célula na textura, em pixels, com a origem no canto superior esquerdo.
        internal Rect CellRect(int cell) => new Rect(cell % _columns * CellWidth, cell / _columns * CellHeight, CellWidth, CellHeight);

        internal Camera Camera => _camera;
        internal UnitView View(int cell) => _views[cell];

        // Trocar a aparência de uma célula ocupada mantém a anterior na tela até a nova carregar.
        public void Set(int cell, in UnitLook look, UninarokDirection facing)
        {
            if (_root == null) return;
            UnitView view = _views[cell];
            if (view == null) view = _views[cell] = CreateView(cell);
            _shown[cell] = true;
            view.Facing = facing;
            view.SetLook(in look);
        }

        // Esvazia a célula e solta os assets dela.
        public void Clear(int cell)
        {
            if (!_shown[cell]) return;
            _shown[cell] = false;
            _views[cell].Clear();
        }

        public void Tick(float deltaTime)
        {
            if (_root == null) return;
            for (int i = 0; i < _views.Length; i++)
                if (_shown[i]) UnitSystem.StepOne(_views[i], deltaTime, CameraRotation, false);
            KeepLayer();
        }

        public void Dispose()
        {
            if (_root == null) return;
            // O Clear solta os handles já; o OnDestroy só rodaria no fim do frame, talvez depois de a fonte ser descartada.
            for (int i = 0; i < _views.Length; i++) Clear(i);
            _camera.targetTexture = null;
            _camera.enabled = false;
            Object.Destroy(_root);
            _root = null;
            _camera = null;
            _texture.Release();
            Object.Destroy(_texture);
            _texture = null;
        }

        void BuildCamera()
        {
            var go = new GameObject("Character Portraits Camera") { layer = _layer };
            go.transform.SetParent(_root.transform, false);
            go.transform.localRotation = CameraRotation;
            go.transform.localPosition = -(CameraRotation * Vector3.forward) * Distance;
            _camera = go.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = _rows * CellHeight * 0.5f / PixelsPerUnit;
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 150f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = 1 << _layer;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.depth = -50f;
            _camera.targetTexture = _texture;
        }

        UnitView CreateView(int cell)
        {
            UnitView view = UnitView.Create(_loader, _material, _root.transform, "Portrait " + cell);
            UnitSystem.Unregister(view);   // o OnEnable registra no UnitSystem; só o retrato passa esta cópia
            view.ShadowEnabled = false;

            // Os pés no plano da câmera, no meio da base da célula.
            Rect rect = CellRect(cell);
            float x = rect.center.x - _columns * CellWidth * 0.5f;
            float y = _rows * CellHeight * 0.5f - rect.yMax + FootMargin;
            view.transform.localPosition = (Vector3.right * x + CameraRotation * Vector3.up * y) / PixelsPerUnit;

            foreach (Transform t in view.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = _layer;
            return view;
        }

        // O SpriteActor cria as camadas de desenho na camada padrão, não na do pai.
        void KeepLayer()
        {
            _root.GetComponentsInChildren(true, _renderers);
            for (int i = 0; i < _renderers.Count; i++)
            {
                GameObject go = _renderers[i].gameObject;
                if (go.layer != _layer) go.layer = _layer;
            }
        }
    }
}
