using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Uninarok.Effects.PlayTests
{
    // SPEC-0012 FR-3 (PLAN-0012 D64, D67): no jogo o laço do player recalcula os SortingGroup das unidades, então uma camada de
    // ordem alta dentro do grupo (a cabeça, 64 e 65) não passa na frente de um efeito: o grupo inteiro compara com a ordem 0 e a
    // fila do efeito (3100) vem depois da das unidades (3000). Sem dados: duas camadas de sprite num grupo e um quad de efeito
    // mais longe da câmera (pela distância ele viria antes).
    public class EffectOverUnitsPlayTests
    {
        const int Size = 32;
        GameObject _root;
        Camera _camera;
        RenderTexture _rt;
        EffectSettings _settings;
        EffectMaterials _materials;
        Texture2D _white;
        Material _spriteMaterial;
        Mesh _quad;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("EffectOverUnitsRoot");
            _white = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            _white.SetPixels32(px);
            _white.Apply();

            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.transform.SetParent(_root.transform, false);
            _camera.orthographic = true;
            _camera.orthographicSize = 1f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = _rt;

            _settings = ScriptableObject.CreateInstance<EffectSettings>();
            _settings.Shader = Shader.Find("Uninarok/RoEffect");
            _settings.PlaceholderTexture = _white;
            _materials = new EffectMaterials(_settings);
            _spriteMaterial = new Material(Shader.Find("Uninarok/RoSprite"));
        }

        [TearDown]
        public void TearDown()
        {
            _materials?.Dispose();
            if (_root != null) Object.Destroy(_root);
            if (_rt != null) { _camera.targetTexture = null; Object.Destroy(_rt); }
            Object.Destroy(_settings);
            Object.Destroy(_white);
            Object.Destroy(_spriteMaterial);
            if (_quad != null) Object.Destroy(_quad);
        }

        SpriteRenderer Layer(Transform parent, string name, int order, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Sprite.Create(_white, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 2f);   // 2 × 2 unidades
            r.sharedMaterial = _spriteMaterial;
            r.color = color;
            r.sortingOrder = order;
            return r;
        }

        void EffectQuad(Vector3 at, Color32 color)
        {
            var go = new GameObject("Effect");
            go.transform.SetParent(_root.transform, false);
            go.transform.position = at;
            _quad = new Mesh
            {
                vertices = new[] { new Vector3(-2, -2, 0), new Vector3(2, -2, 0), new Vector3(2, 2, 0), new Vector3(-2, 2, 0) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                colors32 = new[] { color, color, color, color },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            // SrcAlpha / OneMinusSrcAlpha (5 / 6), espaço do objeto, na fila depois das unidades.
            go.AddComponent<MeshRenderer>().sharedMaterial = _materials.Get(_white, 5, 6, EffectFacing.Ground, false);
        }

        Color32 Centre()
        {
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Color32 c = tex.GetPixel(Size / 2, Size / 2);
            Object.Destroy(tex);
            return c;
        }

        [UnityTest]
        public IEnumerator AHighOrderLayerOfAUnit_StaysUnderAnEffect_D67()
        {
            var unit = new GameObject("Unit");
            unit.transform.SetParent(_root.transform, false);
            unit.transform.position = new Vector3(0f, 0f, 5f);
            unit.AddComponent<SortingGroup>();
            var head = Layer(unit.transform, "Head", 65, Color.red);
            EffectQuad(new Vector3(0f, 0f, 6f), new Color32(0, 0, 255, 255));
            Assert.AreEqual(3100, _settings.AfterEntitiesQueue);

            yield return null;   // o laço do player recalcula os grupos
            var c = Centre();
            Assert.That(c.b, Is.GreaterThan(200), $"o efeito por cima da camada de ordem 65 (cor {c})");
            Assert.That(c.r, Is.LessThan(50), $"a camada da unidade fica embaixo (cor {c})");

            head.sortingOrder = 0;   // controle: a ordem interna não muda o resultado
            yield return null;
            Assert.That(Centre().b, Is.GreaterThan(200));
        }
    }
}
