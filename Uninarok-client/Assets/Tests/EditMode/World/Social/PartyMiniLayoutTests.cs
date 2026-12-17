using NUnit.Framework;
using UnityEngine;
using Uninarok.World.UI.Social;

namespace Uninarok.World.Tests
{
    // SPEC-0031 FR-27 (plano §4.9, §6; T15.1): o lugar de cada mini-janela de grupo (151x37), sem UI.
    // Convenção de Slot: top é a base do bloco de informações básicas quando ele está sobre a coluna, senão 0.
    // Primeiro lugar em (4, top + 4); passo de 39 em y; cabem as janelas com y + 37 <= panelHeight; o resto vai para a
    // coluna seguinte, 153 px à direita, recomeçando em top + 4.
    public sealed class PartyMiniLayoutTests
    {
        const float Step = 39f, ColumnStep = 153f, Height = 37f;

        // O registro em memória: sem PlayerPrefs, sem UI.
        sealed class Memory
        {
            public readonly System.Collections.Generic.Dictionary<string, string> Texts =
                new System.Collections.Generic.Dictionary<string, string>();

            public PartyMiniPrefs Prefs() => new PartyMiniPrefs(
                key => Texts.TryGetValue(key, out string v) ? v : string.Empty,
                (key, value) => Texts[key] = value);
        }

        [Test]
        public void Prefs_AddRemove_RoundTripsPerOwnCharId()
        {
            var memory = new Memory();
            var prefs = memory.Prefs();
            prefs.Load(7);
            prefs.Add(150001, new Vector2(10f, 20.5f));
            prefs.Add(150002, new Vector2(3f, 4f));
            prefs.Remove(150002);

            var again = memory.Prefs();
            again.Load(7);
            Assert.IsTrue(again.Contains(150001));
            Assert.IsFalse(again.Contains(150002));
            Assert.IsTrue(again.TryLoad("150001", out Vector2 position));
            Assert.AreEqual(new Vector2(10f, 20.5f), position);
            Assert.IsTrue(memory.Texts.ContainsKey("Uninarok.party.mini.7"));
            Assert.IsTrue(memory.Texts["Uninarok.party.mini.7"].StartsWith("["));

            var other = memory.Prefs();
            other.Load(8);
            Assert.IsFalse(other.Contains(150001));
        }

        [Test]
        public void Prefs_Save_UpdatesRegisteredOnly()
        {
            var prefs = new Memory().Prefs();
            prefs.Load(1);
            prefs.Add(5, Vector2.zero);
            prefs.Save("5", new Vector2(9f, 9f));
            prefs.Save("6", new Vector2(1f, 1f));

            Assert.IsTrue(prefs.TryLoad("5", out Vector2 position));
            Assert.AreEqual(new Vector2(9f, 9f), position);
            Assert.IsFalse(prefs.Contains(6));
        }

        [Test]
        public void Prefs_UnreadableText_BecomesEmptyListWithWarning()
        {
            var memory = new Memory();
            memory.Texts["Uninarok.party.mini.1"] = "isto não é json {";
            var prefs = memory.Prefs();

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[PartyMini\]"));
            prefs.Load(1);

            Assert.IsFalse(prefs.TryLoad("1", out _));
            Assert.IsFalse(prefs.Contains(1));
        }

        [Test]
        public void Slot_First_IsAtFourAndFour_WhenBlockIsNotOverTheColumn()
        {
            Assert.AreEqual(new Vector2(4f, 4f), PartyMiniLayout.Slot(0, 0f, 600f));
        }

        [Test]
        public void Slot_First_IsBelowTheBlockPlusFour_WhenBlockIsOverTheColumn()
        {
            Assert.AreEqual(new Vector2(4f, 120f + 4f), PartyMiniLayout.Slot(0, 120f, 600f));
        }

        [Test]
        public void Slot_Next_StepsThirtyNineDown()
        {
            Assert.AreEqual(new Vector2(4f, 4f + Step), PartyMiniLayout.Slot(1, 0f, 600f));
            Assert.AreEqual(new Vector2(4f, 4f + 2 * Step), PartyMiniLayout.Slot(2, 0f, 600f));
            Assert.AreEqual(new Vector2(4f, 124f + 3 * Step), PartyMiniLayout.Slot(3, 120f, 600f));
        }

        [Test]
        public void Slot_WhenColumnIsFull_GoesToNextColumnAtTheSameTop()
        {
            // Painel de 120: y 4, 43 e 82 cabem (82 + 37 = 119): três por coluna.
            const float panel = 120f;
            Assert.AreEqual(new Vector2(4f, 4f + 2 * Step), PartyMiniLayout.Slot(2, 0f, panel));
            Assert.AreEqual(new Vector2(4f + ColumnStep, 4f), PartyMiniLayout.Slot(3, 0f, panel));
            Assert.AreEqual(new Vector2(4f + ColumnStep, 4f + Step), PartyMiniLayout.Slot(4, 0f, panel));
        }

        [Test]
        public void Slot_NextColumn_StartsBelowTheBlock_WhenBlockIsOverTheColumn()
        {
            // top 40: início em y 44; cabem y 44 e 83 (83 + 37 = 120); a terceira vai para a coluna seguinte.
            const float panel = 120f;
            Assert.AreEqual(new Vector2(4f, 83f), PartyMiniLayout.Slot(1, 40f, panel));
            Assert.AreEqual(new Vector2(4f + ColumnStep, 44f), PartyMiniLayout.Slot(2, 40f, panel));
        }

        [Test]
        public void Slot_NeverOverlaps_AcrossManyIndexes()
        {
            const float top = 60f, panel = 300f;
            const int count = 40;
            for (var i = 0; i < count; i++)
            {
                var a = new Rect(PartyMiniLayout.Slot(i, top, panel), new Vector2(151f, Height));
                for (var j = i + 1; j < count; j++)
                {
                    var b = new Rect(PartyMiniLayout.Slot(j, top, panel), new Vector2(151f, Height));
                    Assert.IsFalse(a.Overlaps(b), $"{i} e {j} se sobrepõem");
                }
            }
        }

        [Test]
        public void Slot_FollowsListOrder_YThenColumn()
        {
            const float panel = 200f;
            var previous = PartyMiniLayout.Slot(0, 0f, panel);
            for (var i = 1; i < 12; i++)
            {
                var current = PartyMiniLayout.Slot(i, 0f, panel);
                Assert.IsTrue(current.x > previous.x || (current.x == previous.x && current.y > previous.y),
                    $"o lugar {i} não vem depois do {i - 1}");
                previous = current;
            }
        }

        [Test]
        public void Slot_WhenPanelIsTooShort_KeepsOneRowPerColumn()
        {
            Assert.AreEqual(new Vector2(4f, 4f), PartyMiniLayout.Slot(0, 0f, 10f));
            Assert.AreEqual(new Vector2(4f + ColumnStep, 4f), PartyMiniLayout.Slot(1, 0f, 10f));
        }
    }
}
