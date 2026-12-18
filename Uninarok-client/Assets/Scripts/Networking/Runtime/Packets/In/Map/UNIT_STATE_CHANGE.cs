using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x0229, 15 bytes. Opções da unidade (SPEC-0028 plan 4.8). Ainda sem lógica: implementado em T8.2.</summary>
    public readonly struct UNIT_STATE_CHANGE
    {
        public const int Size = 15;

        public readonly uint UnitId;
        public readonly ushort BodyState;
        public readonly ushort HealthState;
        public readonly int EffectState;
        public readonly byte Karma;

        public UNIT_STATE_CHANGE(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
