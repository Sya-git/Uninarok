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
    // SPEC-0024 FR-8 (plano 4.9): EffectSystem.ShakeEnabled falso não emite impulso e cancela o ativo. O runtime é avançado à mão e o relógio do impulso é fixado por
    // CinemachineCore.CurrentTimeOverride: nada depende do tempo dos frames. Os eventos são lidos da lista privada do
    // CinemachineImpulseManager (não há API pública que os enumere), filtrados pelo sinal deste teste.
    public class ShakeGateTests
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

            root = new GameObject("ShakeGateTestsRoot");
            runtime = new EffectRuntime(EffectCatalog.Create(index, new Source { Asset = asset }), settings, root.transform, 4);
        }

        [TearDown]
        public void TearDown()
        {
            EffectSystem.ShakeEnabled = true;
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

        [Test]
        public void ShakeEnabledFalse_EmitsNoImpulse()
        {
            EffectSystem.ShakeEnabled = false;
            Play();
            runtime.Tick(Delay + 0.1f);
            runtime.Tick(0.2f);

            Assert.AreEqual(0, Events().Count);
        }

        [Test]
        public void ShakeEnabledTrue_EmitsTheImpulse()
        {
            Assert.IsTrue(EffectSystem.ShakeEnabled, "o padrão é ligado");
            Play();
            runtime.Tick(Delay + 0.1f);

            Assert.AreEqual(1, Events().Count);
        }

        [Test]
        public void ShakeDisabledDuringTheShake_CancelsTheActiveImpulse()
        {
            Play();
            runtime.Tick(Delay + 0.1f);
            var events = Events();
            Assert.AreEqual(1, events.Count);

            CinemachineCore.CurrentTimeOverride = Start + 0.2f;
            EffectSystem.ShakeEnabled = false;
            runtime.Tick(0.1f);

            Assert.AreEqual(0.2f, events[0].Envelope.Duration, 1e-3f);
        }
    }
}
