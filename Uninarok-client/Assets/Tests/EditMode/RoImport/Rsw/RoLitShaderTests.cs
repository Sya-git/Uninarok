using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Uninarok.RoImport.Tests
{
    // TASKS-0006 T10.1 (FR-8, plano 4.4, D21): o shader Uninarok/RoLit limita a luz como o cliente,
    // cor = albedo · min(1, ambiente + max(0, N·L) · sol) por canal. Um quad virado para o sol (N·L = 1) é renderizado por uma
    // câmera ortográfica numa textura 4 × 4 e lido de volta. Ambiente plano e sol definidos no teste; sem sombra nem neblina.
    public class RoLitShaderTests
    {
        const string ShaderName = "Uninarok/RoLit";
        const int Layer = 31;
        const int Size = 4;

        readonly List<Object> _owned = new List<Object>();
        Camera _camera;
        RenderTexture _target;
        Light _sun;
        Material _material;

        AmbientMode _ambientMode;
        Color _ambientLight;
        SphericalHarmonicsL2 _ambientProbe;
        Light _previousSun;
        bool _fog;
        readonly List<Light> _silenced = new List<Light>();

        [SetUp]
        public void SetUp()
        {
            // A cena do teste pode ter outras luzes (a cena padrão tem uma direcional); elas somariam como luzes adicionais.
            foreach (var other in Object.FindObjectsByType<Light>())
                if (other.enabled) { other.enabled = false; _silenced.Add(other); }

            _ambientMode = RenderSettings.ambientMode;
            _ambientLight = RenderSettings.ambientLight;
            _ambientProbe = RenderSettings.ambientProbe;
            _previousSun = RenderSettings.sun;
            _fog = RenderSettings.fog;
            RenderSettings.fog = false;

            var shader = Shader.Find(ShaderName);
            Assert.IsNotNull(shader, ShaderName);
            _material = Own(new Material(shader));

            // O quad do Unity fica no plano XY com a normal para -Z; o sol aponta para +Z, então N·L = 1.
            var quad = Own(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.layer = Layer;
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var sun = Own(new GameObject("test sun"));
            _sun = sun.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.intensity = 1f;
            _sun.shadows = LightShadows.None;
            RenderSettings.sun = _sun;

            var cam = Own(new GameObject("test camera"));
            _camera = cam.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 0.25f;
            _camera.transform.position = new Vector3(0f, 0f, -5f);
            _camera.cullingMask = 1 << Layer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _camera.enabled = false;
            _target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = _target;
        }

        [TearDown]
        public void TearDown()
        {
            if (_camera != null) _camera.targetTexture = null;
            if (_target != null) { _target.Release(); Object.DestroyImmediate(_target); }
            for (int i = _owned.Count - 1; i >= 0; i--)
                if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
            _owned.Clear();
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientLight = _ambientLight;
            RenderSettings.ambientProbe = _ambientProbe;
            RenderSettings.sun = _previousSun;
            RenderSettings.fog = _fog;
            foreach (var other in _silenced)
                if (other != null) other.enabled = true;
            _silenced.Clear();
        }

        T Own<T>(T o) where T : Object
        {
            _owned.Add(o);
            return o;
        }

        void Light(Color ambient, Color sun)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(ambient);
            RenderSettings.ambientProbe = probe;
            _sun.color = sun;
        }

        void Albedo(Color32 color)
        {
            var t = Own(new Texture2D(1, 1, TextureFormat.RGBA32, false));
            t.SetPixels32(new[] { color });
            t.Apply();
            _material.SetTexture("_BaseMap", t);
            _material.SetColor("_BaseColor", Color.white);
        }

        Color32 Render()
        {
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _target;
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            read.Apply();
            RenderTexture.active = previous;
            var pixel = read.GetPixels32()[Size * Size / 2 + Size / 2];
            Object.DestroyImmediate(read);
            return pixel;
        }

        static void AssertNear(int expected, byte actual, string what) =>
            Assert.That((int)actual, Is.InRange(expected - 3, expected + 3), what);

        [Test]
        public void TheShader_CompilesWithoutMessages()
        {
            var shader = Shader.Find(ShaderName);

            Assert.IsTrue(shader.isSupported);
            Assert.AreEqual(0, ShaderUtil.GetShaderMessageCount(shader), "nenhum erro ou aviso");
        }

        [Test]
        public void TheShadowAndDepthPasses_ArePresent([Values("ShadowCaster", "DepthOnly", "DepthNormals")] string pass)
        {
            Assert.GreaterOrEqual(_material.FindPass(pass), 0, pass);
        }

        // 0,3 + 0,5 = 0,8 por canal: abaixo de 1, a cor é albedo · soma (branco · 0,8 = 204).
        [Test]
        public void BelowOne_TheColourIsTheAlbedoTimesTheSum()
        {
            Albedo(new Color32(255, 255, 255, 255));
            Light(new Color(0.3f, 0.3f, 0.3f), new Color(0.5f, 0.5f, 0.5f));

            var p = Render();

            AssertNear(204, p.r, "r");
            AssertNear(204, p.g, "g");
            AssertNear(204, p.b, "b");
        }

        // 0,55 + 0,8 = 1,35 por canal: o URP Lit daria 128 · 1,35 ≈ 173; limitada, a cor é o albedo (128).
        [Test]
        public void AboveOne_TheColourIsTheAlbedo()
        {
            Albedo(new Color32(128, 128, 128, 255));
            Light(new Color(0.55f, 0.5f, 0.5f), new Color(0.8f, 0.8f, 0.8f));

            var p = Render();

            AssertNear(128, p.r, "r");
            AssertNear(128, p.g, "g");
            AssertNear(128, p.b, "b");
        }

        // O limite é por canal: só o vermelho passa de 1 (0,6 + 0,6), verde e azul ficam em 0,2 + 0,6 = 0,8.
        [Test]
        public void TheLimit_IsPerChannel()
        {
            Albedo(new Color32(200, 200, 200, 255));
            Light(new Color(0.6f, 0.2f, 0.2f), new Color(0.6f, 0.6f, 0.6f));

            var p = Render();

            AssertNear(200, p.r, "r limitado");
            AssertNear(160, p.g, "g = 200 · 0,8");
            AssertNear(160, p.b, "b = 200 · 0,8");
        }
    }
}
