using Unity.Cinemachine;
using UnityEngine;
using ImpulseEvent = Unity.Cinemachine.CinemachineImpulseManager.ImpulseEvent;

namespace Uninarok.Effects
{
    /// <summary>
    /// Parte de um asset <see cref="EffectKind.Shake"/> (SPEC-0012 FR-14, plano 4.15): comprimento = atraso + duração, não
    /// desenha; passado o atraso, cria um evento de impulso do Cinemachine (um por ciclo). Parar durante o tremor cancela o
    /// evento. A força é a do sinal (D55). Sem alocação depois que o pool de eventos do Cinemachine aqueceu (FR-9).
    /// </summary>
    internal sealed class ShakePart : IEffectPart
    {
        // O mesmo "número grande" do impulso uniforme do Cinemachine: dentro do raio não há atenuação.
        const float UniformRadius = 9999999f;
        // Um envelope de duração 0 nunca expira no Cinemachine (o evento ficaria preso na lista ativa).
        const float MinSustainSeconds = 1e-4f;

        readonly EffectRuntime runtime;
        ImpulseEvent active;        // do pool do Cinemachine: só é nosso enquanto a janela não acabou
        float activeStart;
        int firedCycle;
        bool bound;

        public ShakePart(EffectRuntime runtime) { this.runtime = runtime; }

        public bool CanDraw => bound;

        public string Problem { get; private set; }

        public float Bind(EffectInstance instance)
        {
            bound = false;
            Problem = null;
            active = null;
            firedCycle = -1;
            var asset = instance.Asset;
            if (asset == null) { Problem = "has no asset"; return 0f; }
            if (runtime.Settings.ShakeSignal == null) { Problem = "has no shake signal in EffectSettings"; return 0f; }
            bound = true;
            return (asset.Shake.DelayMs + asset.Shake.DurationMs) / 1000f;
        }

        public void Tick(EffectInstance instance)
        {
            if (instance.Seeked)
            {
                Cancel();
                firedCycle = -1;
            }

            var shake = instance.Asset.Shake;
            // SPEC-0024 FR-8: com o tremor desligado nas opções não há impulso e o ativo é cortado; passado o atraso o ciclo
            // conta como disparado (religar no meio não faz tremer tarde).
            if (!EffectSystem.ShakeEnabled)
            {
                Cancel();
                if (instance.Age >= shake.DelayMs / 1000f) firedCycle = instance.Cycle;
                return;
            }

            if (firedCycle == instance.Cycle || instance.Age < shake.DelayMs / 1000f) return;

            // Segundos de efeito por segundo real; parado (preview em pausa), o tremor espera.
            float rate = runtime.TimeScale * instance.Speed;
            if (!(rate > 0f)) return;

            firedCycle = instance.Cycle;
            float seconds = shake.DurationMs / 1000f / rate;
            if (seconds > 0f) Emit(instance.Position, seconds);
        }

        public void Release(EffectInstance instance)
        {
            bound = false;
            Cancel();
        }

        void Emit(Vector3 position, float seconds)
        {
            var manager = CinemachineImpulseManager.Instance;
            var e = manager.NewImpulseEvent();      // reaproveitado: todo campo é preenchido
            e.StartTime = manager.CurrentTime;
            e.Envelope = new CinemachineImpulseManager.EnvelopeDefinition { SustainTime = seconds };
            e.SignalSource = runtime.Settings.ShakeSignal;
            e.Position = position;
            e.Radius = UniformRadius;
            e.DirectionMode = ImpulseEvent.DirectionModes.Fixed;
            e.Channel = runtime.Settings.ShakeChannel;
            e.DissipationMode = ImpulseEvent.DissipationModes.LinearDecay;
            e.DissipationDistance = 0f;
            e.CustomDissipation = -1f;
            e.PropagationSpeed = float.MaxValue;    // o evento expira junto com o envelope
            manager.AddImpulseEvent(e);
            active = e;
            activeStart = e.StartTime;
        }

        /// <summary>Corta o evento se a janela dele ainda não acabou; depois disso o objeto pode ser de outro tremor.</summary>
        void Cancel()
        {
            var e = active;
            active = null;
            if (e == null || e.StartTime != activeStart || e.SignalSource == null) return;
            float now = CinemachineImpulseManager.Instance.CurrentTime;
            if (now >= activeStart + e.Envelope.Duration) return;
            e.Cancel(now, true);
            if (e.Envelope.SustainTime < MinSustainSeconds) e.Envelope.SustainTime = MinSustainSeconds;
        }
    }
}
