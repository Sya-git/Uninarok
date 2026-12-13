using NUnit.Framework;
using Uninarok.Networking.Managers;

namespace Uninarok.Networking.Tests
{
    // SPEC-0023 FR-7; plan 4.4.
    public class PinScrambleTests
    {
        // Vetores calculados fora do C#, reproduzindo pincode_decrypt (Hercules src/char/pincode.cpp):
        // tab = 0..9; para i de 1 a 9: seed = 0x881234 + seed * 0x3498 (unsigned de 32 bits, com estouro),
        // troca tab[i] com tab[seed % (i + 1)]. O servidor converte a posição j enviada no dígito tab[j].
        // O servidor sorteia a seed em 0..65534 (rnd() % 0xFFFF); 0xFFFFFFFF cobre o limite do tipo.
        [TestCase(0u, new byte[] { 3, 0, 6, 1, 9, 8, 4, 5, 2, 7 })]
        [TestCase(1234u, new byte[] { 9, 6, 5, 2, 7, 8, 0, 1, 4, 3 })]
        [TestCase(40000u, new byte[] { 6, 0, 2, 4, 9, 1, 8, 5, 3, 7 })]
        [TestCase(65534u, new byte[] { 5, 0, 9, 1, 7, 3, 4, 2, 6, 8 })]
        [TestCase(0xFFFFFFFFu, new byte[] { 5, 0, 2, 1, 7, 3, 4, 6, 9, 8 })]
        [Ignore("pending T1.16")]
        public void Permutation_SegueOAlgoritmoDoServidor(uint seed, byte[] expected)
        {
            // Lixo no buffer: a permutação não pode depender do conteúdo anterior.
            var table = new byte[] { 255, 255, 255, 255, 255, 255, 255, 255, 255, 255 };

            PinScramble.Permutation(seed, table);

            CollectionAssert.AreEqual(expected, table);
        }
    }
}
