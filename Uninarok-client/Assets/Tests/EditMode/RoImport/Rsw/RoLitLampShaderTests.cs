using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.RoImport.Core.MapLife;

namespace Uninarok.RoImport.Tests
{
    // TASKS-0006 T14.2 (FR-25, FR-27, PLAN-0006 4.14, D29): as lâmpadas do mapa (Light pontual do URP) somam-se depois do limite
    // do sol no Uninarok/RoLit: cor = albedo · (min(1, ambiente + sol) + lâmpadas). Mesmo arranjo do RoLitShaderTests: um quad
    // (terreno) ou um cubo (modelo) virado para a câmera ortográfica, desenhado numa textura 4 × 4 e lido de volta.
    // Ignorados até a T14.4 (o RoLit ainda soma as luzes adicionais dentro do limite).
    public class RoLitLampShaderTests
    {
        const string ShaderName = "Uninarok/RoLit";
        const string LampsOn = "_RoLampsOn";
        const string Pending = "pending T14.4";
        const int Layer = 31;
        const int Size = 4;

        readonly List<Object> _owned = new List<Object>();
        readonly List<Light> _silenced = new List<Light>();
        Camera _camera;
        RenderTexture _target;
        Light _sun;
        Material _material;
        MeshRenderer _surface;

        UnityEngine.Rendering.AmbientMode _ambientMode;
        Color _ambientLight;
        SphericalHarmonicsL2 _ambientProbe;
        Light _previousSun;
        bool _fog;

        [SetUp]
        public void SetUp()
        {
            foreach (var other in Object.FindObjectsByType<Light>())
                if (other.enabled) { other.enabled = false; _silenced.Add(other); }

            _ambientMode = RenderSettings.ambientMode;
            _ambientLight = RenderSettings.ambientLight;
            _ambientProbe = RenderSettings.ambientProbe;
            _previousSun = RenderSettings.sun;
            _fog = RenderSettings.fog;
            RenderSettings.fog = false;
            Shader.SetGlobalFloat(LampsOn, 1f);

            var shader = Shader.Find(ShaderName);
            Assert.IsNotNull(shader, ShaderName);
            _material = Own(new Material(shader));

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
            Shader.SetGlobalFloat(LampsOn, 1f);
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

        // Terreno: quad no plano XY (normal para -Z, o sol aponta para +Z). Modelo: cubo cuja face de frente fica em z = -0,5.
        void Surface(PrimitiveType shape, Color32 albedo)
        {
            var go = Own(GameObject.CreatePrimitive(shape));
            go.layer = Layer;
            _surface = go.GetComponent<MeshRenderer>();
            _surface.sharedMaterial = _material;
            _surface.lightProbeUsage = LightProbeUsage.Off;
            _surface.shadowCastingMode = ShadowCastingMode.Off;
            _surface.receiveShadows = false;

            var t = Own(new Texture2D(1, 1, TextureFormat.RGBA32, false));
            t.SetPixels32(new[] { albedo });
            t.Apply();
            _material.SetTexture("_BaseMap", t);
            _material.SetColor("_BaseColor", Color.white);
        }

        void Environment(Color ambient, Color sun)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(ambient);
            RenderSettings.ambientProbe = probe;
            _sun.color = sun;
        }

