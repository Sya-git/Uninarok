using NUnit.Framework;
using Unity.Collections;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;

namespace Uninarok.Front.Tests
{
    // SPEC-0023 FR-9, FR-11, FR-12, FR-13; PLAN-0023 4.5 e 4.9: grade de 5 x 3 por página, puro.
    [Ignore("pending T4.2")]
    public class CharacterGridModelTests
    {
        static CharInfo Character(int charId, short slot, int slotChangeEnabled = 0)
        {
            return new CharInfo
            {
                CharId = charId,
                Slot = slot,
                Name = new FixedString32Bytes("char" + charId),
                SlotChangeEnabled = slotChangeEnabled,
            };
        }

        // usable = CharSlots3; total exibido = maior entre CharSlots3 e normal + extra.
        static CharacterGridModel Grid(byte usable, byte normal, byte extra, params CharInfo[] characters)
        {
            var model = new CharacterGridModel();
            var slots = new CharacterSlots(normal, extra, usable, usable);
            model.Load(in slots, characters);
            return model;
        }

        [TestCase(9, 9, 0, 1)]
        [TestCase(15, 15, 0, 1)]
        [TestCase(9, 9, 6, 1)]
        [TestCase(15, 15, 6, 2)]
        [TestCase(30, 9, 0, 2)]
        [TestCase(31, 31, 0, 3)]
        public void PageCount_CoversTheLargestSlotTotalInPagesOf15(int usable, int normal, int extra, int pages)
        {
            var model = Grid((byte)usable, (byte)normal, (byte)extra);

            Assert.AreEqual(pages, model.PageCount);
        }

        [Test]
        public void IsLocked_AccountWithNineSlots_LocksTheOthers()
        {
            var model = Grid(9, 9, 0);

            for (int slot = 0; slot < 9; slot++) Assert.IsFalse(model.IsLocked(slot), "slot " + slot);
            for (int slot = 9; slot < 15; slot++) Assert.IsTrue(model.IsLocked(slot), "slot " + slot);
        }

        [Test]
        public void IsLocked_ExtraSlotsAboveTheUsableCount_AreLocked()
        {
            var model = Grid(15, 15, 6);

            Assert.IsFalse(model.IsLocked(14));
            Assert.IsTrue(model.IsLocked(15));
            Assert.IsTrue(model.IsLocked(20));
            // Sobra da última página.
            Assert.IsTrue(model.IsLocked(29));
        }

        [Test]
        public void Load_PlacesCharactersByServerSlot()
        {
            var model = Grid(30, 30, 0, Character(10, 2), Character(11, 17));

            Assert.IsTrue(model.IsOccupied(2));
            Assert.IsTrue(model.IsOccupied(17));
            Assert.IsFalse(model.IsOccupied(0));
            Assert.IsTrue(model.TryGetCharacter(17, out CharInfo found));
            Assert.AreEqual(11, found.CharId);
            Assert.IsFalse(model.TryGetCharacter(3, out _));
        }

        [Test]
        public void Load_StartsOnTheFirstSlotOfTheFirstPage()
        {
            var model = Grid(30, 30, 0, Character(10, 2));

            Assert.AreEqual(0, model.SelectedSlot);
            Assert.AreEqual(0, model.Page);
        }

        [Test]
        public void Load_Again_KeepsTheSelectionAndUpdatesTheOccupants()
        {
            var model = Grid(30, 30, 0, Character(10, 17));
            model.Select(17);
            var slots = new CharacterSlots(30, 0, 30, 30);

            model.Load(in slots, new[] { Character(10, 3) });

            Assert.AreEqual(17, model.SelectedSlot);
            Assert.IsFalse(model.IsOccupied(17));
            Assert.IsTrue(model.IsOccupied(3));
        }

        [TestCase(-1)]
        [TestCase(30)]
        public void Select_OutsideThePages_IsIgnored(int slot)
        {
            var model = Grid(30, 30, 0);
            model.Select(4);

            model.Select(slot);

            Assert.AreEqual(4, model.SelectedSlot);
        }

        [Test]
        public void Select_SlotOfAnotherPage_ShowsThatPage()
        {
            var model = Grid(30, 30, 0);

            model.Select(22);

            Assert.AreEqual(22, model.SelectedSlot);
            Assert.AreEqual(1, model.Page);
        }

        [TestCase(6, 1, 0, 7)]
        [TestCase(6, -1, 0, 5)]
        [TestCase(6, 0, 1, 11)]
        [TestCase(6, 0, -1, 1)]
        public void MoveSelection_InsideThePage_FollowsTheGrid(int start, int columns, int rows, int expected)
        {
            var model = Grid(30, 30, 0);
            model.Select(start);

            model.MoveSelection(columns, rows);

            Assert.AreEqual(expected, model.SelectedSlot);
        }

