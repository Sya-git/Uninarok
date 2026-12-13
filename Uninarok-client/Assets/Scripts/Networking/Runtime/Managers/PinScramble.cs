using System;

namespace Uninarok.Networking.Managers
{
    /// <summary>Embaralhamento do teclado de PIN (SPEC-0023 FR-7; plan 4.4).</summary>
    public static class PinScramble
    {
        // Constantes de pincode_defaults() no Hercules (baseSeed e multiplier).
        private const uint BaseSeed = 0x881234;
        private const uint Multiplier = 0x3498;
        private const int DigitCount = 10;

        /// <summary>table[j] = dígito mostrado no botão j (mesmo algoritmo de pincode.cpp).</summary>
        public static void Permutation(uint seed, Span<byte> table)
        {
            for (int i = 0; i < DigitCount; i++)
                table[i] = (byte)i;

            for (int i = 1; i < DigitCount; i++)
            {
                // O estouro em 32 bits faz parte do algoritmo do servidor.
                seed = unchecked(BaseSeed + seed * Multiplier);
                int pos = (int)(seed % (uint)(i + 1));
                (table[i], table[pos]) = (table[pos], table[i]);
            }
        }
    }
}
