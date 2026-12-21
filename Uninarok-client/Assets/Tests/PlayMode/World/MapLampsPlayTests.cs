using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Uninarok.RoImport.Editor.Map;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0006 FR-28 (plano §4.14, §6): no mapa com mais lâmpadas do relatório (schg_dun01, 1138), nenhuma lâmpada some
    // ao mover a câmera e a parada não aloca por quadro. Sem o mapa convertido o teste se ignora; a conversão fica com o owner.
    [Category("NeedsData")]
    public sealed class MapLampsPlayTests
    {
        const string Map = "schg_dun01";
        const int ExpectedLamps = 1138;   // relatório docs/specs/0006-rsw-map-scene/evidence/life-survey-lamps.md
        const int WarmUpFrames = 20;
        const int MoveFrames = 10;
        const int AllocFrames = 60;

        static string ScenePath => $"Assets/Scenes/Maps/{Map}.unity";

        static int CountActiveLights(Transform lights)
        {
            int n = 0;
            foreach (Light l in lights.GetComponentsInChildren<Light>(true)) if (l.isActiveAndEnabled) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator Lamps_StayVisible_WhenCameraMoves_AndIdleAddsNoGcAllocation()
        {
            // Sem o mapa convertido o teste não tem o que medir: ignora, sem falhar.
            string fullPath = Path.Combine(Application.dataPath, "Scenes", "Maps", Map + ".unity");
            if (!File.Exists(fullPath)) Assert.Ignore("map not converted");

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 3; i++) yield return null;

            GameObject lightsGroup = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (RoMapNames.IsGroup(t.name, RoMapGroup.Lights)) { lightsGroup = t.gameObject; break; }
            }
            Assert.IsNotNull(lightsGroup, $"{Map}: grupo Lights");

            Transform lights = lightsGroup.transform;
            Assert.AreEqual(ExpectedLamps, lights.GetComponentsInChildren<Light>(true).Length,
                $"{Map}: quantidade de Light igual ao relatório (FR-28)");

            // A cena de mapa não traz câmera (ela é das unidades, em runtime): o teste cria a sua, sobre a primeira lâmpada.
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("MapLampsTestCamera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                cam.transform.position = lights.GetComponentInChildren<Light>(true).transform.position + new Vector3(0f, 30f, 0f);
                cam.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            }
            Assert.IsNotNull(cam, $"{Map}: câmera principal");

            for (int f = 0; f < WarmUpFrames; f++) yield return null;

            int before = CountActiveLights(lights);
            Vector3 start = cam.transform.position;
            for (int f = 0; f < MoveFrames; f++)
            {
                cam.transform.position = start + new Vector3(f * 2f, 0f, f * 2f);
                yield return null;
            }
            int after = CountActiveLights(lights);
            Assert.AreEqual(before, after, $"{Map}: nenhuma lâmpada some ao mover a câmera (FR-28)");

            // Parado, após aquecimento: GC.GetAllocatedBytesForCurrentThread por quadro tem de ser 0.
            long maxDelta = 0;
            for (int f = 0; f < AllocFrames; f++)
            {
                long a0 = GC.GetAllocatedBytesForCurrentThread();
                yield return null;
                long delta = GC.GetAllocatedBytesForCurrentThread() - a0;
                if (delta > maxDelta) maxDelta = delta;
            }
            Debug.Log($"[Lamps] {Map}: luzes ativas {before}, depois de mover {after}, alocação máxima por quadro {maxDelta} B");
            Assert.AreEqual(0, maxDelta, $"{Map}: alocação por quadro parado é 0 (FR-28)");
        }
    }
}
