using NUnit.Framework;

namespace Uninarok.ClientData.Tests
{
    // SPEC-0021 FR-14, plano §4.1.
    public sealed class ClientTextTests
    {
        [Test, Ignore("pending T0.5")]
        public void ClientText_Format_PercentSD()
        {
            Assert.AreEqual("Poção Vermelha : 3 un", ClientText.Format("%s : %d un", "Poção Vermelha", 3));
            Assert.AreEqual(" - 5 obtido.", ClientText.Format(" - %d obtido.", 5));
            Assert.AreEqual("2x Maçã", ClientText.Format("%dx %s", 2, "Maçã"), "na ordem dos argumentos");
            Assert.AreEqual("Sem marcador", ClientText.Format("Sem marcador"));
        }
    }
}
