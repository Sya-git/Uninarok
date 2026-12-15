using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Uninarok.UI.PlayTests
{
    // SPEC-0018 FR-1, FR-5 (PLAN-0018 5, 6): janelas abertas e paradas não geram lixo de memória por frame. Contam-se as
    // alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
    public class UiZeroAllocationPlayTests
    {
        const string FirstId = "test.uizeroalloc.first", SecondId = "test.uizeroalloc.second";
        const string KeyPrefix = "Uninarok.UI.Window.";
        const int WarmUpFrames = 60, Frames = 300;

        readonly List<Object> _created = new List<Object>();
        UiRoot _root;
        UiWindow _first, _second;

        [UnitySetUp]
        public IEnumerator SetUpRoot()
        {
            DeletePositions();
            var go = new GameObject("UI Root");
            go.SetActive(false);
            _created.Add(go);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = go.AddComponent<UiRoot>();
            var settings = ScriptableObject.CreateInstance<UiSettings>();
            _created.Add(settings);
            _root.settings = settings;
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            go.SetActive(true);
            yield return Wait(3);
        }

        [UnityTearDown]
        public IEnumerator TearDownRoot()
        {
            for (int i = _created.Count - 1; i >= 0; i--) Object.Destroy(_created[i]);
            _created.Clear();
            DeletePositions();
            yield return null;
        }

        static void DeletePositions()
        {
            PlayerPrefs.DeleteKey(KeyPrefix + FirstId);
            PlayerPrefs.DeleteKey(KeyPrefix + SecondId);
        }

        void OpenWindows()
        {
            _first = AddWindow(FirstId, new Vector2(20f, 20f));
            _first.ShowMinimize = true;
            _second = AddWindow(SecondId, new Vector2(60f, 60f)); // sobrepõe a primeira
            _root.Windows.Open(_first);
            _root.Windows.Open(_second);
        }

        UiWindow AddWindow(string id, Vector2 position)
        {
            var window = new UiWindow(id, id, _root.Skin);
            var body = new VisualElement();
            body.style.width = 120f;
            body.style.height = 60f;
            body.Add(new Label("conteúdo parado"));
            window.Content.Add(body);
            _root.Windows.Add(window, position);
            return window;
        }

        static IEnumerator Wait(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // O único trabalho por frame da base é o Update do UiRoot (plan 5).
        [UnityTest]
        public IEnumerator UiRoot_Update_WithOpenWindows_AllocatesNothing()
        {
            OpenWindows();
            yield return Wait(WarmUpFrames);

            var update = (Action)Delegate.CreateDelegate(typeof(Action), _root,
                typeof(UiRoot).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic));
            update();
            TestDelegate frames = () =>
            {
                for (int i = 0; i < Frames; i++) update();
            };

            // Controle: a medição enxerga uma alocação.
            Assert.That(() => { GC.KeepAlive(new byte[64]); }, UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory());
            Assert.That(frames, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        // O frame inteiro, com o layout e o desenho do painel. O editor aloca por conta própria (um tanto fixo por frame, com
        // picos em frames soltos), então a referência é o mesmo cenário sem janela nenhuma, e compara-se a mediana por frame,
        // que os picos não mexem.
        [UnityTest]
        public IEnumerator UiRoot_OpenIdleWindows_AddNoAllocationPerFrame()
        {
            var allocs = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc", Frames + 4,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame |
                ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
            try
            {
                var samples = new List<ProfilerRecorderSample>(Frames + 4);

                yield return Wait(WarmUpFrames);
                yield return Wait(Frames);
                long without = Median(allocs, samples);

                OpenWindows();
                yield return Wait(WarmUpFrames);
                yield return Wait(Frames);
                long open = Median(allocs, samples);

                Assert.IsTrue(_first.IsOpen && _second.IsOpen);
                Assert.Greater(_second.layout.width, 0f, "a janela está no painel");
                Debug.Log($"[UI] zero-allocation: median of {without} allocations per frame without windows, {open} with two open");
                Assert.LessOrEqual(open, without, "alocações por frame na main thread com as janelas abertas e paradas");
            }
            finally
            {
                allocs.Dispose();
            }
        }

        // Mediana do número de alocações dos últimos Frames frames completos (no marcador GC.Alloc, Count é a contagem).
        static long Median(ProfilerRecorder recorder, List<ProfilerRecorderSample> into)
        {
            into.Clear();
            recorder.CopyTo(into);
            Assert.GreaterOrEqual(into.Count, Frames, "amostras do profiler");
            var counts = new List<long>(Frames);
            for (int i = into.Count - Frames; i < into.Count; i++) counts.Add(into[i].Count);
            counts.Sort();
            return counts[Frames / 2];
        }
    }
}
