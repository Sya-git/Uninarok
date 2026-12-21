using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.RoImport.Core.MapLife;
using Object = UnityEngine.Object;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T14.2 (FR-26, PLAN-0006 4.14, D29): o Uninarok/RoSprite toma o tom das lâmpadas na posição do pivô da unidade,
    // sem nunca ficar mais claro que a textura. Um sprite de 1 x 1 pixel é desenhado por uma câmera ortográfica numa RT de
    // 1 x 1, com um Light pontual (como o do builder, T14.6) por perto. Ignorados até a T14.5.
    public class RoSpriteLampShaderTests
    {
        const string ShaderName = "Uninarok/RoSprite";
        const string Pending = "pending T14.5";
        const int Layer = 31;
        static readonly Color32 Pixel = new Color32(200, 160, 120, 255);

        readonly List<Object> _owned = new List<Object>();
        readonly List<Light> _silenced = new List<Light>();

        [SetUp]
        public void SetUp()
        {
            foreach (var other in Object.FindObjectsByType<Light>())
                if (other.enabled) { other.enabled = false; _silenced.Add(other); }
            Shader.SetGlobalFloat("_RoLampsOn", 1f);
        }

        [TearDown]
        public void TearDown()
        {
            RenderTexture.active = null;
            foreach (var o in _owned) if (o != null) Object.DestroyImmediate(o);
            _owned.Clear();
            foreach (var other in _silenced)
                if (other != null) other.enabled = true;
            _silenced.Clear();
        }

        T Own<T>(T o) where T : Object { _owned.Add(o); return o; }

        // Desenha o sprite com o pivô em spritePos e, se lamp != null, uma lâmpada pontual em lampPos; devolve o pixel.
        Color Render(Vector3 spritePos, Color? lampColor, Vector3 lampPos, float range = 3f)
        {
            var shader = Shader.Find(ShaderName);
            Assert.IsNotNull(shader, ShaderName);
            var mat = Own(new Material(shader));

            var tex = Own(new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            tex.SetPixels32(new[] { Pixel });
            tex.Apply();
            var sprite = Own(Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect));

            var go = Own(new GameObject("RoSpriteLampShaderTest") { layer = Layer });
            go.transform.position = spritePos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;

            GameObject lamp = null;
            if (lampColor.HasValue)
            {
                lamp = Own(new GameObject("RoSpriteLampShaderTestLamp"));
                lamp.transform.position = lampPos;
                var l = lamp.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = lampColor.Value;
                l.range = range;
                l.intensity = RoLampRules.Intensity;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.ForcePixel;
            }

            var cgo = Own(new GameObject("RoSpriteLampShaderTestCamera"));
            var cam = cgo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 0.5f;
            cam.aspect = 1f;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.enabled = false;
            cgo.transform.position = new Vector3(spritePos.x, spritePos.y, spritePos.z - 10f);
            var rt = Own(new RenderTexture(1, 1, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();

            var read = Own(new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true));
            RenderTexture.active = rt;
            read.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            read.Apply();
            RenderTexture.active = null;
            var c = read.GetPixel(0, 0);
            // O sprite e a câmera de uma chamada não podem aparecer na seguinte.
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(cgo);
            if (lamp != null) Object.DestroyImmediate(lamp);
            return c;
        }

        // Dentro do alcance o tom muda na direção da lâmpada; fora, o sprite volta ao que era.
        [Test, Ignore(Pending)]
        public void TheTone_ChangesInsideTheRange_AndComesBackOutside()
        {
            var lampColor = new Color(1f, 0.3f, 0f);
            var plain = Render(Vector3.zero, null, Vector3.zero);

            var inside = Render(Vector3.zero, lampColor, new Vector3(0f, 0f, -1f), 3f);
            var outside = Render(Vector3.zero, lampColor, new Vector3(0f, 0f, -1f), 0.5f);

            Assert.Greater(Mathf.Abs(inside.g - plain.g) + Mathf.Abs(inside.b - plain.b), 0.05f, "o tom muda dentro do alcance");
            Assert.Less(inside.b, plain.b, "a lâmpada alaranjada tira azul");
            Assert.AreEqual(plain.r, outside.r, 0.02f, "fora do alcance volta (r)");
            Assert.AreEqual(plain.g, outside.g, 0.02f, "fora do alcance volta (g)");
            Assert.AreEqual(plain.b, outside.b, 0.02f, "fora do alcance volta (b)");
        }

        // O tom nunca deixa o sprite mais claro que a textura, qualquer que seja a lâmpada (inclusive forte e branca).
        [Test, Ignore(Pending)]
        public void TheSprite_IsNeverBrighterThanTheTexture([Values(0.2f, 1f, 4f)] float strength)
        {
            var plain = Render(Vector3.zero, null, Vector3.zero);
            foreach (var color in new[] { Color.white, new Color(1f, 0.3f, 0f), new Color(0f, 0.2f, 1f) })
            {
                var lit = Render(Vector3.zero, color * strength, new Vector3(0f, 0f, -0.5f), 3f);

                Assert.LessOrEqual(lit.r, plain.r + 0.01f, $"r com {color}");
                Assert.LessOrEqual(lit.g, plain.g + 0.01f, $"g com {color}");
                Assert.LessOrEqual(lit.b, plain.b + 0.01f, $"b com {color}");
            }
        }

        // Andando: duas posições vizinhas dão tons vizinhos, sem degrau (a amostra é contínua no espaço, não por célula).
        [Test, Ignore(Pending)]
        public void WalkingAcrossTheRange_HasNoStep()
        {
            var lampColor = new Color(1f, 0.3f, 0f);
            const float step = 0.05f;
            Color previous = Render(new Vector3(-3f, 0f, 0f), lampColor, new Vector3(0f, 0f, -1f), 3f);
            float biggest = 0f;
            for (float x = -3f + step; x <= 3f; x += step)
            {
                var c = Render(new Vector3(x, 0f, 0f), lampColor, new Vector3(0f, 0f, -1f), 3f);
                biggest = Mathf.Max(biggest, Mathf.Abs(c.r - previous.r), Mathf.Abs(c.g - previous.g), Mathf.Abs(c.b - previous.b));
                previous = c;
            }

            Assert.Less(biggest, 0.06f, "a maior diferença entre posições vizinhas (0,05 unidade)");
        }

        // Desligada (_RoLampsOn = 0), o sprite é o de antes das lâmpadas.
        [Test, Ignore(Pending)]
        public void WhenOff_TheSpriteIsUnchanged()
        {
            var plain = Render(Vector3.zero, null, Vector3.zero);
            Shader.SetGlobalFloat("_RoLampsOn", 0f);
            try
            {
                var off = Render(Vector3.zero, new Color(1f, 0.3f, 0f), new Vector3(0f, 0f, -1f), 3f);

                Assert.AreEqual(plain.r, off.r, 0.02f);
                Assert.AreEqual(plain.g, off.g, 0.02f);
                Assert.AreEqual(plain.b, off.b, 0.02f);
            }
            finally
            {
                Shader.SetGlobalFloat("_RoLampsOn", 1f);
            }
        }
    }
}
