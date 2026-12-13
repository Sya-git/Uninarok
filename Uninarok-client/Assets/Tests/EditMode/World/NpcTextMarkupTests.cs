using System.Collections.Generic;
using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0028 FR-3; PLAN-0028 4.4 e 6. Formatos das tags: Hercules (npc/dev/test.txt, 20220406).
    [Ignore("pending T2.3")]
    public class NpcTextMarkupTests
    {
        private readonly List<uint> _asked = new List<uint>();

        [SetUp]
        public void SetUp() => _asked.Clear();

        private string Strip(string text) => NpcTextMarkup.StripLinks(text, id =>
        {
            _asked.Add(id);
            return "item" + id;
        });

        [TestCase("")]
        [TestCase("Olá, ^FF0000aventureiro^000000!\n2 < 3 > 1")]
        public void StripLinks_WithoutTags_ReturnsSameText(string text)
        {
            Assert.That(Strip(text), Is.EqualTo(text));
        }

        [TestCase("<ITEM>Apple<INFO>512</INFO></ITEM>", "Apple")]
        [TestCase("<ITEMLINK>Apple<INFO>512</INFO></ITEMLINK>", "Apple")]
        [TestCase("<NAVI>[Hat Maker]<INFO>izlude,131,148,</INFO></NAVI>", "[Hat Maker]")]
        [TestCase("<NAVI>Some Monster<INFO>PORING,0,0,3,-222</INFO></NAVI>", "Some Monster")]
        [TestCase("<URL>Herc<INFO>https://herc.ws/,800,600</INFO></URL>", "Herc")]
        [TestCase("<TIPBOX>Some tip<INFO>1</INFO></TIPBOX>", "Some tip")]
        public void StripLinks_TagWithInfo_KeepsOnlyTheName(string text, string expected)
        {
            Assert.That(Strip(text), Is.EqualTo(expected));
            Assert.That(_asked, Is.Empty);
        }

        [Test]
        public void StripLinks_SeveralTags_KeepsTextAndColorsAround()
        {
            string result = Strip("Traga ^0000FF<ITEM>Apple<INFO>512</INFO></ITEM>^000000 a " +
                                  "<NAVI>Ana<INFO>prontera,1,2,</INFO></NAVI>.");

            Assert.That(result, Is.EqualTo("Traga ^0000FFApple^000000 a Ana."));
        }

        // Depois de 5 caracteres de posição e 1 marcador vem o id em base62 (0-9a-zA-Z), até o sufixo ou o fim.
        [TestCase("<ITEML>000000eF&00'00)00)00)00)00</ITEML>", 909u)]
        [TestCase("<ITEML>000481zO&0g'00)00)00)00)00</ITEML>", 2220u)]
        [TestCase("<ITEML>000021jn%0a&00'02)12y)19C)00)1ei+2R,00-01+01,00-0a</ITEML>", 1201u)]
        [TestCase("<ITEML>000000eF</ITEML>", 909u)]
        public void StripLinks_ItemL_UsesNameOfBase62Id(string text, uint id)
        {
            Assert.That(Strip(text), Is.EqualTo("item" + id));
            Assert.That(_asked, Is.EqualTo(new[] { id }));
        }

        [Test]
        public void StripLinks_TwoItemL_ResolvesEachOne()
        {
            string result = Strip("<ITEML>000000eF&00</ITEML> e <ITEML>000021jn</ITEML> [0]");

            Assert.That(result, Is.EqualTo("item909 e item1201 [0]"));
            Assert.That(_asked, Is.EqualTo(new[] { 909u, 1201u }));
        }

        [TestCase("<ITEM>Apple<INFO>512</INFO>")]
        [TestCase("<ITEM>Apple<INFO>512</INFO></NAVI>")]
        [TestCase("Apple</ITEM>")]
        [TestCase("<ITEML>000000eF")]
        [TestCase("<ITEML>00000</ITEML>")]
        [TestCase("<ITEML>000000&00</ITEML>")]
        [TestCase("<b>x</b>")]
        [TestCase("<")]
        public void StripLinks_MalformedOrUnknownTag_StaysAsText(string text)
        {
            Assert.That(Strip(text), Is.EqualTo(text));
            Assert.That(_asked, Is.Empty);
        }

        [Test]
        public void StripLinks_BrokenTagBeforeValidOne_StripsOnlyTheValidOne()
        {
            string result = Strip("<ITEM>quebrado <URL>Herc<INFO>https://herc.ws/</INFO></URL>");

            Assert.That(result, Is.EqualTo("<ITEM>quebrado Herc"));
        }
    }
}
