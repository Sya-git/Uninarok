using System.Collections;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.CameraRig;
using ImpulseEvent = Unity.Cinemachine.CinemachineImpulseManager.ImpulseEvent;

namespace Uninarok.Units.PlayTests
{
    // SPEC-0012 FR-14 (plano 4.15, D48, D55): a câmera do rig ouve o impulso do tremor. O rig sob teste é comparado com uma
    // câmera gêmea que não ouve canal nenhum (cada uma no seu canal de saída do Cinemachine). O relógio do impulso é fixado
    // por CinemachineCore.CurrentTimeOverride; o sinal e o canal são os dos assets do jogo.
    public class RoCameraShakeTests
    {
        const string PrefabPath = "Assets/Scripts/CameraRig/RoCameraRig.prefab";
        const string SignalPath = "Assets/Settings/Effects/EffectShake.asset";
        const string EffectSettingsPath = "Assets/Settings/Effects/EffectSettings.asset";
        const float Start = 100f;           // relógio do impulso no início de cada caso
        const float Step = 1f / 60f;        // quanto o relógio avança por quadro
        const float Tolerance = 1e-4f;

        NoiseSettings _signal;
        int _channel;
        RoCamera _shaken, _twin;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _signal = AssetDatabase.LoadAssetAtPath<NoiseSettings>(SignalPath);
            Assert.That(_signal, Is.Not.Null, SignalPath);
            // Por SerializedObject: este assembly não referencia Uninarok.Effects.
            var effects = AssetDatabase.LoadAssetAtPath<ScriptableObject>(EffectSettingsPath);
            Assert.That(effects, Is.Not.Null, EffectSettingsPath);
            _channel = new SerializedObject(effects).FindProperty("ShakeChannel").intValue;

            CinemachineImpulseManager.Instance.Clear();
            CinemachineCore.CurrentTimeOverride = Start;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            _shaken = Object.Instantiate(prefab).GetComponent<RoCamera>();
            _twin = Object.Instantiate(prefab).GetComponent<RoCamera>();
            _shaken.Brain.ChannelMask = OutputChannels.Default; // a máscara do prefab aceitaria também a câmera da gêmea
            _twin.Camera.OutputChannel = OutputChannels.Channel01;
            _twin.Brain.ChannelMask = OutputChannels.Channel01;
            var deaf = _twin.Camera.GetComponent<CinemachineImpulseListener>();
            if (deaf != null) deaf.ChannelMask = 0;
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CinemachineImpulseManager.Instance.Clear();
            CinemachineCore.CurrentTimeOverride = -1f;
            Object.Destroy(_shaken.gameObject);
            Object.Destroy(_twin.gameObject);
            yield return null;
        }

