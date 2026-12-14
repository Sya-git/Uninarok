using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.World.UI.Chat;
using Uninarok.World.View;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022, critério de sucesso do §5 (PLAN-0022 5, 6; T7.7): a janela, os balões e as placas parados não geram lixo de
    // memória por frame. Cada caso é medido de duas formas, contando as alocações pelo marcador "GC.Alloc"
    // (GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity):
    // - o nosso código por frame (Update e LateUpdate do chat), chamado direto: nenhuma alocação em 300 chamadas;
    // - o frame inteiro, com o layout e o desenho do painel: o editor aloca por conta própria, então a mediana por frame é
    //   comparada com a do mesmo cenário sem o que se mede.
    public class ChatAllocationPlayTests : ChatPlayFixture
    {
        const int WarmUpFrames = 60, MeasuredFrames = 300;
        const int Units = 8;
        const uint FirstMonsterId = 3000001, FirstChatId = 501;

        Camera _camera;
        float _walked;
        int _step;
        // Mediana da última MeasureFrames.
        long _median;

        public override void Setup()
        {
            base.Setup();
            _camera = null;
            _walked = 0f;
            _step = 0;
        }

        // Só a cabeça é trocada (não há dados de cliente para o sprite). A câmera é a de produção, a Camera.main.
        protected override void ConfigureChat()
        {
            CreateCamera();
            SetMember(_chat, "Head", new UnitHead(HeadOf));
        }

        // Também antes da referência do frame inteiro: sem câmera o editor desenha, e aloca, de outro jeito.
        void CreateCamera()
        {
            if (_camera != null) return;

            _camera = Track(new GameObject("Camera")).AddComponent<Camera>();
            _camera.tag = "MainCamera";
            _camera.orthographic = true;
            _camera.orthographicSize = 5f;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
        }

        bool HeadOf(uint id, Camera camera, out Vector3 head)
        {
            head = new Vector3((int)(id % Units) - Units * 0.5f + _walked, 0f, 0f);
            return true;
        }

        // Vai e volta, sem sair da tela: todo balão e toda placa mudam de lugar a cada chamada.
        void Walk() => _walked = (++_step % 50) * 0.03f;

        // ---- medição ----

        static ProfilerRecorder StartRecorder() => ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc", MeasuredFrames + 4,
            ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame |
            ProfilerRecorderOptions.WrapAroundWhenCapacityReached);

        // Mediana do número de alocações por frame inteiro (no marcador GC.Alloc, Count é a contagem), que os picos soltos do
        // editor não mexem. `perFrame` roda uma vez por frame.
        IEnumerator MeasureFrames(ProfilerRecorder recorder, Action perFrame = null)
        {
            var samples = new List<ProfilerRecorderSample>(MeasuredFrames + 4);
            for (int i = 0; i < WarmUpFrames + MeasuredFrames; i++)
            {
                perFrame?.Invoke();
                yield return null;
            }

            recorder.CopyTo(samples);
            Assert.GreaterOrEqual(samples.Count, MeasuredFrames, "amostras do profiler");
            var counts = new List<long>(MeasuredFrames);
            for (int i = samples.Count - MeasuredFrames; i < samples.Count; i++) counts.Add(samples[i].Count);
            counts.Sort();
            _median = counts[MeasuredFrames / 2];
        }

        // Controle do frame inteiro: uma alocação a mais por frame aparece na mediana.
        IEnumerator AssertFramesSeeAnAllocation(ProfilerRecorder recorder, long idle)
        {
            yield return MeasureFrames(recorder, () => GC.KeepAlive(new byte[64]));
            Assert.Greater(_median, idle, "controle: a medição do frame enxerga uma alocação");
        }

        static Action PerFrame(Component target, string method) => (Action)Delegate.CreateDelegate(typeof(Action), target,
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        static void AssertNoAllocation(Action frame, string what)
        {
            frame();
            TestDelegate frames = () =>
            {
                for (int i = 0; i < MeasuredFrames; i++) frame();
            };

            // Controle: a medição enxerga uma alocação.
            Assert.That(() => { GC.KeepAlive(new byte[64]); }, Is.AllocatingGCMemory());
            Assert.That(frames, Is.Not.AllocatingGCMemory(), what);
        }

        static bool Shown(VisualElement element) => element.resolvedStyle.display != DisplayStyle.None;

        VisualElement[] InWorld(string className) =>
            _root.WorldLayer.Query(className: className).ToList().Where(Shown).ToArray();

        // ---- janela ----

        [UnityTest]
        public IEnumerator IdleWindow_AllocatesNothing()
        {
            var recorder = StartRecorder();
            try
            {
                CreateCamera();
                yield return InGame();
                yield return MeasureFrames(recorder);
                long without = _median;

                yield return AddChat();
                for (int i = 0; i < 40; i++) AddLine("linha " + i);
                yield return Frames(5);

                var chat = _chat;
                Action update = PerFrame(chat, "Update"), late = PerFrame(chat, "LateUpdate");
                Action emotes = PerFrame(chat.GetComponent<EmoteView>(), "LateUpdate");
                Action frame = () =>
                {
                    update();
                    late();
                    emotes();
                };

                // Nos dois modos do FR-33: no do Enter, sem foco; no sempre focado, o foco no campo (checado a cada frame).
                foreach (bool alwaysFocus in new[] { false, true })
                {
                    string mode = alwaysFocus ? "sempre focado" : "modo do Enter";
                    ((PlayerPrefsChatPrefs)GetMember(chat, "Prefs")).AlwaysFocus = alwaysFocus;
                    yield return Frames(5);
                    Assert.IsTrue(Shown(Window), "a janela está na tela");
                    Assert.Greater(Window.layout.width, 0f);
                    Assert.GreaterOrEqual(LineLabels.Count, 40);
                    Assert.AreEqual(alwaysFocus, HasFocus(MessageField), mode);

                    AssertNoAllocation(frame, "código por frame da janela, " + mode);

                    yield return MeasureFrames(recorder);
                    long idle = _median;
                    Debug.Log($"[Chat] zero-allocation, window ({mode}): median of {without} allocations per frame without " +
                              $"the chat, {idle} with it");
                    Assert.LessOrEqual(idle, without, "alocações por frame com a janela parada, " + mode);
                }

                yield return AssertFramesSeeAnAllocation(recorder, without);
            }
            finally
            {
                recorder.Dispose();
            }
        }

        // ---- balões ----

        [UnityTest]
        public IEnumerator IdleBalloons_OnlyMove_AndAllocateNothing()
        {
            SetSetting("BalloonSeconds", 600f);
            yield return InGameWithChat();
            SpawnPlayer();
            var recorder = StartRecorder();
            try
            {
                yield return MeasureFrames(recorder, Walk);
                long without = _median;

                for (uint i = 0; i < Units; i++)
                    _rig.Client.Deliver(new UNIT_MESSAGE(Hex(Le(FirstMonsterId + i) + Chars("fala " + i) + "00")));
                yield return Frames(5);

                VisualElement[] balloons = InWorld("chat-balloon");
                Assert.AreEqual(Units, balloons.Length, "balões na tela");

                Action late = PerFrame(_chat.GetComponent<BalloonsView>(), "LateUpdate");
                AssertNoAllocation(late, "balões no mesmo lugar");
                AssertNoAllocation(() =>
                {
                    Walk();
                    late();
                }, "balões andando");

                float before = balloons[0].worldBound.x;
                _walked += 1f;
                yield return Frames(5);
                Assert.AreNotEqual(before, balloons[0].worldBound.x, "o balão acompanha a unidade");

                yield return MeasureFrames(recorder, Walk);
                long idle = _median;
                Debug.Log($"[Chat] zero-allocation, balloons: median of {without} allocations per frame without them, " +
                          $"{idle} with {Units} moving");
                Assert.AreEqual(Units, InWorld("chat-balloon").Length);
                Assert.LessOrEqual(idle, without, "alocações por frame com os balões só andando");

                yield return AssertFramesSeeAnAllocation(recorder, without);
            }
            finally
            {
                recorder.Dispose();
            }
        }

        // ---- placas ----

        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        [UnityTest]
        public IEnumerator IdlePlates_OnlyMove_AndAllocateNothing()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            var recorder = StartRecorder();
            try
            {
                yield return MeasureFrames(recorder, Walk);
                long without = _median;

                // Uma sim, uma não, privada (com cadeado).
                for (uint i = 0; i < Units; i++)
                    _rig.Client.Deliver(new ROOM_ENTRY(Hex(Le(FirstMonsterId + i) + Le(FirstChatId + i) + Le16(20) + Le16(1) +
                                                           (i % 2 == 0 ? "00" : "01") + Chars("Sala " + i))));
                yield return Frames(5);

                VisualElement[] plates = InWorld("chat-room-plate");
                Assert.AreEqual(Units, plates.Length, "placas na tela");

                Action late = PerFrame(_chat.GetComponent<RoomPlatesView>(), "LateUpdate");
                AssertNoAllocation(late, "placas no mesmo lugar");
                AssertNoAllocation(() =>
                {
                    Walk();
                    late();
                }, "placas andando");

                float before = plates[0].worldBound.x;
                _walked += 1f;
                yield return Frames(5);
                Assert.AreNotEqual(before, plates[0].worldBound.x, "a placa acompanha o dono");

                yield return MeasureFrames(recorder, Walk);
                long idle = _median;
                Debug.Log($"[Chat] zero-allocation, room plates: median of {without} allocations per frame without them, " +
                          $"{idle} with {Units} moving");
                Assert.AreEqual(Units, InWorld("chat-room-plate").Length);
                Assert.LessOrEqual(idle, without, "alocações por frame com as placas só andando");

                yield return AssertFramesSeeAnAllocation(recorder, without);
            }
            finally
            {
                recorder.Dispose();
            }
        }
    }
}
