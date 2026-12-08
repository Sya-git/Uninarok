using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-12 (PLAN-0014 4.10): leitor léxico de literais Rust, sobre texto sintético.</summary>
    public class RoRustSourceTests
    {
        static string[] Values(string text) => RoRustSource.Literals(text).Select(l => l.Value).ToArray();

        // Aspas simples no lugar das duplas deixam o Rust sintético legível; só para trechos sem char nem lifetime.
        static string Rust(string text) => text.Replace('\'', '"');

        [Test]
        public void Literals_ComeInSourceOrderWithTheirLine()
        {
            var literals = RoRustSource.Literals(Rust("let a = 'um.tga';\nlet b = ['dois.bmp',\n 'tres'];\n"));

            CollectionAssert.AreEqual(new[] { "um.tga", "dois.bmp", "tres" }, literals.Select(l => l.Value));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, literals.Select(l => l.Line));
        }

        [Test]
        public void Literals_InLineAndNestedBlockComments_AreIgnored()
        {
            string text = Rust(
                "// 'linha.tga'\n"
                + "/// 'doc.tga'\n"
                + "/* 'bloco.tga' /* 'aninhado.tga' */ 'ainda.tga' */\n"
                + "let a = 'fica.tga'; // 'fim.tga'\n");

            CollectionAssert.AreEqual(new[] { "fica.tga" }, Values(text));
            Assert.AreEqual(4, RoRustSource.Literals(text)[0].Line);
        }

        [Test]
        public void CommentMarkersInsideAString_AreText()
        {
            CollectionAssert.AreEqual(new[] { "a//b", "/*c", "d" }, Values(Rust("f('a//b', '/*c', 'd')")));
        }

        [Test]
        public void Escapes_AreResolvedInValueAndKeptInRaw()
        {
            var literal = RoRustSource.Literals(@"let p = ""data\\sprite\\a \""b\"" \x41\u{e9}\t"";")[0];

            Assert.AreEqual("data\\sprite\\a \"b\" Aé\t", literal.Value);
            Assert.AreEqual(@"data\\sprite\\a \""b\"" \x41\u{e9}\t", literal.Raw);
        }

        [Test]
        public void BackslashNewline_JoinsTheLines()
        {
            var literals = RoRustSource.Literals("let p = \"abc\\\n    def\"; let q = \"g\";");

            Assert.AreEqual("abcdef", literals[0].Value);
            Assert.AreEqual(2, literals[1].Line);
        }

        [Test]
        public void RawStrings_KeepBackslashesAndQuotes()
        {
            string text = "let a = r\"data\\sprite\\x\";\n"
                + "let b = r#\"diz \"oi\" \\n\"#;\n"
                + "let c = r##\"tem \"# dentro\"##;\n"
                + "let r#type = br\"byte\\\";\n";

            CollectionAssert.AreEqual(new[] { "data\\sprite\\x", "diz \"oi\" \\n", "tem \"# dentro", "byte\\" }, Values(text));
        }

        [Test]
        public void CharsAndLifetimes_DoNotOpenStrings()
        {
            string text = "fn f<'a>(x: &'a str) -> &'static str { let q = '\"'; let e = '\\''; let b = b'\"'; \"ok\" }";

            CollectionAssert.AreEqual(new[] { "ok" }, Values(text));
        }

        [Test]
        public void CfgTest_DropsOnlyTheModule()
        {
            string text = Rust(
                "const A: &str = 'antes';\n"
                + "#[cfg(test)]\n"
                + "mod tests {\n"
                + "    fn t() { assert_eq!(load('a.bmp'), '}'); if x { y('b.bmp') } }\n"
                + "}\n"
                + "const B: &str = 'depois';\n");

            CollectionAssert.AreEqual(new[] { "antes", "depois" }, Values(text));
        }

        [Test]
        public void CfgTest_DropsOnlyTheConst()
        {
            string text = Rust(
                "#[cfg(test)]\n"
                + "const T: [&str; 2] = ['a.bmp', 'b.bmp'];\n"
                + "#[cfg(test)]\n"
                + "const S: &[P] = &[P { f: 'c.bmp' }, P { f: 'd.bmp' }];\n"
                + "const B: &str = 'depois';\n");

            CollectionAssert.AreEqual(new[] { "depois" }, Values(text));
        }

        [Test]
        public void CfgTest_DropsOnlyTheFunction()
        {
            string text = Rust(
                "impl X {\n"
                + "    #[cfg(test)]\n"
                + "    #[allow(dead_code)]\n"
                + "    fn t(v: [u8; 2]) -> &str { let s = '{'; 'a.bmp' }\n"
                + "    fn real() -> &str { 'fica' }\n"
                + "}\n");

            CollectionAssert.AreEqual(new[] { "fica" }, Values(text));
        }

        [Test]
        public void CfgTest_InACommentOrString_DropsNothing()
        {
            string text = Rust("// #[cfg(test)]\nlet a = '#[cfg(test)]';\nlet b = 'fica';\n");

            CollectionAssert.AreEqual(new[] { "#[cfg(test)]", "fica" }, Values(text));
        }

        [Test]
        public void CfgTest_OnAField_StopsAtTheEnclosingBrace()
        {
            string text = Rust("struct S {\n #[cfg(test)]\n t: u8,\n}\nconst B: &str = 'depois';\n");

            CollectionAssert.AreEqual(new[] { "depois" }, Values(text));
        }

        [Test]
        public void FormatTemplate_IsTheFirstArgumentOfFormatWithABrace()
        {
            var literals = RoRustSource.Literals(Rust(
                "let a = format!('data\\\\texture\\\\{}.tga', 'arg{0}');\n"
                + "let b = std::format!(\n // nome\n 'x{i}.bmp');\n"
                + "let c = format!('sem_chave.tga');\n"
                + "let d = println!('{}');\n"
                + "let e = format('{}');\n"));

            CollectionAssert.AreEqual(
                new[] { true, false, true, false, false, false },
                literals.Select(l => l.IsFormatTemplate));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("\"aberta")]
        [TestCase("\"escape\\")]
        [TestCase("r#\"aberta\"")]
        [TestCase("/* aberto /* \"x\" */")]
        [TestCase("'")]
        [TestCase("'\\")]
        [TestCase("#[cfg(test)]")]
        [TestCase("}}) #[cfg(test)] mod t { \"x\"")]
        public void BrokenText_YieldsNothingAndNeverThrows(string text)
        {
            CollectionAssert.IsEmpty(RoRustSource.Literals(text));
        }

        [Test]
        public void InvalidEscapes_StayAsWritten()
        {
            var values = Values(@"f(""\q \xZZ \u{d800} \u{ffffffffff} \u{ \x"")");

            CollectionAssert.AreEqual(new[] { @"\q \xZZ \u{d800} \u{ffffffffff} \u{ \x" }, values);
        }
    }
}
