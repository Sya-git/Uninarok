using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-4 (6), FR-10, plan 4.5 (SoundOnDemandList), D10.
    public class SoundOnDemandListTests
    {
        [Test]
        public void New_IsEmptyWithCapacity()
        {
            var list = new SoundOnDemandList(3);
            Assert.AreEqual(3, list.Capacity);
            Assert.AreEqual(0, list.Count);
            Assert.IsFalse(list.Contains(1));
        }

        [Test]
        public void Add_BelowCapacity_EvictsNothing()
        {
            var list = new SoundOnDemandList(3);
            int evicted;
            Assert.IsTrue(list.Add(10, out evicted));
            Assert.AreEqual(-1, evicted);
            Assert.IsTrue(list.Add(11, out evicted));
            Assert.IsTrue(list.Add(12, out evicted));
            Assert.AreEqual(-1, evicted);
            Assert.AreEqual(3, list.Count);
            Assert.IsTrue(list.Contains(10));
            Assert.IsTrue(list.Contains(11));
            Assert.IsTrue(list.Contains(12));
        }

        [Test]
        public void Add_WhenFull_EvictsOldestThenNext()
        {
            var list = new SoundOnDemandList(3);
            int evicted;
            list.Add(1, out evicted);
            list.Add(2, out evicted);
            list.Add(3, out evicted);

            Assert.IsTrue(list.Add(4, out evicted));
            Assert.AreEqual(1, evicted);
            Assert.IsFalse(list.Contains(1));
            Assert.IsTrue(list.Contains(4));

            Assert.IsTrue(list.Add(5, out evicted));
            Assert.AreEqual(2, evicted);
            Assert.IsFalse(list.Contains(2));
            Assert.AreEqual(3, list.Count);
        }

        [Test]
        public void Add_PresentRow_ReturnsFalseAndDoesNotReorder()
        {
            var list = new SoundOnDemandList(3);
            int evicted;
            list.Add(1, out evicted);
            list.Add(2, out evicted);
            list.Add(3, out evicted);

            Assert.IsFalse(list.Add(1, out evicted));
            Assert.AreEqual(-1, evicted);
            Assert.AreEqual(3, list.Count);

            // 1 is still the oldest.
            Assert.IsTrue(list.Add(4, out evicted));
            Assert.AreEqual(1, evicted);
        }

        [Test]
        public void Remove_Present_ReturnsTrueAndFreesASlot()
        {
            var list = new SoundOnDemandList(3);
            int evicted;
            list.Add(1, out evicted);
            list.Add(2, out evicted);
            list.Add(3, out evicted);

            Assert.IsTrue(list.Remove(2));
            Assert.IsFalse(list.Contains(2));
            Assert.AreEqual(2, list.Count);

            // Room again: no eviction.
            Assert.IsTrue(list.Add(4, out evicted));
            Assert.AreEqual(-1, evicted);

            // Order kept: 1 is oldest.
            Assert.IsTrue(list.Add(5, out evicted));
            Assert.AreEqual(1, evicted);
        }

        [Test]
        public void Remove_Absent_ReturnsFalse()
        {
            var list = new SoundOnDemandList(3);
            int evicted;
            list.Add(1, out evicted);
            Assert.IsFalse(list.Remove(9));
            Assert.AreEqual(1, list.Count);
        }

        [Test]
        public void Clear_ReturnsTheRowsOldestFirstAndEmptiesTheList()
        {
            var list = new SoundOnDemandList(3);
            int evicted;
            list.Add(7, out evicted);
            list.Add(8, out evicted);
            list.Add(9, out evicted);
            list.Add(10, out evicted);

            var rows = new List<int>();
            list.Clear(rows);

            CollectionAssert.AreEqual(new[] { 8, 9, 10 }, rows);
            Assert.AreEqual(0, list.Count);
            Assert.IsFalse(list.Contains(8));

            Assert.IsTrue(list.Add(8, out evicted));
            Assert.AreEqual(-1, evicted);
        }

        [Test]
        public void Operations_AfterConstruction_AllocateNothing()
        {
            var list = new SoundOnDemandList(32);
            var rows = new List<int>(64);
            int evicted;
            // Warm up the JIT and the call paths.
            for (int i = 0; i < 100; i++) list.Add(i, out evicted);
            list.Remove(99);
            list.Clear(rows);
            rows.Clear();

            Assert.That(() => System.GC.KeepAlive(new byte[64]), UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()); // controle: a medição enxerga uma alocação
            Assert.That(() =>
            {
                for (int i = 0; i < 1000; i++)
                {
                    list.Add(i, out evicted);
                    list.Contains(i);
                    if ((i & 7) == 0) list.Remove(i);
                }
                list.Clear(rows);
            }, new NUnit.Framework.Constraints.NotConstraint(UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()));
        }
    }
}
