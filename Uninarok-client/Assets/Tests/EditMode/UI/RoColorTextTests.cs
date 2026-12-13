using NUnit.Framework;

namespace Uninarok.UI.Tests
{
    // SPEC-0028 FR-3; PLAN-0028 4.4 e 6.
    [Ignore("pending T2.2")]
    public class RoColorTextTests
    {
        private const string EscapedLt = "<noparse><</noparse>";

        [TestCase("")]
        [TestCase("Olá, aventureiro!\nVocê > eu: ação.")]
        public void ToRichText_WithoutCodes_ReturnsSameText(string text)
        {
            Assert.That(RoColorText.ToRichText(text), Is.EqualTo(text));
        }

        // A cor vale até o fim; os 6 dígitos são consumidos, mesmo com letras hex logo depois.
        [TestCase("^FF0000vermelho", "<color=#FF0000>vermelho</color>")]
        [TestCase("a ^0000FFade", "a <color=#0000FF>ade</color>")]
        [TestCase("^00ff00verde", "<color=#00ff00>verde</color>")]
        public void ToRichText_ColorCode_OpensColorUntilTheEnd(string text, string expected)
        {
            Assert.That(RoColorText.ToRichText(text), Is.EqualTo(expected));
        }

        // Cada código fecha a cor anterior; ^000000 é preto literal (a caixa é clara).
        [Test]
        public void ToRichText_NextCode_ClosesPreviousColor()
        {
            string result = RoColorText.ToRichText("Um ^FF0000item^00FF00 raro^000000 aqui.");

            Assert.That(result, Is.EqualTo(
                "Um <color=#FF0000>item</color><color=#00FF00> raro</color><color=#000000> aqui.</color>"));
        }

        [TestCase("^")]
        [TestCase("fim^")]
        [TestCase("a^FF00")]
        [TestCase("^FF00 0x")]
        [TestCase("^GG0000x")]
        [TestCase("2 ^ 3")]
        public void ToRichText_IncompleteCode_StaysLiteral(string text)
        {
            Assert.That(RoColorText.ToRichText(text), Is.EqualTo(text));
        }

        [Test]
        public void ToRichText_CaretBeforeCode_KeepsOnlyTheFirstLiteral()
        {
            Assert.That(RoColorText.ToRichText("^^FF0000x"), Is.EqualTo("^<color=#FF0000>x</color>"));
        }

        // Todo '<' do servidor é escapado, para o texto não injetar tags.
        [TestCase("a<b", "a" + EscapedLt + "b")]
        [TestCase("<b>x</b>", EscapedLt + "b>x" + EscapedLt + "/b>")]
        [TestCase("</noparse><size=99>", EscapedLt + "/noparse>" + EscapedLt + "size=99>")]
        [TestCase("<<", EscapedLt + EscapedLt)]
        public void ToRichText_LessThan_IsEscaped(string text, string expected)
        {
            Assert.That(RoColorText.ToRichText(text), Is.EqualTo(expected));
        }

        [Test]
        public void ToRichText_ServerColorTagInsideColor_IsEscaped()
        {
            string result = RoColorText.ToRichText("^FF0000<color=#000000>x");

            Assert.That(result, Is.EqualTo("<color=#FF0000>" + EscapedLt + "color=#000000>x</color>"));
        }
    }
}
