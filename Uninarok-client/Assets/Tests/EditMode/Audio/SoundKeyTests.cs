using NUnit.Framework;

namespace Uninarok.Audio.Tests
{
    // T2.2: tests first for SoundKey / SoundKeyComparer (SPEC-0013 FR-3, FR-10). Enabled by T2.3.
    public class SoundKeyTests
    {
        const string Pending = "pending T2.3";

        // "monster_attack" in Korean, written with escapes so the file stays ASCII.
        const string Korean = "몬스터_공격";

        static void AssertEqual(string a, string b)
        {
            var c = SoundKey.Comparer;
            Assert.IsTrue(c.Equals(a, b), $"'{a}' should equal '{b}'");
            Assert.IsTrue(c.Equals(b, a), $"'{b}' should equal '{a}'");
            Assert.AreEqual(c.GetHashCode(a), c.GetHashCode(b), $"hash of '{a}' and '{b}'");
        }

        [Test, Ignore(Pending)]
        public void Equality_IgnoresCaseSlashAndWavExtension_FR3()
        {
            AssertEqual("poring_attack.wav", "PORING_ATTACK");
            AssertEqual("poring_attack.wav", @"\poring_attack.WAV");
            AssertEqual("PORING_ATTACK", @"\poring_attack.WAV");
        }

        [Test, Ignore(Pending)]
        public void Equality_BackslashFolderEqualsSlashFolder_FR3()
        {
            AssertEqual(@"effect\ef_fire.wav", "Effect/EF_FIRE");
            AssertEqual(@"effect\ef_fire", "Effect/EF_Fire.WAV");
        }

        [Test, Ignore(Pending)]
        public void Equality_DifferentNamesAreDifferent_FR3()
        {
            Assert.IsFalse(SoundKey.Comparer.Equals("poring_attack", "poring_attack2"));
            Assert.IsFalse(SoundKey.Comparer.Equals("effect/ef_fire", "ef_fire"));
        }

        [Test, Ignore(Pending)]
        public void KoreanName_RoundTrip_FR3()
        {
            AssertEqual(Korean + ".wav", @"\" + Korean + ".WAV");
            Assert.IsTrue(SoundKey.TryFromAssetPath("Assets/Audio/Effect/" + Korean + ".wav.asset", out var key));
            Assert.AreEqual("effect/" + Korean, key);
            AssertEqual(key, @"Effect\" + Korean + ".wav");
        }

        [Test, Ignore(Pending)]
        public void TryFromAssetPath_Root_FR3()
        {
            Assert.IsTrue(SoundKey.TryFromAssetPath("Assets/Audio/Poring_Attack.wav.asset", out var key));
            Assert.AreEqual("poring_attack", key);
        }

        [Test, Ignore(Pending)]
        public void TryFromAssetPath_SubFolder_FR3()
        {
            Assert.IsTrue(SoundKey.TryFromAssetPath("Assets/Audio/Effect/EF_Fire.wav.asset", out var key));
            Assert.AreEqual("effect/ef_fire", key);
        }

        [Test, Ignore(Pending)]
        public void TryFromAssetPath_Bgm_IsFalse_FR3()
        {
            Assert.IsFalse(SoundKey.TryFromAssetPath("Assets/Audio/BGM/01.wav.asset", out var key));
            Assert.IsNull(key);
        }

        [Test, Ignore(Pending)]
        public void TryFromAssetPath_OutsideRoot_IsFalse_FR3()
        {
            Assert.IsFalse(SoundKey.TryFromAssetPath("Assets/Other/EF_Fire.wav.asset", out var key));
            Assert.IsNull(key);
            Assert.IsFalse(SoundKey.TryFromAssetPath("Assets/AudioX/EF_Fire.wav.asset", out key));
        }
    }
}
