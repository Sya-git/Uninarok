using System;

namespace Uninarok.World
{
    /// <summary>
    /// Formatos dos valores de combate da janela Atributos, como no original (SPEC-0027 FR-9).
    /// Esqueleto da T2.6: a implementação entra na T2.7.
    /// </summary>
    public static class StatusFormat
    {
        /// <summary>Par de valores no formato do original, por exemplo "12 + 45".</summary>
        public static string Pair(int left, int right) => throw new NotImplementedException("T2.7");

        /// <summary>Velocidade de ataque a partir do amotion do servidor: 200 - amotion / 10.</summary>
        public static int Aspd(int amotion) => throw new NotImplementedException("T2.7");
    }
}
