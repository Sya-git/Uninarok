using System;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-6 (b), FR-10, plan 4.6 (SoundRequestBuffer), D16.
    public class SoundRequestBufferTests
    {
        private const string Pending = "pending T5.2";

        private SoundCue _cueA;
        private SoundCue _cueB;
        private GameObject _unitObject;

        [SetUp]
        public void SetUp()
        {
            _cueA = ScriptableObject.CreateInstance<SoundCue>();
            _cueB = ScriptableObject.CreateInstance<SoundCue>();
            _unitObject = new GameObject("unit");
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_cueA);
            UnityEngine.Object.DestroyImmediate(_cueB);
            UnityEngine.Object.DestroyImmediate(_unitObject);
        }

        private static SoundRequest At(SoundCue cue, Vector3 position, float volume)
        {
            return new SoundRequest { Cue = cue, Kind = SoundPlaceKind.Position, Position = position, Volume = volume };
        }

        private static SoundRequest Ui(SoundCue cue, float volume)
        {
            return new SoundRequest { Cue = cue, Kind = SoundPlaceKind.Ui, Volume = volume };
        }

        [Test, Ignore(Pending)]
        public void ThirtyRequestsOfOneCue_GiveOneEntryWithHighestVolumeAndNearestPlace()
        {
            var buffer = new SoundRequestBuffer(16);
            Vector3 listener = Vector3.zero;

            for (int i = 0; i < 30; i++)
            {
                // Distances 30, 29, ... 1 along x; the nearest is the last request (x = 1).
                float x = 30 - i;
                float volume = (i == 12) ? 0.9f : 0.2f + i * 0.01f;
                buffer.AddOneShot(At(_cueA, new Vector3(x, 0f, 0f), volume), listener);
            }

            Assert.AreEqual(1, buffer.OneShotCount);
            SoundRequest merged = buffer.GetOneShot(0);
            Assert.AreSame(_cueA, merged.Cue);
            Assert.AreEqual(0.9f, merged.Volume, 1e-6f);
            Assert.AreEqual(new Vector3(1f, 0f, 0f), merged.Position);
        }

        [Test, Ignore(Pending)]
        public void Merge_UsesGroundDistance_IgnoringHeight()
        {
            var buffer = new SoundRequestBuffer(4);
            // Far on the ground but low, versus close on the ground but very high: ground distance wins.
            buffer.AddOneShot(At(_cueA, new Vector3(10f, 0f, 0f), 1f), Vector3.zero);
            buffer.AddOneShot(At(_cueA, new Vector3(2f, 50f, 0f), 1f), Vector3.zero);

            Assert.AreEqual(1, buffer.OneShotCount);
            Assert.AreEqual(new Vector3(2f, 50f, 0f), buffer.GetOneShot(0).Position);
        }

        [Test, Ignore(Pending)]
        public void Merge_UiPlaceCountsAsDistanceZero()
        {
            var buffer = new SoundRequestBuffer(4);
            buffer.AddOneShot(At(_cueA, new Vector3(0.5f, 0f, 0f), 0.5f), Vector3.zero);
            buffer.AddOneShot(Ui(_cueA, 0.4f), Vector3.zero);

            Assert.AreEqual(1, buffer.OneShotCount);
            SoundRequest merged = buffer.GetOneShot(0);
            Assert.AreEqual(SoundPlaceKind.Ui, merged.Kind);
            Assert.AreEqual(0.5f, merged.Volume, 1e-6f);

            // A position request after a UI one never displaces it.
            buffer.AddOneShot(At(_cueA, Vector3.zero, 0.1f), Vector3.zero);
            Assert.AreEqual(SoundPlaceKind.Ui, buffer.GetOneShot(0).Kind);
        }

        [Test, Ignore(Pending)]
        public void Merge_UnitPlaceUsesTheUnitPosition()
        {
            var buffer = new SoundRequestBuffer(4);
            _unitObject.transform.position = new Vector3(1f, 0f, 1f);
            buffer.AddOneShot(At(_cueA, new Vector3(8f, 0f, 0f), 0.3f), Vector3.zero);
            buffer.AddOneShot(new SoundRequest { Cue = _cueA, Kind = SoundPlaceKind.Unit, Unit = _unitObject.transform, Volume = 0.2f }, Vector3.zero);

            Assert.AreEqual(1, buffer.OneShotCount);
            SoundRequest merged = buffer.GetOneShot(0);
            Assert.AreEqual(SoundPlaceKind.Unit, merged.Kind);
            Assert.AreSame(_unitObject.transform, merged.Unit);
            Assert.AreEqual(0.3f, merged.Volume, 1e-6f);
        }

        [Test, Ignore(Pending)]
        public void DifferentCue_KeepsItsOwnEntry_InOrderOfFirstRequest()
        {
            var buffer = new SoundRequestBuffer(4);
            buffer.AddOneShot(At(_cueA, new Vector3(3f, 0f, 0f), 0.5f), Vector3.zero);
            buffer.AddOneShot(At(_cueB, new Vector3(9f, 0f, 0f), 0.7f), Vector3.zero);
            buffer.AddOneShot(At(_cueA, new Vector3(4f, 0f, 0f), 0.6f), Vector3.zero);

            Assert.AreEqual(2, buffer.OneShotCount);
            SoundRequest first = buffer.GetOneShot(0);
            SoundRequest second = buffer.GetOneShot(1);
            Assert.AreSame(_cueA, first.Cue);
            Assert.AreEqual(0.6f, first.Volume, 1e-6f);
            Assert.AreEqual(new Vector3(3f, 0f, 0f), first.Position);
            Assert.AreSame(_cueB, second.Cue);
            Assert.AreEqual(0.7f, second.Volume, 1e-6f);
        }

        [Test, Ignore(Pending)]
        public void HandleBearingRequests_AreNeverMerged()
        {
            var buffer = new SoundRequestBuffer(4);
            for (int i = 0; i < 5; i++)
            {
                SoundRequest r = At(_cueA, new Vector3(i, 0f, 0f), 1f);
                r.Loop = true;
                r.Slot = i;
                r.Generation = 1;
                buffer.AddHandle(r);
            }
            // A one-shot of the same cue does not merge with them either.
            buffer.AddOneShot(At(_cueA, Vector3.zero, 1f), Vector3.zero);

            Assert.AreEqual(5, buffer.HandleCount);
            Assert.AreEqual(1, buffer.OneShotCount);
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(i, buffer.GetHandle(i).Slot);
        }

        [Test, Ignore(Pending)]
        public void CancelHandle_RemovesAPendingRequestOnly()
        {
            var buffer = new SoundRequestBuffer(4);
            SoundRequest r = At(_cueA, Vector3.zero, 1f);
            r.Slot = 3;
            r.Generation = 7;
            buffer.AddHandle(r);

            Assert.IsFalse(buffer.CancelHandle(3, 8));
            Assert.AreEqual(1, buffer.HandleCount);
            Assert.IsTrue(buffer.CancelHandle(3, 7));
            Assert.AreEqual(0, buffer.HandleCount);
            Assert.IsFalse(buffer.CancelHandle(3, 7));
        }

        [Test, Ignore(Pending)]
        public void Clear_EmptiesBothListsAndTheNextFrameMergesAfresh()
        {
            var buffer = new SoundRequestBuffer(4);
            buffer.AddOneShot(At(_cueA, new Vector3(1f, 0f, 0f), 0.9f), Vector3.zero);
            SoundRequest h = At(_cueB, Vector3.zero, 1f);
            h.Slot = 1;
            h.Generation = 1;
            buffer.AddHandle(h);

            buffer.Clear();
            Assert.AreEqual(0, buffer.OneShotCount);
            Assert.AreEqual(0, buffer.HandleCount);

            // Nothing of the previous frame leaks into the merge.
            buffer.AddOneShot(At(_cueA, new Vector3(5f, 0f, 0f), 0.2f), Vector3.zero);
            Assert.AreEqual(1, buffer.OneShotCount);
            SoundRequest merged = buffer.GetOneShot(0);
            Assert.AreEqual(0.2f, merged.Volume, 1e-6f);
            Assert.AreEqual(new Vector3(5f, 0f, 0f), merged.Position);
        }

        [Test, Ignore(Pending)]
        public void Frames_AfterWarmUp_AllocateNothing()
        {
            var buffer = new SoundRequestBuffer(16);
            Transform unit = _unitObject.transform;

            // Warm up the JIT, the dictionary and the call paths.
            for (int frame = 0; frame < 20; frame++)
                RunFrame(buffer, unit);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < 200; frame++)
                RunFrame(buffer, unit);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.AreEqual(0, after - before);
        }

        private void RunFrame(SoundRequestBuffer buffer, Transform unit)
        {
            for (int i = 0; i < 30; i++)
            {
                buffer.AddOneShot(At(_cueA, new Vector3(i, 0f, 0f), 0.5f), Vector3.zero);
                buffer.AddOneShot(At(_cueB, new Vector3(0f, 0f, i), 0.5f), Vector3.zero);
            }
            buffer.AddOneShot(new SoundRequest { Cue = _cueA, Kind = SoundPlaceKind.Unit, Unit = unit, Volume = 0.4f }, Vector3.zero);
            buffer.AddOneShot(Ui(_cueB, 0.4f), Vector3.zero);
            SoundRequest h = At(_cueA, Vector3.zero, 1f);
            h.Slot = 1;
            h.Generation = 1;
            buffer.AddHandle(h);
            buffer.CancelHandle(1, 1);
            buffer.AddHandle(h);
            for (int i = 0; i < buffer.OneShotCount; i++) buffer.GetOneShot(i);
            for (int i = 0; i < buffer.HandleCount; i++) buffer.GetHandle(i);
            buffer.Clear();
        }
    }
}
