using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Water;
using Object = UnityEngine.Object;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T13.2 (FR-15, PLAN-0006 4.13): a parte submersa do sprite é tingida pelo próprio Uninarok/RoSprite.
    // Um sprite de 1 x 2 pixels (o de baixo em y = -0,5, o de cima em y = +0,5 no mundo) é desenhado por uma câmera
    // ortográfica para uma RT de 1 x 2. Com _WaterLevel = 0 o pixel de baixo está submerso e o de cima não.
    // O caso da fila fica ignorado até a T13.5 (fila da água).
    public class RoSpriteWaterShaderTests
    {
        const string ShaderName = "Uninarok/RoSprite";
        const int Layer = 31;
        static readonly Color32 Pixel = new Color32(200, 160, 120, 128);

        readonly List<Object> _owned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            RenderTexture.active = null;
            foreach (var o in _owned) if (o != null) Object.DestroyImmediate(o);
            _owned.Clear();
        }

        T Own<T>(T o) where T : Object { _owned.Add(o); return o; }

        // Desenha o sprite com a água configurada (water == null: propriedades de água intocadas) e devolve [baixo, cima].
        Color[] Render(float? level, Color? tint, float? strength)
        {
            var shader = Shader.Find(ShaderName);
            Assert.IsNotNull(shader, ShaderName);
            var mat = Own(new Material(shader));
            if (level.HasValue) mat.SetFloat("_WaterLevel", level.Value);
            if (tint.HasValue) mat.SetColor("_WaterTint", tint.Value);
            if (strength.HasValue) mat.SetFloat("_WaterStrength", strength.Value);

            var tex = Own(new Texture2D(1, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            tex.SetPixels32(new[] { Pixel, Pixel });
            tex.Apply();
            var sprite = Own(Sprite.Create(tex, new Rect(0, 0, 1, 2), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect));

            var go = Own(new GameObject("RoSpriteWaterShaderTest") { layer = Layer });
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;

            var cgo = Own(new GameObject("RoSpriteWaterShaderTestCamera"));
            var cam = cgo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1f;
            cam.aspect = 0.5f;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.enabled = false;
            cgo.transform.position = new Vector3(0f, 0f, -10f);
            var rt = Own(new RenderTexture(1, 2, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();

            var read = Own(new Texture2D(1, 2, TextureFormat.RGBAFloat, false, true));
            RenderTexture.active = rt;
            read.ReadPixels(new Rect(0, 0, 1, 2), 0, 0);
            read.Apply();
            RenderTexture.active = null;
            // Os sprites de uma chamada não podem aparecer na seguinte (mesma camada e posição): senão o alfa dobra.
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(cgo);
            return new[] { read.GetPixel(0, 0), read.GetPixel(0, 1) };   // o pixel 0 da leitura é o de baixo
        }

        static void AssertColor(Color expected, Color actual, string message, float tolerance = 0.02f)
        {
            Assert.AreEqual(expected.r, actual.r, tolerance, message + " (r)");
            Assert.AreEqual(expected.g, actual.g, tolerance, message + " (g)");
            Assert.AreEqual(expected.b, actual.b, tolerance, message + " (b)");
            Assert.AreEqual(expected.a, actual.a, tolerance, message + " (a)");
        }

        [Test]
        public void TheShader_CompilesWithoutMessages()
        {
            var shader = Shader.Find(ShaderName);
            Assert.IsNotNull(shader, ShaderName);
            Assert.IsTrue(shader.isSupported);
            var messages = ShaderUtil.GetShaderMessages(shader);
            Assert.AreEqual(0, messages.Length, string.Join("; ", System.Linq.Enumerable.Select(messages, m => m.severity + ": " + m.message)));
            foreach (var p in new[] { "_WaterLevel", "_WaterTint", "_WaterStrength" })
                Assert.GreaterOrEqual(shader.FindPropertyIndex(p), 0, p);
        }

        [Test]
        public void AboveTheLevel_TheFragmentIsUnchanged()
        {
            var plain = Render(null, null, null)[1];

            var withWater = Render(0f, RoWaterRules.UnitTint, RoWaterRules.UnitTintStrength)[1];

            AssertColor(plain, withWater, "pixel above the water level");
        }

        [Test]
        public void BelowTheLevel_IsTintedByTheColorAndTheStrength()
        {
            var plain = Render(null, null, null)[0];
            var tint = RoWaterRules.UnitTint;
            float k = RoWaterRules.UnitTintStrength;

            var submerged = Render(0f, tint, k)[0];

            // rgb = lerp(rgb, rgb * tint, k); o fundo é transparente, então a mistura é linear em rgb.
            var expected = new Color(plain.r * Mathf.Lerp(1f, tint.r, k), plain.g * Mathf.Lerp(1f, tint.g, k),
                plain.b * Mathf.Lerp(1f, tint.b, k), plain.a);
            AssertColor(expected, submerged, "pixel below the water level");
            Assert.Less(submerged.r, plain.r, "the red of a blue tint goes down");
        }

        [Test]
        public void TheStrength_ScalesTheTint()
        {
            var plain = Render(null, null, null)[0];
            var tint = new Color(0f, 0f, 1f, 1f);

            var none = Render(0f, tint, 0f)[0];
            var full = Render(0f, tint, 1f)[0];

            AssertColor(plain, none, "strength 0 changes nothing");
            Assert.AreEqual(0f, full.r, 0.02f, "strength 1 keeps only the tint's channels");
            Assert.AreEqual(plain.b, full.b, 0.02f);
        }

        [Test]
        public void TheAlpha_IsTheSame_AndNothingIsCut()
        {
            var plain = Render(null, null, null);

            var withWater = Render(0f, RoWaterRules.UnitTint, RoWaterRules.UnitTintStrength);

            Assert.AreEqual(plain[0].a, withWater[0].a, 0.01f, "alpha below the level");
            Assert.AreEqual(plain[1].a, withWater[1].a, 0.01f, "alpha above the level");
            Assert.Greater(withWater[0].a, 0.3f, "the submerged part is still drawn (no clipping)");
        }

        [Test]
        public void TheDefaultLevel_ChangesNothing()
        {
            var plain = Render(null, null, null);

            // Cor e força acesas, mas _WaterLevel padrão (sem água): nada muda.
            var defaultLevel = Render(null, RoWaterRules.UnitTint, RoWaterRules.UnitTintStrength);

            AssertColor(plain[0], defaultLevel[0], "bottom pixel");
            AssertColor(plain[1], defaultLevel[1], "top pixel");
        }

        [Test, Ignore("pending T13.5")]
        public void TheWaterQueue_IsLowerThanTheSpriteQueue()
        {
            var spriteShader = Shader.Find(ShaderName);
            Assert.IsNotNull(spriteShader, ShaderName);
            var sprite = Own(new Material(spriteShader));

            var builder = typeof(Uninarok.RoImport.Editor.Water.RoWaterPrefabBuilder);
            var create = builder.GetMethod("CreateMaterial", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(create, "RoWaterPrefabBuilder.CreateMaterial");
            var water = Shader.Find(Uninarok.RoImport.Editor.Water.RoWaterPrefabBuilder.ShaderName);
            var frames = Own(new Texture2DArray(4, 4, RoWaterAnimation.FrameCount, TextureFormat.RGBA32, false, true));
            var key = new RoWaterMaterialKey(0, 0.2f, 2f, 50f, 3);
            var material = Own((Material)create.Invoke(null, new object[] { "test", 0, water, frames, key }));

            Assert.Less(material.renderQueue, sprite.renderQueue);
            Assert.AreEqual(2900, material.renderQueue);
        }
    }
}
