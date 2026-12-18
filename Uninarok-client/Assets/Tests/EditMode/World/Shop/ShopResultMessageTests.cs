using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0029 FR-8 (PLAN-0029 4.5): tabela de resultado -> id da mensagem do cliente (msgstringtable).
    [Ignore("pending T2.3")]
    public class ShopResultMessageTests
    {
        [TestCase((byte)0, 54)]     // sucesso
        [TestCase((byte)1, 55)]     // falta de zeny (ChatMessageIds.NotEnoughZeny)
        [TestCase((byte)2, 56)]     // peso acima do limite
        [TestCase((byte)3, 221)]    // itens demais, sem espaço
        [TestCase((byte)9, 3568)]   // acima do limite de quantidade
        [TestCase((byte)4, 57)]     // outro valor: falha na negociação
        [TestCase((byte)255, 57)]
        public void Buy_MapsResultToMessageId(byte result, int expected)
        {
            Assert.AreEqual(expected, ShopResultMessage.Id(false, result));
        }

        [TestCase((byte)0, 54)]
        [TestCase((byte)1, 57)]     // venda: falha genérica
        [TestCase((byte)2, 57)]
        [TestCase((byte)9, 57)]     // 9 só vale na compra
        [TestCase((byte)255, 57)]
        public void Sell_MapsResultToMessageId(byte result, int expected)
        {
            Assert.AreEqual(expected, ShopResultMessage.Id(true, result));
        }
    }
}
