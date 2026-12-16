using System;

namespace Uninarok.World
{
    /// <summary>Números e textos da janela de informações básicas (SPEC-0025 FR-4, FR-6; PLAN-0025 4.1).</summary>
    public static class BasicInfoFormat
    {
        /// <summary>Percentual arredondado para baixo, de 0 a 100; sem máximo, 0.</summary>
        public static int Percent(long value, long max) => throw new NotImplementedException();

        /// <summary>Abaixo de 25% do máximo; sem máximo, nunca.</summary>
        public static bool IsLow(long value, long max) => throw new NotImplementedException();

        /// <summary>Número com separador de milhar <c>.</c>, sem depender da cultura do sistema.</summary>
        public static string Thousands(long value) => throw new NotImplementedException();

        /// <summary>"atual / máximo" a partir dos pesos em décimos.</summary>
        public static string Weight(long weight, long max) => throw new NotImplementedException();
    }
}
