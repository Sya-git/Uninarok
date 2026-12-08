using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-12 (PLAN-0014 4.10): inventário de caminhos, sobre fontes Rust sintéticas.</summary>
    public class RoRustPathInventoryTests
    {
        /// <summary>Só responde se o arquivo existe: o inventário nunca abre um arquivo do RO.</summary>
        sealed class FakeSource : IRoSource
        {
            readonly HashSet<RoPath> _files;

            public FakeSource(params string[] files) => _files = new HashSet<RoPath>(files.Select(RoPath.Parse));

            public bool TryGetFile(RoPath path, out RoSourceFile file)
            {
                file = default;
                return _files.Contains(path);
            }

            public IEnumerable<RoPath> Enumerate(string folderPrefix) => throw new NotSupportedException();
        }

        // Aspas simples no lugar das duplas deixam o Rust sintético legível.
        static string Rust(string text) => text.Replace('\'', '"');

        static RoRustPathInventory Build(params (string File, string Text)[] sources) =>
            RoRustPathInventory.Build(sources.Select(s => (s.File, Rust(s.Text))));

        static string[] Paths(RoRustPathInventory inventory) => inventory.Paths.Select(p => p.Path.Canonical).ToArray();

        [Test]
        public void BareExtensionsPrefixesAndOtherNames_AreLeftOut()
        {
            var inventory = Build(("a.rs",
                @"f('.tga', 'effect\\.bmp', '.spr', 'data\\texture\\effect\\', 'data\\sprite\\이팩트\\', 'lullaby\\melody_a', "
                + @"'ring', 'hit.wav', 'a.str', 'data\\model\\a.rsm', 'data\\sprite\\a.wav');"));

            CollectionAssert.IsEmpty(inventory.Paths);
            CollectionAssert.IsEmpty(inventory.Patterns);
        }

        [Test]
        public void TheThreeFormsOfAPath_AreOneEntryWithBothOrigins()
        {
            var inventory = Build(
                ("prims/b.rs", @"f('data\\texture\\effect\\Ring_Blue.TGA', 'effect\\ring_blue.tga');"),
                (@"a.rs", "g('ring_blue.tga');"));

            CollectionAssert.AreEqual(new[] { "texture/effect/ring_blue.tga" }, Paths(inventory));
            Assert.AreEqual(RoRustPathKind.Texture, inventory.Paths[0].Kind);
            CollectionAssert.AreEqual(new[] { "a.rs", "prims/b.rs" }, inventory.Paths[0].Files);
        }

        [Test]
        public void ImageNames_GoUnderTheEffectRoot_AndDataPathsStayAsTheyAre()
        {
            var inventory = Build(("a.rs",
                @"f('sub\\x.bmp', '불화살1.tga', 'data\\texture\\other\\y.png', 'effect\\z.jpg');"));

            CollectionAssert.AreEqual(new[]
            {
                "texture/effect/sub/x.bmp", "texture/effect/z.jpg", "texture/effect/불화살1.tga", "texture/other/y.png",
            }, Paths(inventory));
        }

        [Test]
        public void SpriteSpellings_AreOneEntryWithoutExtension()
        {
            var inventory = Build(("a.rs",
                @"f('data\\sprite\\이팩트\\particle1', 'data\\sprite\\이팩트\\particle1.spr', 'data\\sprite\\이팩트\\particle1.act');"));

            CollectionAssert.AreEqual(new[] { "sprite/이팩트/particle1" }, Paths(inventory));
            Assert.AreEqual(RoRustPathKind.Sprite, inventory.Paths[0].Kind);
        }

        [Test]
        public void Presence_OfASprite_NeedsActAndSpr()
        {
            var sprite = Build(("a.rs", @"f('data\\sprite\\이팩트\\particle1');")).Paths[0];

            Assert.IsFalse(RoRustPathInventory.IsPresent(sprite, new FakeSource("sprite/이팩트/particle1.act")));
            Assert.IsFalse(RoRustPathInventory.IsPresent(sprite, new FakeSource("sprite/이팩트/particle1.spr")));
            Assert.IsTrue(RoRustPathInventory.IsPresent(sprite,
                new FakeSource("sprite/이팩트/particle1.act", "sprite/이팩트/particle1.spr")));
        }

        [Test]
        public void Presence_OfATexture_IsThatExactFile()
        {
            var texture = Build(("a.rs", "f('ring_blue.tga');")).Paths[0];

            Assert.IsTrue(RoRustPathInventory.IsPresent(texture, new FakeSource("texture/effect/ring_blue.tga")));
            Assert.IsFalse(RoRustPathInventory.IsPresent(texture, new FakeSource("texture/effect/ring_blue.bmp")));
        }

        [Test]
        public void FormatTemplates_AreListedApartAsWritten()
        {
            var inventory = Build(
                ("b.rs", @"format!('data\\texture\\effect\\{}.tga', n); format!('W_bubble{piece:02}.tga');"),
                ("a.rs", @"format!('data\\texture\\effect\\{}.tga', n); format!('data\\sprite\\이팩트\\{name}');"),
                ("c.rs", @"format!('data\\model\\{}.rsm', n); format!('{}.str', n); format!('{}.wav', n); format!('pos{name}');"
                    + @" format!('data\\texture\\effect\\{file}.str');"));

            CollectionAssert.IsEmpty(inventory.Paths);
            CollectionAssert.AreEqual(new[]
            {
                "W_bubble{piece:02}.tga", @"data\\sprite\\이팩트\\{name}", @"data\\texture\\effect\\{}.tga",
            }, inventory.Patterns.Select(p => p.Pattern));
            CollectionAssert.AreEqual(new[] { "a.rs", "b.rs" }, inventory.Patterns[2].Files);
        }

        [Test]
        public void Markdown_HasRevisionPresenceAndPatterns()
        {
            string markdown = Build(("a.rs", @"f('b.tga', 'a|c.tga'); format!('{}.act', n);"))
                .ToMarkdown("0123abc", new FakeSource("texture/effect/b.tga"));

            StringAssert.Contains("`0123abc`", markdown);
            StringAssert.Contains("| Caminho | Presente | Origem |", markdown);
            StringAssert.Contains("| `texture/effect/b.tga` | sim | a.rs |", markdown);
            StringAssert.Contains(@"| `texture/effect/a\|c.tga` | não | a.rs |", markdown);
            StringAssert.Contains("| Padrão | Origem |", markdown);
            StringAssert.Contains("| `{}.act` | a.rs |", markdown);
            StringAssert.DoesNotContain("\r", markdown);
        }

        [Test]
        public void Markdown_IsTheSameForTheSameSources_InAnyOrder()
        {
            var first = ("a.rs", @"f('z.tga', 'b.tga'); format!('{}.tga', n);");
            var second = ("b.rs", @"f('b.tga'); format!('{}.act', n);");
            var data = new FakeSource();

            Assert.AreEqual(Build(first, second).ToMarkdown("r", data), Build(second, first).ToMarkdown("r", data));
        }

        [Test]
        public void Markdown_CarriesNoEffectNumber()
        {
            string markdown = Build(("a.rs", "match id {\n 843 => load('ring_blue.tga'),\n 1143 => format!('{}.tga', 1144),\n}"))
                .ToMarkdown("r", new FakeSource());

            StringAssert.Contains("ring_blue.tga", markdown);
            StringAssert.DoesNotContain("843", markdown);
            StringAssert.DoesNotContain("114", markdown);
        }
    }
}
