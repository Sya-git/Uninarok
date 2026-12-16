using System.Globalization;

namespace Uninarok.World
{
    /// <summary>Números e textos da janela de informações básicas (SPEC-0025 FR-4, FR-6; PLAN-0025 4.1).</summary>
    public static class BasicInfoFormat
    {
        /// <summary>Percentual arredondado para baixo, de 0 a 100; sem máximo, 0.</summary>
        public static int Percent(long value, long max)
        {
            if (max <= 0 || value <= 0) return 0;
            return value >= max ? 100 : (int)(value * 100 / max);
        }

        /// <summary>Abaixo de 25% do máximo; sem máximo, nunca.</summary>
        public static bool IsLow(long value, long max) => max > 0 && value * 4 < max;

        /// <summary>Número com separador de milhar <c>.</c>, sem depender da cultura do sistema.</summary>
        public static string Thousands(long value) =>
            value.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');

        /// <summary>"atual / máximo" a partir dos pesos em décimos.</summary>
        public static string Weight(long weight, long max) => $"{Thousands(weight / 10)} / {Thousands(max / 10)}";
    }
}