        // Uma lâmpada como a do builder (T14.6): pontual, sem sombra, tempo real, com a intensidade de RoLampRules.
        Light Lamp(Vector3 position, float range, Color color)
        {
            var go = Own(new GameObject("test lamp"));
            go.transform.position = position;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = RoLampRules.Intensity;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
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

        // Sol e ambiente passam de 1 (1,35): sem lâmpada a cor é o albedo; a lâmpada soma por cima do limite (FR-25).
        [Test, Ignore(Pending)]
        public void ALamp_AddsAfterTheSunLimit_OnGroundInTheSun()
        {
            Surface(PrimitiveType.Quad, new Color32(100, 100, 100, 255));
            Environment(new Color(0.55f, 0.55f, 0.55f), new Color(0.8f, 0.8f, 0.8f));
            var before = Render();
            AssertNear(100, before.r, "sem lâmpada: o limite do sol, igual ao albedo");

            Lamp(new Vector3(0f, 0f, -1f), 3f, new Color(0.3f, 0.3f, 0.3f));
            var after = Render();

            Assert.Greater(after.r, before.r + 10, "a lâmpada clareia o chão que já estava no limite");
            Assert.Greater(after.g, before.g + 10);
            Assert.Greater(after.b, before.b + 10);
        }

        // A lâmpada tinge: só o vermelho da lâmpada soma, então o chão ao sol ganha vermelho e mantém verde e azul.
        [Test, Ignore(Pending)]
        public void ALampColour_ChangesTheColourOfTheGroundInTheSun()
        {
            Surface(PrimitiveType.Quad, new Color32(100, 100, 100, 255));
            Environment(new Color(0.55f, 0.55f, 0.55f), new Color(0.8f, 0.8f, 0.8f));

            Lamp(new Vector3(0f, 0f, -1f), 3f, new Color(0.4f, 0f, 0f));
            var p = Render();

            Assert.Greater(p.r, 110, "o vermelho da lâmpada soma");
            AssertNear(100, p.g, "verde sem lâmpada");
            AssertNear(100, p.b, "azul sem lâmpada");
        }

        // A sombra do sol só reduz o sol (FR-8): um objeto que só projeta sombra entre o sol e o chão deixa a lâmpada intacta.
        [Test, Ignore(Pending)]
        public void TheSunShadow_DoesNotReduceTheLamp()
        {
            Surface(PrimitiveType.Quad, new Color32(100, 100, 100, 255));
            _surface.receiveShadows = true;
            // Ambiente baixo e sol fraco: a soma fica abaixo de 1 e a sombra aparece no resultado.
            Environment(new Color(0.1f, 0.1f, 0.1f), new Color(0.5f, 0.5f, 0.5f));
            _sun.shadows = LightShadows.Hard;
            var blocker = Own(GameObject.CreatePrimitive(PrimitiveType.Quad));
            blocker.layer = Layer;
            blocker.transform.position = new Vector3(0f, 0f, -0.5f);
            blocker.transform.localScale = new Vector3(4f, 4f, 1f);
            var br = blocker.GetComponent<MeshRenderer>();
            br.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            Object.DestroyImmediate(blocker.GetComponent<Collider>());

            var shadowedNoLamp = Render();
            _sun.shadows = LightShadows.None;
            var litNoLamp = Render();
            Assert.Less(shadowedNoLamp.r, litNoLamp.r, "a sombra reduz o sol (pré-condição)");

            _sun.shadows = LightShadows.Hard;
            Lamp(new Vector3(0f, 0f, -1f), 3f, new Color(0.3f, 0.3f, 0.3f));
            var shadowedLamp = Render();
            _sun.shadows = LightShadows.None;
            var litLamp = Render();

            Assert.AreEqual(litLamp.r - litNoLamp.r, shadowedLamp.r - shadowedNoLamp.r, 3, "a parte da lâmpada é a mesma com e sem sombra do sol");
        }

        // Alcance: fora do alcance a lâmpada não soma; dentro, soma e cresce com a proximidade (posição).
        [Test, Ignore(Pending)]
        public void TheRange_AndThePosition_DecideTheContribution()
        {
            Surface(PrimitiveType.Quad, new Color32(100, 100, 100, 255));
            Environment(new Color(0.55f, 0.55f, 0.55f), new Color(0.8f, 0.8f, 0.8f));
            var lamp = Lamp(new Vector3(0f, 0f, -1f), 0.5f, new Color(0.3f, 0.3f, 0.3f));

            var outside = Render();
            AssertNear(100, outside.r, "a 1 de distância, com alcance 0,5: sem efeito");

            lamp.range = 3f;
            var far = Render();
            lamp.transform.position = new Vector3(0f, 0f, -0.3f);
            var near = Render();

            Assert.Greater(far.r, outside.r + 5, "dentro do alcance soma");
            Assert.Greater(near.r, far.r, "mais perto, mais forte");

            lamp.transform.position = new Vector3(5f, 0f, -0.3f);
            AssertNear(100, Render().r, "a lâmpada deslocada para o lado, fora do alcance horizontal, não soma");
        }

        // FR-27: o terreno (quad) e o modelo (cubo) usam o mesmo RoLit e recebem a lâmpada.
        [Test, Ignore(Pending)]
        public void TheGround_AndAModel_BothReceiveTheLamp([Values(PrimitiveType.Quad, PrimitiveType.Cube)] PrimitiveType shape)
        {
            Surface(shape, new Color32(100, 100, 100, 255));
            Environment(new Color(0.55f, 0.55f, 0.55f), new Color(0.8f, 0.8f, 0.8f));
            var before = Render();

            Lamp(new Vector3(0f, 0f, -1.5f), 3f, new Color(0.3f, 0.3f, 0.3f));
            var after = Render();

            Assert.Greater(after.r, before.r + 5, shape.ToString());
        }

        // Desligada (global _RoLampsOn = 0, ou sem a luz), o resultado é o de antes de haver lâmpadas.
        [Test, Ignore(Pending)]
        public void WhenOff_TheResultIsTheOneWithoutLamps()
        {
            Surface(PrimitiveType.Quad, new Color32(100, 100, 100, 255));
            Environment(new Color(0.3f, 0.3f, 0.3f), new Color(0.3f, 0.3f, 0.3f));
            var withoutLamp = Render();
            var lamp = Lamp(new Vector3(0f, 0f, -1f), 3f, new Color(0.3f, 0.3f, 0.3f));
            Assert.Greater(Render().r, withoutLamp.r, "ligada soma (pré-condição)");

            Shader.SetGlobalFloat(LampsOn, 0f);
            var offByGlobal = Render();
            Shader.SetGlobalFloat(LampsOn, 1f);
            lamp.enabled = false;
            var offByLight = Render();

            AssertNear(withoutLamp.r, offByGlobal.r, "_RoLampsOn = 0 (r)");
            AssertNear(withoutLamp.g, offByGlobal.g, "_RoLampsOn = 0 (g)");
            AssertNear(withoutLamp.b, offByGlobal.b, "_RoLampsOn = 0 (b)");
            AssertNear(withoutLamp.r, offByLight.r, "Light desligada");
        }
    }
}
