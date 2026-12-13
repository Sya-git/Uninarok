using System;

namespace Uninarok.Networking.Managers
{
    /// <summary>Embaralhamento do teclado de PIN (SPEC-0023 FR-7; plan 4.4).</summary>
    public static class PinScramble
    {
        /// <summary>table[j] = dígito mostrado no botão j (mesmo algoritmo de pincode.cpp).</summary>
        public static void Permutation(uint seed, Span<byte> table)
        {
            // Vazio até a T1.16.
        }
    }
}
