using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using ImpulseEvent = Unity.Cinemachine.CinemachineImpulseManager.ImpulseEvent;

namespace Uninarok.Effects.PlayTests
{
    // SPEC-0012 FR-14, FR-10 (plano 4.15): o tempo do tremor. O runtime é avançado à mão e o relógio do impulso é fixado por
    // CinemachineCore.CurrentTimeOverride: nada depende do tempo dos frames. Os eventos são lidos da lista privada do
    // CinemachineImpulseManager (não há API pública que os enumere), filtrados pelo sinal deste teste.
    public class EffectShakeTests
    {
        const string Key = "texture/effect/_imported/92/0.shake";
        const float Delay = 0.5f, Duration = 0.8f;      // segundos de efeito
        const float Start = 100f;                       // relógio do impulso no início de cada caso

        sealed class Source : IEffectAssetSource
        {
            public EffectAsset Asset;
            public void Load(EffectAssetRef r, Action<EffectAsset> done) => done(Asset);
            public void Release(EffectAssetRef r) { }
        }

        readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        EffectSettings settings;
        NoiseSettings signal;
        GameObject root;
        EffectRuntime runtime;

        T Track<T>(T o) where T : UnityEngine.Object
        {
            created.Add(o);
            return o;
        }

        [SetUp]
        public void SetUp()
        {
            CinemachineImpulseManager.Instance.Clear();
            CinemachineCore.CurrentTimeOverride = Start;

            signal = Track(ScriptableObject.CreateInstance<NoiseSettings>());
            settings = Track(ScriptableObject.CreateInstance<EffectSettings>());
            settings.Shader = Shader.Find("Uninarok/RoEffect");
            settings.ShakeSignal = signal;

            var asset = Track(ScriptableObject.CreateInstance<EffectAsset>());
            asset.Path = Key;
            asset.Kind = EffectKind.Shake;
            asset.Shake = new EffectShakeData { DelayMs = Delay * 1000f, DurationMs = Duration * 1000f };
            asset.Length = Delay + Duration;

            var index = Track(ScriptableObject.CreateInstance<EffectCatalogIndex>());
            index.Keys = new[] { Key };
            index.Assets = new[] { new EffectAssetRef { Guid = "g" } };
            index.SourceMissing = new bool[1];

            root = new GameObject("EffectShakeTestsRoot");
            runtime = new EffectRuntime(EffectCatalog.Create(index, new Source { Asset = asset }), settings, root.transform, 4);
        }

        [TearDown]
        public void TearDown()
        {
            runtime.Dispose();
            CinemachineImpulseManager.Instance.Clear();
            CinemachineCore.CurrentTimeOverride = -1f;
            UnityEngine.Object.DestroyImmediate(root);
            foreach (var o in created)
                if (o != null) UnityEngine.Object.DestroyImmediate(o);
            created.Clear();
        }

        EffectHandle Play() => runtime.Play(new EffectRef(0), Vector3.zero);

        List<ImpulseEvent> Events()
        {
            var field = typeof(CinemachineImpulseManager).GetField("m_ActiveEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "CinemachineImpulseManager.m_ActiveEvents mudou de nome");
            var all = (List<ImpulseEvent>)field.GetValue(CinemachineImpulseManager.Instance);
            return all == null ? new List<ImpulseEvent>() : all.FindAll(e => ReferenceEquals(e.SignalSource, signal));
        }

        [TestCase(1f)]
        [TestCase(2f)]
        [Ignore("pending T15.2")]
        public void Event_IsCreatedOnceAfterTheDelayWithTheDurationOfTheData(float speed)
        {
            var h = Play();
            runtime.SetSpeed(h, speed);

            runtime.Tick((Delay - 0.05f) / speed);
            Assert.AreEqual(0, Events().Count, "antes do atraso");

            runtime.Tick(0.1f / speed);
            var events = Events();
            Assert.AreEqual(1, events.Count, "depois do atraso");
            Assert.AreEqual(Duration / speed, events[0].Envelope.SustainTime, 1e-4f);
            Assert.AreEqual(0f, events[0].Envelope.AttackTime);
            Assert.AreEqual(0f, events[0].Envelope.DecayTime);
            Assert.AreEqual(settings.ShakeChannel, events[0].Channel);

            runtime.Tick(0.1f / speed);
            Assert.AreEqual(1, Events().Count, "um só evento por reprodução");
        }

        [Test]
        [Ignore("pending T15.2")]
        public void Stop_BeforeTheDelayCreatesNoEvent()
        {
            var h = Play();
            runtime.Tick(Delay - 0.1f);
            runtime.Stop(h);
            runtime.Tick(Delay);

            Assert.AreEqual(0, Events().Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        [Ignore("pending T15.2")]
        public void Stop_DuringTheShakeCancelsTheEvent(bool stopAll)
        {
            var h = Play();
            runtime.Tick(Delay + 0.1f);
            var events = Events();
            Assert.AreEqual(1, events.Count);

            CinemachineCore.CurrentTimeOverride = Start + 0.2f;
            if (stopAll) runtime.StopAll();
            else runtime.Stop(h);

            // Cancel(agora, true): o envelope acaba no instante da parada, sem decaimento.
            Assert.AreEqual(0.2f, events[0].Envelope.Duration, 1e-3f);
        }

        [Test]
        [Ignore("pending T15.2")]
        public void Shake_DoesNotAllocateAfterWarmUp()
        {
            float now = Start;
            TestDelegate cycle = () =>
            {
                Play();
                runtime.Tick(Delay + 0.1f);             // cria o evento
                runtime.Tick(Duration);                 // a instância termina
                now += Duration + 1f;
                CinemachineCore.CurrentTimeOverride = now;
                // O que o listener faz a cada frame: o evento vencido volta ao pool do Cinemachine.
                CinemachineImpulseManager.Instance.GetStrongestImpulseAt(Vector3.zero, false, settings.ShakeChannel, out _, out _);
            };
            for (int i = 0; i < 8; i++) cycle();        // os 4 slots e o pool de eventos

            Assert.That(cycle, Is.Not.AllocatingGCMemory());
        }
    }
}
