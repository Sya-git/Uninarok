using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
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
                    Icon = -1, UnidentifiedIcon = -1,
                },
                new ItemTableAsset.Record
                {
                    Id = 1201, Name = "Faca", UnidentifiedName = "Adaga", Slots = 3,
                    Icon = -1, UnidentifiedIcon = -1,
                },
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(table);

        [Test, Ignore("pending T1.3")]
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