        [TestCase(14, 1, 0, 15, 1)]
        [TestCase(15, -1, 0, 14, 0)]
        [TestCase(12, 0, 1, 17, 1)]
        [TestCase(17, 0, -1, 12, 0)]
        public void MoveSelection_PastThePageEdge_CrossesPages(int start, int columns, int rows, int expected, int page)
        {
            var model = Grid(30, 30, 0);
            model.Select(start);

            model.MoveSelection(columns, rows);

            Assert.AreEqual(expected, model.SelectedSlot);
            Assert.AreEqual(page, model.Page);
        }

        [TestCase(0, -1, 0)]
        [TestCase(2, 0, -1)]
        [TestCase(29, 1, 0)]
        [TestCase(27, 0, 1)]
        public void MoveSelection_PastTheFirstOrLastPage_Stays(int start, int columns, int rows)
        {
            var model = Grid(30, 30, 0);
            model.Select(start);

            model.MoveSelection(columns, rows);

            Assert.AreEqual(start, model.SelectedSlot);
        }

        [Test]
        public void ChangePage_KeepsTheCellAndStopsAtTheEnds()
        {
            var model = Grid(30, 30, 0);
            model.Select(7);

            model.ChangePage(1);
            Assert.AreEqual(22, model.SelectedSlot);
            Assert.AreEqual(1, model.Page);

            model.ChangePage(1);
            Assert.AreEqual(22, model.SelectedSlot);

            model.ChangePage(-1);
            model.ChangePage(-1);
            Assert.AreEqual(7, model.SelectedSlot);
            Assert.AreEqual(0, model.Page);
        }

        [Test]
        public void SelectById_SelectsTheSlotOfThatCharacter()
        {
            var model = Grid(30, 30, 0, Character(10, 2), Character(11, 17));

            Assert.IsTrue(model.SelectById(11));
            Assert.AreEqual(17, model.SelectedSlot);
            Assert.AreEqual(1, model.Page);
        }

        [Test]
        public void SelectById_UnknownCharacter_KeepsTheSelection()
        {
            var model = Grid(30, 30, 0, Character(10, 2));
            model.Select(2);

            Assert.IsFalse(model.SelectById(99));
            Assert.AreEqual(2, model.SelectedSlot);
        }

        [Test]
        public void CanCreate_OnlyOnAnEmptyUnlockedSlot()
        {
            var model = Grid(9, 9, 0, Character(10, 0));

            model.Select(0);
            Assert.IsFalse(model.CanCreate);
            model.Select(1);
            Assert.IsTrue(model.CanCreate);
            model.Select(9);
            Assert.IsFalse(model.CanCreate);
        }

        [Test]
        public void CanSwap_NeedsTheServerPermissionOnTheSelectedCharacter()
        {
            var model = Grid(9, 9, 0, Character(10, 0, 0), Character(11, 1, 1));

            model.Select(0);
            Assert.IsFalse(model.CanSwap);
            Assert.IsFalse(model.BeginSwap());
            Assert.IsFalse(model.IsSwapping);

            model.Select(2);
            Assert.IsFalse(model.CanSwap);
            Assert.IsFalse(model.BeginSwap());

            model.Select(1);
            Assert.IsTrue(model.CanSwap);
        }

        [Test]
        public void BeginSwap_KeepsTheSourceWhileTheDestinationIsChosen()
        {
            var model = Grid(30, 30, 0, Character(10, 1, 1));
            model.Select(1);

            Assert.IsTrue(model.BeginSwap());
            model.Select(20);

            Assert.IsTrue(model.IsSwapping);
            Assert.AreEqual(1, model.SwapSource);
            Assert.AreEqual(20, model.SelectedSlot);
        }

        [Test]
        public void CanSwapWith_AcceptsEmptyOrOccupiedUnlockedSlotsOnly()
        {
            var model = Grid(9, 9, 0, Character(10, 1, 1), Character(11, 2));
            model.Select(1);
            model.BeginSwap();

            Assert.IsTrue(model.CanSwapWith(2), "ocupado");
            Assert.IsTrue(model.CanSwapWith(3), "vazio");
            Assert.IsFalse(model.CanSwapWith(1), "origem");
            Assert.IsFalse(model.CanSwapWith(9), "trancado");
        }

        [Test]
        public void CancelSwap_LeavesTheSwapMode()
        {
            var model = Grid(9, 9, 0, Character(10, 1, 1));
            model.Select(1);
            model.BeginSwap();

            model.CancelSwap();

            Assert.IsFalse(model.IsSwapping);
            Assert.IsFalse(model.CanSwapWith(3));
        }
    }
}
