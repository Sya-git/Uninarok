using System;

namespace Uninarok.World
{
    /// <summary>
    /// Formatos dos valores de combate da janela Atributos, como no original (SPEC-0027 FR-9).
    /// Esqueleto da T2.6: a implementação entra na T2.7.
    /// </summary>
    public static class StatusFormat
    {
        // Provisório até a conferência visual (R3): a ordem de Matk1/Matk2 e a soma de Flee2/Mdef2
        // seguem o plano e podem mudar após comparar com o original.

        /// <summary>Par de valores no formato do original, por exemplo "12 + 45".</summary>
        public static string Pair(int left, int right) => left + " + " + right;

        /// <summary>Velocidade de ataque a partir do amotion do servidor: 200 - amotion / 10.</summary>
        public static int Aspd(int amotion) => 200 - amotion / 10;
    }
}
