using NUnit.Framework;
using UnityEngine;
using Uninarok.World.UI.Social;

namespace Uninarok.World.Tests
{
    // SPEC-0031 FR-27 (plano §4.9, §6; T15.1): o lugar de cada mini-janela de grupo (151x37), sem UI.
    // Convenção de Slot: top é a base do bloco de informações básicas quando ele está sobre a coluna, senão 0.
    // Primeiro lugar em (4, top + 4); passo de 39 em y; cabem as janelas com y + 37 <= panelHeight; o resto vai para a
    // coluna seguinte, 153 px à direita, recomeçando em top + 4.
    [Ignore("pending T15.2")]
    public sealed class PartyMiniLayoutTests
    {
        const float Step = 39f, ColumnStep = 153f, Height = 37f;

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
