using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0006 FR-31 (plano §4.10): a água parada não aloca por quadro. Carrega cada cena de mapa com água, aponta uma câmera
    // para o renderer de "Water" e mede o "GC Allocated In Frame" (ProfilerRecorder) com a água ligada e desligada. As duas
    // condições se alternam em blocos curtos, para que ruído de fundo do editor (GUI, Profiler) caia nas duas por igual; a
    // comparação usa a mediana por quadro. O GPU e o CPU são só registro (a spec não fixa orçamento para a água).
    public sealed class WaterIdleAllocationPlayTests
    {
        const int WarmUpFrames = 20;
        const int BlockFrames = 30;
        const int Blocks = 4;           // por condição: 4 x 30 = 120 quadros medidos com e sem água
        const int GpuWidth = 1920;
        const int GpuHeight = 1080;

        public static IEnumerable<string> Maps() => new[] { "izlude", "prontera", "prt_fild08" };

        readonly List<Object> _created = new List<Object>();
        int _vSync;
        int _targetFrameRate;

        [SetUp]
        public void SetUpFrameRate()
        {
            // Sem vsync o tempo de main thread e de GPU deixa de ficar preso aos 16,6 ms do monitor.
            _vSync = QualitySettings.vSyncCount;
            _targetFrameRate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        [TearDown]
        public void TearDownProbe()
        {
            QualitySettings.vSyncCount = _vSync;
            Application.targetFrameRate = _targetFrameRate;
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        static double Median(List<long> values)
        {
            var s = values.OrderBy(v => v).ToList();
            return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2.0;
        }

        // Controle: uma alocação deliberada num quadro é vista pelo recorder.
        [UnityTest]
        public IEnumerator Control_DeliberateAllocation_IsSeenByRecorder()
        {
            using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                for (int i = 0; i < 5; i++) yield return null;
                long baseline = long.MaxValue;
                for (int i = 0; i < 10; i++) { baseline = Math.Min(baseline, gc.LastValue); yield return null; }

                long seen = 0;
                for (int i = 0; i < 5; i++)
                {
                    GC.KeepAlive(new byte[64 * 1024]);
                    yield return null;
                    seen = Math.Max(seen, gc.LastValue);
                }
                Debug.Log($"[Water] controle: base {baseline} B, com alocação deliberada {seen} B");
                Assert.Greater(seen, baseline + 32 * 1024, "controle: a medição enxerga uma alocação de 64 KiB");
            }
        }

        [UnityTest]
        public IEnumerator IdleWater_AddsNoGcAllocationPerFrame([ValueSource(nameof(Maps))] string map)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/Scenes/Maps/{map}.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 3; i++) yield return null;

            GameObject water = GameObject.Find("Water");
            Assert.IsNotNull(water, $"{map}: instância Water");
            var renderer = water.GetComponentInChildren<MeshRenderer>();
            Assert.IsNotNull(renderer, $"{map}: renderer da água");
            Bounds b = renderer.bounds;
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;

            // Câmera própria sobre a água, em RenderTexture 1920x1080 (independe do tamanho do Game View).
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.enabled = false;
            var camGo = new GameObject("WaterProbeCamera");
            _created.Add(camGo);
            var probe = camGo.AddComponent<Camera>();
            var rt = new RenderTexture(GpuWidth, GpuHeight, 24);
            _created.Add(rt);
            probe.targetTexture = rt;
            probe.farClipPlane = 5000f;
            float r = Mathf.Max(b.extents.x, b.extents.z);
            probe.transform.position = b.center + new Vector3(0f, r * 0.6f + 50f, -r * 0.3f);
            probe.transform.LookAt(b.center);

            for (int f = 0; f < WarmUpFrames; f++) yield return null;

            var withGc = new List<long>(); var withoutGc = new List<long>();
            var withGpu = new List<double>(); var withoutGpu = new List<double>();
            var withMain = new List<double>(); var withoutMain = new List<double>();

            using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            using (var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1))
            using (var gpu = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time", 1))
            {
                bool gpuOk = gpu.Valid;
                for (int block = 0; block < Blocks * 2; block++)
                {
                    bool on = block % 2 == 0;
                    water.SetActive(on);
                    yield return null; yield return null;   // descarta o quadro da troca
                    for (int f = 0; f < BlockFrames; f++)
                    {
                        yield return null;
                        (on ? withGc : withoutGc).Add(gc.LastValue);
                        (on ? withMain : withoutMain).Add(main.LastValue / 1e6);
                        if (gpuOk && gpu.LastValue > 0) (on ? withGpu : withoutGpu).Add(gpu.LastValue / 1e6);
                    }
                }
                water.SetActive(true);

                double medOn = Median(withGc), medOff = Median(withoutGc);
                Debug.Log($"[Water] {map} quads={(int)mesh.GetIndexCount(0) / 6}"
                    + $" GC mediana B/quadro: com água {medOn}, sem água {medOff}; média: com {withGc.Average():F1}, sem {withoutGc.Average():F1}; máx: com {withGc.Max()}, sem {withoutGc.Max()}"
                    + $" | main thread ms: com {withMain.Average():F2}, sem {withoutMain.Average():F2}"
                    + (withGpu.Count > 0 && withoutGpu.Count > 0
                        ? $" | GPU ms: com {withGpu.Average():F2}, sem {withoutGpu.Average():F2} (n {withGpu.Count}/{withoutGpu.Count})"
                        : " | GPU ms: indisponível neste editor"));

                Assert.LessOrEqual(medOn, medOff, $"{map}: a água parada não adiciona alocação por quadro (FR-31)");
            }
        }
    }
}