        [Test]
        public void Rig_ListensToTheShakeChannel_KeepingOnlyTheLargest()
        {
            var settings = ScriptableObject.CreateInstance<RoCameraSettings>();
            var created = RoCameraRig.Create(settings);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<RoCamera>();
            try
            {
                foreach (var rig in new[] { created, prefab })
                {
                    var listener = rig.Camera.GetComponent<CinemachineImpulseListener>();
                    Assert.That(listener, Is.Not.Null, rig.name);
                    Assert.That(listener.ChannelMask, Is.EqualTo(_channel), rig.name);
                    Assert.That(listener.SignalCombinationMode,
                        Is.EqualTo(CinemachineImpulseListener.SignalCombinationModes.UseLargest), rig.name);
                    Assert.That(listener.Gain, Is.EqualTo(1f), rig.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(created.gameObject);
                Object.DestroyImmediate(settings);
            }
        }

        [UnityTest]
        public IEnumerator Impulse_MovesTheCameraWithoutTurningIt_AndThePoseComesBack()
        {
            const int Frames = 30;
            const float Duration = Frames * Step + Step * 0.5f;
            Emit(Duration);
            // O alvo anda durante o tremor: o seguimento (D22, D30) não pode ver a correção da câmera.
            _shaken.Target += new Vector3(1.3f, 0.2f, -0.9f);
            _twin.Target += new Vector3(1.3f, 0.2f, -0.9f);

            float largest = 0f;
            for (int i = 1; i <= Frames; i++)
            {
                float now = Start + i * Step;
                CinemachineCore.CurrentTimeOverride = now;
                yield return null;
                float offset = Offset();
                Assert.That(offset, Is.EqualTo(SignalAt(now - Start)).Within(Tolerance), $"quadro {i}");
                AssertSameRotationAndTarget($"quadro {i}");
                largest = Mathf.Max(largest, offset);
            }
            Assert.That(largest, Is.GreaterThan(0.02f), "o impulso desloca a câmera");

            for (int i = Frames + 1; i <= Frames + 10; i++)
            {
                CinemachineCore.CurrentTimeOverride = Start + i * Step;
                yield return null;
                AssertSameRotationAndTarget($"depois, quadro {i}");
                AssertSame(_shaken.OutputCamera.transform.position, _twin.OutputCamera.transform.position, $"depois, quadro {i}");
            }
        }

        [UnityTest]
        public IEnumerator OverlappingImpulses_DoNotAddBeyondTheLargest()
        {
            Emit(1f);
            Emit(1f);       // o mesmo sinal no mesmo instante: somados dariam o dobro
            float largest = 0f;
            float lateStart = float.PositiveInfinity;
            for (int i = 1; i <= 30; i++)
            {
                float now = Start + i * Step;
                CinemachineCore.CurrentTimeOverride = now;
                if (i == 6)
                {
                    Emit(1f);   // um terceiro, defasado: vale o maior dos dois sinais, nunca a soma
                    lateStart = now;
                }
                yield return null;
                float expected = SignalAt(now - Start);
                if (now - lateStart > 0f) expected = Mathf.Max(expected, SignalAt(now - lateStart));
                float offset = Offset();
                Assert.That(offset, Is.EqualTo(expected).Within(Tolerance), $"quadro {i}");
                largest = Mathf.Max(largest, offset);
            }
            Assert.That(largest, Is.GreaterThan(0.02f), "o impulso desloca a câmera");
        }

        // Um impulso uniforme (sem atenuação por distância) a partir de agora, como o do ShakePart.
        void Emit(float seconds)
        {
            var manager = CinemachineImpulseManager.Instance;
            var e = manager.NewImpulseEvent();
            e.Envelope = new CinemachineImpulseManager.EnvelopeDefinition { SustainTime = seconds };
            e.SignalSource = _signal;
            e.Position = Vector3.zero;
            e.Radius = 9999999f;
            e.DirectionMode = ImpulseEvent.DirectionModes.Fixed;
            e.Channel = _channel;
            e.DissipationMode = ImpulseEvent.DissipationModes.LinearDecay;
            e.DissipationDistance = 0f;
            e.CustomDissipation = -1f;
            e.PropagationSpeed = float.MaxValue;
            manager.AddImpulseEvent(e);
        }

        float SignalAt(float time)
        {
            _signal.GetSignal(time, out var position, out _);
            return position.magnitude;
        }

        float Offset() => (_shaken.OutputCamera.transform.position - _twin.OutputCamera.transform.position).magnitude;

        void AssertSameRotationAndTarget(string when)
        {
            var a = _shaken.OutputCamera.transform.rotation;
            var b = _twin.OutputCamera.transform.rotation;
            Assert.That(a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w, Is.True, $"{when}: rotação {a:F7} != {b:F7}");
            AssertSame(_shaken.CameraTarget.position, _twin.CameraTarget.position, when);
        }

        // Bit a bit: o == de Vector3 tem tolerância.
        static void AssertSame(Vector3 a, Vector3 b, string when) =>
            Assert.That(a.x == b.x && a.y == b.y && a.z == b.z, Is.True, $"{when}: {a:F7} != {b:F7}");
    }
}
