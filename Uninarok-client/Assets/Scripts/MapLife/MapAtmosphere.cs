using System.Collections.Generic;

namespace Uninarok.MapLife
{
    /// <summary>Resultado de um pedido de efeito de clima (TASKS-0006 T17.3, FR-18).</summary>
    public enum WeatherRequestResult { Started, AlreadyActive, OneShot, Ignored }

    /// <summary>
    /// Estado puro do clima e da noite do mapa (plano §4.18, FR-18). Sem UnityEngine: quem cria as partículas
    /// reage ao resultado de <see cref="Request"/>. O servidor reenvia todos os ids ligados a cada @comando,
    /// então o pedido é idempotente; não existe pacote para desligar o clima, o fim é a troca de mapa (<see cref="Reset"/>).
    /// </summary>
    public sealed class MapAtmosphere
    {
        // Ids do efeito sobre o personagem (resultado T17.1 do plano): chuva 161, neve 162, sakura 163,
        // folhas 333, neblina 515, nuvens 233 e 516.
        public const int Rain = 161;
        public const int Snow = 162;
        public const int Sakura = 163;
        public const int Leaves = 333;
        public const int Fog = 515;
        public const int Clouds = 233;
        public const int CloudsDense = 516;

        public const int FireworkA = 297;
        public const int FireworkB = 299;
        public const int FireworkC = 301;

        static readonly HashSet<int> WeatherIds = new HashSet<int> { Rain, Snow, Sakura, Leaves, Fog, Clouds, CloudsDense };
        static readonly HashSet<int> OneShotIds = new HashSet<int> { FireworkA, FireworkB, FireworkC };

        readonly HashSet<int> active = new HashSet<int>();

        public bool Night { get; private set; }

        /// <summary>Registra o pedido: clima novo liga, repetido é <c>AlreadyActive</c>, fogo toca a cada pedido, o resto é ignorado.</summary>
        public WeatherRequestResult Request(int effectId)
        {
            if (OneShotIds.Contains(effectId)) return WeatherRequestResult.OneShot;
            if (!WeatherIds.Contains(effectId)) return WeatherRequestResult.Ignored;
            return active.Add(effectId) ? WeatherRequestResult.Started : WeatherRequestResult.AlreadyActive;
        }

        public bool IsActive(int effectId) => active.Contains(effectId);

        public int ActiveCount => active.Count;

        public void SetNight(bool night) => Night = night;

        /// <summary>Apaga clima e noite (chamado em <c>LeaveMap</c>).</summary>
        public void Reset()
        {
            active.Clear();
            Night = false;
        }
    }
}
