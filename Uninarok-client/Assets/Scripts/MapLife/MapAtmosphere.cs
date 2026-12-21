using System;

namespace Uninarok.MapLife
{
    /// <summary>Resultado de um pedido de efeito de clima (TASKS-0006 T17.3, FR-18).</summary>
    public enum WeatherRequestResult { Started, AlreadyActive, OneShot, Ignored }

    /// <summary>Estado puro do clima e da noite do mapa (plano §4.18). Esqueleto da T17.2; a lógica vem na T17.3.</summary>
    public sealed class MapAtmosphere
    {
        public bool Night { get; private set; }

        public WeatherRequestResult Request(int effectId) => throw new NotImplementedException("T17.3");

        public bool IsActive(int effectId) => throw new NotImplementedException("T17.3");

        public int ActiveCount => throw new NotImplementedException("T17.3");

        public void SetNight(bool night) => throw new NotImplementedException("T17.3");

        /// <summary>Apaga clima e noite (chamado em <c>LeaveMap</c>).</summary>
        public void Reset() => throw new NotImplementedException("T17.3");
    }
}
