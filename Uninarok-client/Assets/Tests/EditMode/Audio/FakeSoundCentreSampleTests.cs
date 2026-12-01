using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Audio.Testing;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-10, plan 4.11 and 6: a sample consumer driven against the fake centre, no audio, scene or clip.
    public sealed class FakeSoundCentreSampleTests
    {
        const string Pending = "pending T5.11";

        // The consumer under test: only knows ISoundCentre, as the code of later specs will.
        sealed class SampleConsumer
        {
            readonly ISoundCentre _centre;
            public SampleConsumer(ISoundCentre centre) { _centre = centre; }

            public bool Hit(string name, Transform unit)
            {
                if (!_centre.TryResolve(name, out var cue)) return false;
                _centre.PlayOn(cue, unit);
                return true;
            }

            public PreloadHandle Warm(IReadOnlyList<SoundCue> set) => _centre.Preload(set, PreloadScope.Map);
            public void Cool(PreloadHandle handle) => _centre.Release(handle);
        }

        readonly List<Object> _objects = new List<Object>();
        FakeSoundCentre _fake;
        SoundCategory _units;

        [SetUp]
        public void SetUp()
        {
            _fake = new FakeSoundCentre();
            _units = Make<SoundCategory>("units");
            _units.Id = "units";
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _objects.Count; i++)
                if (_objects[i] != null) Object.DestroyImmediate(_objects[i]);
            _objects.Clear();
        }

        T Make<T>(string name) where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            o.name = name;
            _objects.Add(o);
            return o;
        }

        SoundCue Cue(string name)
        {
            var cue = Make<SoundCue>(name);
            cue.Category = _units;
            return cue;
        }

        Transform Unit()
        {
            var go = new GameObject("unit");
            _objects.Add(go);
            return go.transform;
        }

        [Test, Ignore(Pending)]
        public void PlayOnUnit_RecordsCueUnitAndResolvedCategory()
        {
            var cue = Cue("poring_attack");
            _fake.Names["poring_attack.wav"] = cue;
            var unit = Unit();

            Assert.IsTrue(new SampleConsumer(_fake).Hit("PORING_ATTACK.WAV", unit));

            Assert.AreEqual(1, _fake.Calls.Count);
            var call = _fake.Calls[0];
            Assert.AreEqual(SoundCallKind.PlayOn, call.Kind);
            Assert.AreSame(cue, call.Cue);
            Assert.AreSame(unit, call.Unit);
            Assert.AreSame(_units, call.Category);
            Assert.IsFalse(call.HasHandle);
        }

        [Test, Ignore(Pending)]
        public void CategoryArgument_WinsOverTheCueCategory()
        {
            var cue = Cue("a");
            var other = Make<SoundCategory>("effects");
            _fake.PlayUi(cue, other, 0.5f);

            Assert.AreEqual(SoundCallKind.PlayUi, _fake.Calls[0].Kind);
            Assert.AreSame(other, _fake.Calls[0].Category);
            Assert.AreEqual(0.5f, _fake.Calls[0].Volume);
        }

        [Test, Ignore(Pending)]
        public void PlayAt_RecordsPosition()
        {
            var cue = Cue("a");
            _fake.PlayAt(cue, new Vector3(3f, 0f, 4f));

            Assert.AreEqual(SoundCallKind.PlayAt, _fake.Calls[0].Kind);
            Assert.AreEqual(new Vector3(3f, 0f, 4f), _fake.Calls[0].Position);
            Assert.AreSame(_units, _fake.Calls[0].Category);
        }

        [Test, Ignore(Pending)]
        public void UnknownName_ResolvesNothing_AndRecordsNothing()
        {
            Assert.IsFalse(new SampleConsumer(_fake).Hit("nope.wav", Unit()));
            Assert.AreEqual(0, _fake.Calls.Count);
        }

        [Test, Ignore(Pending)]
        public void Names_AnswersLookupsCaseAndSeparatorInsensitively()
        {
            var cue = Cue("a");
            _fake.Names["effect/a.wav"] = cue;

            Assert.IsTrue(_fake.TryResolve("EFFECT\\A.WAV", out var found));
            Assert.AreSame(cue, found);
            Assert.IsFalse(_fake.TryResolve("b.wav", out var none));
            Assert.IsNull(none);
        }

        [Test, Ignore(Pending)]
        public void PreloadThenRelease_AreRecordedInOrder_WithACopyOfTheSet()
        {
            var a = Cue("a");
            var b = Cue("b");
            var set = new List<SoundCue> { a, b };
            var consumer = new SampleConsumer(_fake);

            var handle = consumer.Warm(set);
            set.Clear();
            consumer.Cool(handle);

            Assert.AreEqual(2, _fake.Calls.Count);
            Assert.AreEqual(SoundCallKind.Preload, _fake.Calls[0].Kind);
            Assert.AreEqual(handle, _fake.Calls[0].Preload);
            Assert.AreEqual(PreloadScope.Map, _fake.Calls[0].Scope);
            CollectionAssert.AreEqual(new[] { a, b }, _fake.Calls[0].Cues);
            Assert.AreEqual(SoundCallKind.Release, _fake.Calls[1].Kind);
            Assert.AreEqual(handle, _fake.Calls[1].Preload);
        }

        [Test, Ignore(Pending)]
        public void PlayThenPreload_KeepCallOrderAcrossKinds()
        {
            var cue = Cue("a");
            var unit = Unit();
            _fake.PlayOn(cue, unit);
            var h = _fake.Preload(new[] { cue }, PreloadScope.Session);
            _fake.Release(h);

            Assert.AreEqual(SoundCallKind.PlayOn, _fake.Calls[0].Kind);
            Assert.AreEqual(SoundCallKind.Preload, _fake.Calls[1].Kind);
            Assert.AreEqual(PreloadScope.Session, _fake.Calls[1].Scope);
            Assert.AreEqual(SoundCallKind.Release, _fake.Calls[2].Kind);
        }

        [Test, Ignore(Pending)]
        public void PreloadsDone_DrivesIsDone()
        {
            var h = _fake.Preload(new[] { Cue("a") });

            Assert.IsTrue(_fake.IsDone(h));
            _fake.PreloadsDone = false;
            Assert.IsFalse(_fake.IsDone(h));
        }

        [Test, Ignore(Pending)]
        public void PreloadsDone_DrivesWaitAsync()
        {
            var h = _fake.Preload(new[] { Cue("a") });

            Assert.IsTrue(_fake.WaitAsync(h).GetAwaiter().IsCompleted);
            _fake.PreloadsDone = false;
            Assert.IsFalse(_fake.WaitAsync(h).GetAwaiter().IsCompleted);
        }

        [Test, Ignore(Pending)]
        public void StartCalls_AreRecordedWithHandleAndLoop_AndStopWithTheSameHandle()
        {
            var cue = Cue("a");
            var unit = Unit();

            var h1 = _fake.StartOn(cue, unit, true);
            var h2 = _fake.StartUi(cue, false);
            var h3 = _fake.StartAt(cue, new Vector3(1f, 0f, 2f), true);
            Assert.IsTrue(h1.IsValid && h2.IsValid && h3.IsValid);
            Assert.AreNotEqual(h1, h2);
            Assert.IsTrue(_fake.IsPlaying(h1));
            _fake.Stop(h1);
            Assert.IsFalse(_fake.IsPlaying(h1));

            Assert.AreEqual(SoundCallKind.StartOn, _fake.Calls[0].Kind);
            Assert.IsTrue(_fake.Calls[0].HasHandle);
            Assert.IsTrue(_fake.Calls[0].Loop);
            Assert.AreEqual(h1, _fake.Calls[0].Handle);
            Assert.AreEqual(SoundCallKind.StartUi, _fake.Calls[1].Kind);
            Assert.IsFalse(_fake.Calls[1].Loop);
            Assert.AreEqual(SoundCallKind.StartAt, _fake.Calls[2].Kind);
            Assert.AreEqual(new Vector3(1f, 0f, 2f), _fake.Calls[2].Position);
            Assert.AreEqual(SoundCallKind.Stop, _fake.Calls[3].Kind);
            Assert.IsTrue(_fake.Calls[3].HasHandle);
            Assert.AreEqual(h1, _fake.Calls[3].Handle);
        }

        [Test, Ignore(Pending)]
        public void Clear_EmptiesTheCallList()
        {
            _fake.PlayUi(Cue("a"));
            _fake.Clear();

            Assert.AreEqual(0, _fake.Calls.Count);
        }
    }
}
