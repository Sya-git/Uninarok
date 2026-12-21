using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Map;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.Sprites;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.Tests
{
    // TASKS-0006 T13.2 (FR-15, PLAN-0006 4.13): o nível da água no SpriteActor da unidade, por célula.
    // Ignorados até a T13.4 (UnitWaterTint) ligar a lógica.
    public class UnitWaterTintTests
    {
        static readonly int WaterLevelId = Shader.PropertyToID("_WaterLevel");
        const float DefaultLevel = -1e6f;   // padrão do shader: sem água
        const float Tolerance = 1f;         // o padrão é -1e6; qualquer valor abaixo de -1e5 conta como "sem água"

        readonly List<Object> _owned = new List<Object>();
        MapSettings _map;
        SpriteActor _actor;
        MaterialPropertyBlock _read;

        [SetUp]
        public void SetUp()
        {
            _read = new MaterialPropertyBlock();

            // Mapa de 6 x 2 cubos com três planos lado a lado (grade 3 x 1): colunas 0-1, 2-3 e 4-5.
            var rsw = new RoRsw { VersionMajor = 2, VersionMinor = 6 };
            _map = RoMapSettingsBuilder.Build(rsw, 6, 2, 10f, "2.0", "1.2");
            _map.AssignWaterZones(3, 1, new[]
            {
                Zone(-2f), Zone(-0.7f), Zone(-3f),
            });

            _actor = NewActor(1);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _owned) if (o != null) Object.DestroyImmediate(o);
            _owned.Clear();
        }

        static MapWaterZone Zone(float level) => new MapWaterZone
        {
            Level = level, Type = 10, WaveHeight = 0.1f, WaveSpeed = 1f, WavePitch = 50f, AnimPeriod = 3,
        };

        T Own<T>(T o) where T : Object { _owned.Add(o); return o; }

        SpriteAnimation NewAnimation(int layers)
        {
            var tex = Own(new Texture2D(2, 2, TextureFormat.RGBA32, false));
            var sprite = Own(Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 10f));
            var anim = Own(ScriptableObject.CreateInstance<SpriteAnimation>());
            anim.Sprites = new[] { sprite };
            anim.PixelsPerUnit = 10f;
            anim.FileActionCount = 1;
            anim.ActionMap = new short[] { 0 };
            anim.Actions = new[] { new SpriteAnimation.ActionData { FirstFrame = 0, FrameCount = 1, FrameMs = 100f } };
            anim.Frames = new[] { new SpriteAnimation.FrameData { FirstLayer = 0, LayerCount = 1, EventId = -1 } };
            anim.Layers = new[] { new SpriteAnimation.LayerData { Slot = 0, ScaleX = 1f, ScaleY = 1f, Tint = new Color32(255, 255, 255, 255) } };
            anim.MaxLayers = layers;
            return anim;
        }

        SpriteActor NewActor(int layers)
        {
            var shader = Shader.Find("Uninarok/RoSprite");
            Assert.IsNotNull(shader, "Uninarok/RoSprite");
            var go = Own(new GameObject("unit water actor"));
            go.SetActive(false);
            var actor = go.AddComponent<SpriteActor>();
            actor.Data = NewAnimation(layers);
            actor.Material = Own(new Material(shader));
            go.SetActive(true);
            actor.Play(0, 0);
            return actor;
        }

        // O _WaterLevel que o renderer tem no seu block; o padrão do shader quando o block não o define.
        float LevelOf(SpriteActor actor, int layer = 0)
        {
            actor.LayerRenderers[layer].GetPropertyBlock(_read);
            return _read.HasFloat(WaterLevelId) ? _read.GetFloat(WaterLevelId) : DefaultLevel;
        }

        [Test, Ignore("pending T13.4")]
        public void ChangingCellBetweenPlanes_ChangesTheLevel()
        {
            UnitWaterTint.Update(_actor, _map, 0, 0);
            Assert.AreEqual(-2f, LevelOf(_actor), 1e-4f, "plane 0");

            UnitWaterTint.Update(_actor, _map, 2, 1);
            Assert.AreEqual(-0.7f, LevelOf(_actor), 1e-4f, "plane 1");

            UnitWaterTint.Update(_actor, _map, 5, 0);
            Assert.AreEqual(-3f, LevelOf(_actor), 1e-4f, "plane 2");
        }

        [Test, Ignore("pending T13.4")]
        public void EveryLayerRenderer_GetsTheLevel()
        {
            var two = NewActor(2);

            UnitWaterTint.Update(two, _map, 2, 0);

            Assert.AreEqual(2, two.LayerRenderers.Count);
            for (int i = 0; i < two.LayerRenderers.Count; i++)
                Assert.AreEqual(-0.7f, LevelOf(two, i), 1e-4f, "layer " + i);
        }

        [Test, Ignore("pending T13.4")]
        public void ACellWithoutAPlane_GoesBackToTheDefault()
        {
            UnitWaterTint.Update(_actor, _map, 0, 0);
            Assert.AreEqual(-2f, LevelOf(_actor), 1e-4f);

            // Mapa sem água (RSW < 1.3): nenhuma célula tem plano.
            var dry = RoMapSettingsBuilder.Build(new RoRsw { VersionMajor = 1, VersionMinor = 0 }, 6, 2, 10f, "1.7", "1.2");
            UnitWaterTint.Update(_actor, dry, 0, 0);

            Assert.Less(LevelOf(_actor), DefaultLevel + Tolerance, "no water: the level is the default (below any ground)");
        }

        [Test, Ignore("pending T13.4")]
        public void UpdatingTheLevel_DoesNotAllocate()
        {
            UnitWaterTint.Update(_actor, _map, 0, 0);   // aquece o block e os caminhos
            UnitWaterTint.Update(_actor, _map, 2, 0);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) UnitWaterTint.Update(_actor, _map, (i & 1) == 0 ? 0 : 5, 1);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.AreEqual(0, after - before, "bytes allocated by 100 updates");
        }

        [Test, Ignore("pending T13.4")]
        public void ACleanPalette_DoesNotEraseTheWaterLevel()
        {
            UnitWaterTint.Update(_actor, _map, 0, 0);
            var palette = Own(new Texture2D(256, 1, TextureFormat.RGBA32, false));

            SpritePalette.Apply(_actor, palette);
            SpritePalette.Clear(_actor);

            Assert.AreEqual(-2f, LevelOf(_actor), 1e-4f, "Clear does not call SetPropertyBlock(null) over the water level");
        }

        [Test, Ignore("pending T13.4")]
        public void ARendererCreatedLater_GetsTheLevel()
        {
            UnitWaterTint.Update(_actor, _map, 2, 0);
            Assert.AreEqual(1, _actor.LayerRenderers.Count);

            // A unidade passa a ter dados de duas camadas: EnsureRenderers cria o renderer novo.
            _actor.Data = NewAnimation(2);
            _actor.Play(0, 0);

            Assert.AreEqual(2, _actor.LayerRenderers.Count);
            Assert.AreEqual(-0.7f, LevelOf(_actor, 1), 1e-4f, "the new layer renderer");
        }
    }
}
