using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.Map;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.MapLife;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Editor.Map;

namespace Uninarok.RoImport.Tests.Rsw
{
    // TASKS-0006 T14.2 (FR-25, FR-28, PLAN-0006 4.14, D29): o builder acrescenta a cada objeto do grupo Lights um Light pontual
    // com a cor e o alcance do marcador, sem sombra, em tempo real. A chave MapLampSwitch e o comando /lamps ficam para a T14.7.
    // Os casos sintéticos ficam ignorados até a T14.6; os de izlude (5 luzes) e iz_int (21) precisam da cena reconvertida.
    public class MapLampsTests
    {
        const string Pending = "pending T14.6";
        const float Eps = 1e-4f;
        RoMapTestBed _bed;

        [SetUp]
        public void SetUp() => _bed = new RoMapTestBed();

        [TearDown]
        public void TearDown() => _bed.Dispose();

        Transform ConvertLights(RoRsw rsw)
        {
            _bed.WriteSources(rsw);
            var result = _bed.Convert();
            Assert.AreEqual(RoStatus.Created, result.Status, result.Failure?.Message);
            var root = _bed.OpenScene();
            var lights = RoMapNames.FindGroup(root.transform, RoMapGroup.Lights);
            Assert.IsNotNull(lights);
            return lights;
        }

        static RoRsw SampleWithLamps()
        {
            var rsw = RoMapTestBed.Sample();
            rsw.Lights = new[]
            {
                new RoRswPointLight("torch", new Vector3(5, -10, 5), new Color(0.2f, 0.05f, 0f), 15f),
                new RoRswPointLight("lamp", new Vector3(-5, -8, 0), new Color(0.9f, 0.8f, 0.4f), 30f),
                new RoRswPointLight("candle", new Vector3(0, -3, -5), new Color(1f, 0.5f, 0.5f), 5f),
            };
            return rsw;
        }

        [Test, Ignore(Pending)]
        public void EveryLight_GetsOnePointLight_WithTheMarkersColourAndRange_FR25()
        {
            var rsw = SampleWithLamps();

            var lights = ConvertLights(rsw);

            Assert.AreEqual(rsw.Lights.Count, lights.childCount);
            for (int i = 0; i < lights.childCount; i++)
            {
                var t = lights.GetChild(i);
                var marker = t.GetComponent<MapLightMarker>();
                var lamps = t.GetComponents<Light>();
                Assert.AreEqual(1, lamps.Length, t.name + ": one Light");
                var lamp = lamps[0];
                Assert.AreEqual(LightType.Point, lamp.type, t.name);
                Assert.AreEqual(marker.color.r, lamp.color.r, Eps, t.name + " r");
                Assert.AreEqual(marker.color.g, lamp.color.g, Eps, t.name + " g");
                Assert.AreEqual(marker.color.b, lamp.color.b, Eps, t.name + " b");
                Assert.AreEqual(marker.range, lamp.range, Eps, t.name + " range in Unity units");
                Assert.AreEqual(RoLampRules.Intensity, lamp.intensity, Eps, t.name + " intensity");
            }
        }

        [Test, Ignore(Pending)]
        public void TheLamps_HaveNoShadows_AreRealtime_AndPerPixel_FR28()
        {
            var lights = ConvertLights(SampleWithLamps());

            foreach (var lamp in lights.Cast<Transform>().Select(t => t.GetComponent<Light>()))
            {
                Assert.IsNotNull(lamp);
                Assert.AreEqual(LightShadows.None, lamp.shadows, lamp.name);
                Assert.AreEqual(LightmapBakeType.Realtime, lamp.lightmapBakeType, lamp.name);
                Assert.AreEqual(LightRenderMode.ForcePixel, lamp.renderMode, lamp.name);
            }
        }

        [Test, Ignore(Pending)]
        public void TheMarker_KeepsItsParameters_AndTheLightSitsAtTheMarker_FR9()
        {
            var rsw = SampleWithLamps();

            var lights = ConvertLights(rsw);

            for (int i = 0; i < lights.childCount; i++)
            {
                var t = lights.GetChild(i);
                Assert.IsNotNull(t.GetComponent<MapLightMarker>(), t.name);
                Assert.AreEqual(rsw.Lights[i].Color, t.GetComponent<MapLightMarker>().color, t.name);
                Assert.AreSame(t.gameObject, t.GetComponent<Light>().gameObject, "the Light is on the marker's object");
            }
        }

        [Test, Ignore(Pending)]
        public void AMapWithNoLights_HasNoLightComponent_FR25()
        {
            var rsw = RoMapTestBed.Sample();
            rsw.Lights = new RoRswPointLight[0];

            var lights = ConvertLights(rsw);

            Assert.AreEqual(0, lights.childCount);
            Assert.AreEqual(0, lights.GetComponentsInChildren<Light>().Length);
        }

        // Mapas de referência do FR-25: izlude tem 5 luzes e iz_int tem 21. Precisa do RSW real e da cena reconvertida.
        [Test, Category("NeedsData"), Ignore(Pending)]
        public void TheConvertedReferenceMaps_HaveOneLightPerRswLight([Values("izlude", "iz_int")] string map)
        {
            Assert.IsTrue(RoRswReader.TryRead(RoPath.Parse(map + ".rsw"), RswTestData.MapBytes(map), out var rsw, out var reason), reason);
            string path = $"Assets/Scenes/Maps/{map}.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) Assert.Ignore($"{map} is not converted in this project");
            int expected = map == "izlude" ? 5 : 21;
            Assert.AreEqual(expected, rsw.Lights.Count, "the RSW has the lights the spec records");

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().Single();
            var lights = RoMapNames.FindGroup(root.transform, RoMapGroup.Lights);

            Assert.AreEqual(expected, lights.GetComponentsInChildren<Light>().Length, map);
        }
    }
}
