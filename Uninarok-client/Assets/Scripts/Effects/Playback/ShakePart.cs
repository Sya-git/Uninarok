using System;

namespace Uninarok.Effects
{
    /// <summary>
    /// Parte de um asset <see cref="EffectKind.Shake"/> (SPEC-0012 FR-14, plano 4.15): comprimento = atraso + duração, não
    /// desenha; passado o atraso, cria um evento de impulso do Cinemachine. Stub até a T15.2.
    /// </summary>
    internal sealed class ShakePart : IEffectPart
    {
        public bool CanDraw => throw new NotImplementedException("T15.2");

        public string Problem => throw new NotImplementedException("T15.2");

        public float Bind(EffectInstance instance) => throw new NotImplementedException("T15.2");

        public void Tick(EffectInstance instance) => throw new NotImplementedException("T15.2");

        public void Release(EffectInstance instance) => throw new NotImplementedException("T15.2");
    }
}
