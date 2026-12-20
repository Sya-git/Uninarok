using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.RoImport.Core.Water;
using Object = UnityEngine.Object;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.6 (FR-31): o shader Uninarok/RoWater. Renderiza um quad para uma RenderTexture linear, com um
    // Texture2DArray sintético de 32 quadros de cores distintas. O instante da GPU (_Time) não se fixa: um sonda
    // (RoWaterTimeProbe) lê o mesmo _TimeParameters.x no mesmo quadro e o teste compara com RoWaterAnimation.
    public class RoWaterShaderTests
    {
        const string ShaderName = "Uninarok/RoWater";
        const string ProbeName = "Hidden/Uninarok/Tests/RoWaterTimeProbe";
        const int Size = 32;

        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            RenderTexture.active = null;
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        T Track<T>(T o) where T : Object { _created.Add(o); return o; }

        static Shader Water() => Shader.Find(ShaderName);

        // Quadro n: R = (8n + 4) / 255, G = (255 - 8n) / 255, B = 0. R decodifica o índice.
        Texture2DArray FrameArray()
        {
            var arr = Track(new Texture2DArray(4, 4, RoWaterAnimation.FrameCount, TextureFormat.RGBA32, false, true));
            arr.wrapMode = TextureWrapMode.Repeat;
            arr.filterMode = FilterMode.Point;
            for (int n = 0; n < RoWaterAnimation.FrameCount; n++)
            {
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32((byte)(8 * n + 4), (byte)(255 - 8 * n), 0, 255);
                arr.SetPixels32(px, n);
            }
            arr.Apply(false, false);
            return arr;
        }

        Material WaterMaterial(Texture2DArray arr, int period, float height, float speed, float pitch, bool opaque)
        {
            var mat = Track(new Material(Water()));
            mat.SetTexture("_FrameArray", arr);
            mat.SetFloat("_AnimPeriod", period);
            mat.SetFloat("_WaveHeight", height);
            mat.SetFloat("_WaveSpeed", speed);
            mat.SetFloat("_WavePitch", pitch);
            mat.SetFloat("_Opacity", RoWaterRules.Opacity);
            mat.SetFloat("_Surface", opaque ? 0f : 1f);
            BaseShaderGUI.SetupMaterialBlendMode(mat);
            return mat;
        }

        // Um quad horizontal de (0,0) a (1,1), y = 0, virado para cima.
        Mesh Quad()
        {
            var m = Track(new Mesh());
            m.vertices = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 1) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateBounds();
            return m;
        }

        GameObject Draw(Mesh mesh, Material mat)
        {
            var go = Track(new GameObject("RoWaterShaderTest"));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        // Câmera ortográfica sobre os quads (de cima) para uma RT float linear; devolve os pixels.
        Texture2D Render(RenderTexture rt, Vector3 center, Color background)
        {
            var cgo = Track(new GameObject("RoWaterShaderTestCamera"));
            var cam = cgo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.targetTexture = rt;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.orthographicSize = 0.5f;
            cgo.transform.position = center + new Vector3(0f, 5f, 0f);
            cgo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.Render();
            var tex = Track(new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true));
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Object.DestroyImmediate(cgo);
            return tex;
        }

        // Um quad de água em x de 0 a 1 e a sonda ao lado, em x de 1 a 2, na mesma renderização (mesmo _Time).
        // Devolve a cor da água (centro do quad) e o tempo da GPU lido pela sonda.
        Color RenderWithTime(Material water, Color background, out float gpuTime, RenderTexture rt = null)
        {
            var probe = Shader.Find(ProbeName);
            Assert.IsNotNull(probe, "probe shader missing");
            Draw(Quad(), water);
            var probeGo = Draw(Quad(), Track(new Material(probe)));
            probeGo.transform.position = new Vector3(1f, 0f, 0f);
            rt = rt != null ? rt : NewRt(RenderTextureFormat.ARGBFloat, Size * 2, Size);
            var tex = Render(rt, new Vector3(1f, 0f, 0.5f), background);
            gpuTime = tex.GetPixel(Size + Size / 2, Size / 2).r;
            return tex.GetPixel(Size / 2, Size / 2);
        }

        Color RenderWater(Material water, Color background, bool addQuad = true)
        {
            if (addQuad) Draw(Quad(), water);
            var tex = Render(NewRt(RenderTextureFormat.ARGBFloat, Size, Size), new Vector3(0.5f, 0f, 0.5f), background);
            return tex.GetPixel(Size / 2, Size / 2);
        }

        RenderTexture NewRt(RenderTextureFormat format, int w, int h)
        {
            var rt = Track(new RenderTexture(w, h, 24, format, RenderTextureReadWrite.Linear));
            rt.Create();
            return rt;
        }

        static int DecodeFrame(Color c) => Mathf.RoundToInt((c.r * 255f - 4f) / 8f);

        [Test]
        public void TheShader_CompilesWithoutMessages()
        {
            var shader = Water();
            Assert.IsNotNull(shader, ShaderName);
            Assert.IsTrue(shader.isSupported);
            var messages = ShaderUtil.GetShaderMessages(shader);
            Assert.AreEqual(0, messages.Length, string.Join("; ", System.Linq.Enumerable.Select(messages, m => m.severity + ": " + m.message)));
        }

        [Test]
        public void TheShader_HasTheDocumentedProperties()
        {
            var shader = Water();
            foreach (var p in new[] { "_FrameArray", "_WaveHeight", "_WaveSpeed", "_WavePitch", "_AnimPeriod", "_Opacity", "_Surface" })
                Assert.GreaterOrEqual(shader.FindPropertyIndex(p), 0, p);
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(7)]
        [TestCase(45)]
        public void TheFrame_FollowsTheGpuTime(int period)
        {
            var mat = WaterMaterial(FrameArray(), period, 0f, 0f, 0f, opaque: true);

            var c = RenderWithTime(mat, Color.black, out float t);

            Assert.AreEqual(RoWaterAnimation.Frame(t, period), DecodeFrame(c), $"t={t} period={period}");
        }

        [Test]
        public void ARealWave_MovesTheQuadDown()
        {
            // Velocidade 0: ciclo 0, fase = -180 + pitch * (x + z). Com pitch 90 os cantos têm soma 0, 1, 1 e 2:
            // fase -180, -90, -90, 0 e deslocamento 0, -altura, -altura, 0. Vista de lado, o quad cobre y em [-altura, 0].
            const float height = 0.4f;
            var mat = WaterMaterial(FrameArray(), 1000000, height, 0f, 90f, opaque: true);
            mat.SetFloat("_Cull", 0f);
            Draw(Quad(), mat);
            var rt = NewRt(RenderTextureFormat.ARGBFloat, Size, Size);

            var cgo = Track(new GameObject("RoWaterShaderTestCamera"));
            var cam = cgo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cgo.transform.position = new Vector3(0.5f, -height / 2f, -5f);   // olha para +z, centrada na faixa [-altura, 0]
            cam.Render();
            var tex = Track(new Texture2D(Size, Size, TextureFormat.RGBAFloat, false, true));
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = null;

            // Frame 0 tem G = 1: os pixels acesos são os do quad. 32 px por unidade; a faixa tem 0,4 de altura (12,8 px).
            int lit = 0;
            for (int y = 0; y < Size; y++)
                if (tex.GetPixel(0, y).g > 0.5f) lit++;
            Assert.AreEqual(height * Size, lit, 2.5f, "lit rows at the left edge column");

            // sem onda, o quad visto de lado some (fica na borda da imagem, sem área)
            mat.SetFloat("_WaveHeight", 0f);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = null;
            int flat = 0;
            for (int y = 0; y < Size; y++)
                if (tex.GetPixel(0, y).g > 0.5f) flat++;
            Assert.LessOrEqual(flat, 1, "lit rows without a wave");
            Object.DestroyImmediate(cgo);
        }

        [Test]
        public void OpaqueTypes_ShowTheFrameColorUnblended()
        {
            var mat = WaterMaterial(FrameArray(), 1000000, 0f, 0f, 0f, opaque: true);   // período enorme: quadro 0
            var c = RenderWater(mat, new Color(1f, 1f, 1f, 1f));
            Assert.AreEqual(4f / 255f, c.r, 0.01f);
            Assert.AreEqual(1f, c.g, 0.01f);
            Assert.AreEqual(0f, c.b, 0.01f);
        }

        [Test]
        public void TransparentTypes_BlendWithTheConfiguredOpacity()
        {
            var mat = WaterMaterial(FrameArray(), 1000000, 0f, 0f, 0f, opaque: false);
            var bg = new Color(1f, 1f, 1f, 1f);
            var c = RenderWater(mat, bg);
            float a = RoWaterRules.Opacity;
            // quadro 0: (4/255, 1, 0) sobre branco
            Assert.AreEqual(a * (4f / 255f) + (1 - a) * bg.r, c.r, 0.01f);
            Assert.AreEqual(a * 1f + (1 - a) * bg.g, c.g, 0.01f);
            Assert.AreEqual((1 - a) * bg.b, c.b, 0.01f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheSun_DoesNotChangeTheResult(bool opaque)
        {
            var mat = WaterMaterial(FrameArray(), 1000000, 0f, 0f, 0f, opaque);
            var without = RenderWater(mat, Color.black);

            var lgo = Track(new GameObject("RoWaterShaderTestSun"));
            var light = lgo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 8f;
            light.color = Color.red;
            light.shadows = LightShadows.Soft;
            lgo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var with = RenderWater(mat, Color.black, addQuad: false);

            Assert.AreEqual(without.r, with.r, 0.005f);
            Assert.AreEqual(without.g, with.g, 0.005f);
            Assert.AreEqual(without.b, with.b, 0.005f);
        }
    }
}
