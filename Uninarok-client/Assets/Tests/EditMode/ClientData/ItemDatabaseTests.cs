using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;

namespace Uninarok.ClientData.Tests
{
    // SPEC-0021 FR-9, FR-13, plano §4.2: tabela montada em memória, sem arquivo do cliente.
    public sealed class ItemDatabaseTests
    {
        ItemTableAsset table;

        [SetUp]
        public void SetUp()
        {
            table = ScriptableObject.CreateInstance<ItemTableAsset>();
            table.Records = new[]
            {
                new ItemTableAsset.Record
                {
                    Id = 501, Name = "Poção Vermelha", UnidentifiedName = "Poção Vermelha",
                    Icon = -1, UnidentifiedIcon = -1, Illustration = -1, UnidentifiedIllustration = -1,
                },
                new ItemTableAsset.Record
                {
                    Id = 1201, Name = "Faca", UnidentifiedName = "Adaga", Slots = 3,
                    Icon = -1, UnidentifiedIcon = -1,
                    Description = new[] { "Uma faca." }, UnidentifiedDescription = new[] { "?" },
                    Illustration = 0, UnidentifiedIllustration = -1,
                },
            };
            table.Illustrations = new[] { new AssetReferenceSprite("0123456789abcdef0123456789abcdef") };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(table);

        // SPEC-0026 FR-9, plano §4.9.
        [Test]
        public void ItemDatabase_DescriptionIllustrationSlots()
        {
            var items = new ItemDatabase(table);

            CollectionAssert.AreEqual(new[] { "Uma faca." }, items.Description(1201, true));
            CollectionAssert.AreEqual(new[] { "?" }, items.Description(1201, false));
            CollectionAssert.IsEmpty(items.Description(501, true), "sem descrição");
            Assert.AreSame(table.Illustrations[0], items.Illustration(1201, true));
            Assert.IsNull(items.Illustration(1201, false));
            Assert.AreEqual(3, items.SlotCount(1201));
            Assert.AreEqual(0, items.SlotCount(501));

            LogAssert.Expect(LogType.Warning, new Regex("999"));
            CollectionAssert.IsEmpty(items.Description(999, true));
            Assert.IsNull(items.Illustration(999, true));
            Assert.AreEqual(0, items.SlotCount(999));
        }

        [Test]
        public void ItemDatabase_FullName_RefineSlotsUnidentified()
        {
            var items = new ItemDatabase(table);

            Assert.AreEqual("+7 Faca [3]", items.FullName(1201, true, 7));
            Assert.AreEqual("Faca [3]", items.FullName(1201, true, 0), "sem refino");
            Assert.AreEqual("+4 Poção Vermelha", items.FullName(501, true, 4), "sem slot");
            Assert.AreEqual("Poção Vermelha", items.FullName(501, true, 0));
            Assert.AreEqual("Adaga", items.FullName(1201, false, 7), "não identificado: só o nome");

            Assert.AreEqual("Faca", items.Name(1201, true));
            Assert.AreEqual("Adaga", items.Name(1201, false));

            // Item desconhecido: um único aviso por id.
            LogAssert.Expect(LogType.Warning, new Regex("999"));
            Assert.AreEqual("#999", items.FullName(999, true, 0));
            Assert.AreEqual("#999", items.Name(999, true));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
