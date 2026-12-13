using NUnit.Framework;
using Uninarok.Networking.Flow;

namespace Uninarok.Networking.Tests
{
    // SPEC-0023 FR-5; plan 4.1.
    public class LoginServerConfigTests
    {
        [Test]
        [Ignore("pending T1.2")]
        public void ValidJson_ReturnsHostAndPort()
        {
            bool ok = LoginServerConfig.TryParse("{\"host\":\"10.0.0.5\",\"port\":6901}", out string host, out ushort port);

            Assert.IsTrue(ok);
            Assert.AreEqual("10.0.0.5", host);
            Assert.AreEqual(6901, port);
        }

        // Arquivo ausente: não há conteúdo para ler, e quem chama usa o endereço serializado.
        [Test]
        [Ignore("pending T1.2")]
        public void MissingFile_NoContent_ReturnsFalse()
        {
            Assert.IsFalse(LoginServerConfig.TryParse(null, out _, out _));
            Assert.IsFalse(LoginServerConfig.TryParse(string.Empty, out _, out _));
        }

        [Test]
        [Ignore("pending T1.2")]
        public void InvalidJson_ReturnsFalseWithoutThrowing()
        {
            Assert.IsFalse(LoginServerConfig.TryParse("{\"host\":\"127.0.0.1\",", out _, out _));
            Assert.IsFalse(LoginServerConfig.TryParse("not json", out _, out _));
        }

        [Test]
        [Ignore("pending T1.2")]
        public void PortOutOfRange_ReturnsFalse()
        {
            foreach (int invalidPort in new[] { -1, 0, 65536, 72436 })
            {
                string json = "{\"host\":\"127.0.0.1\",\"port\":" + invalidPort + "}";
                Assert.IsFalse(LoginServerConfig.TryParse(json, out _, out _), "porta " + invalidPort);
            }
        }
    }
}
