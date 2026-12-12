using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.Tests
{
    // TASKS-0017 T4.2 (SPEC-0017 FR-1, FR-3, FR-5, FR-6; PLAN-0017 4.3). Só os testes de preload usam o catálogo importado.
    public class UnitSoundsTests
    {
        const int Poring = 1002, Sword = 2;

        readonly List<Object> _created = new List<Object>();
        FakeSoundCentre _centre;
        SoundCategory _units;
        WeaponHitSounds _hits;
        UnitSounds _sounds;
        UnitView _view;

        [SetUp]
        public void SetUp()
        {
            _centre = new FakeSoundCentre();
            _units = New<SoundCategory>();
            _hits = New<WeaponHitSounds>();
            _hits.Rows[Sword].Sound = Cue();
            _hits.NonPlayerSound = Cue();
            _hits.BareSwing.Sound = Cue();
            _sounds = new UnitSounds(_centre, _units, _hits);
            _view = View(null);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
                if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        T New<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        SoundCue Cue() => New<SoundCue>();

        UnitView View(UnitLoader loader)
        {
            var view = UnitView.Create(loader, null);
            _created.Add(view.gameObject);
            return view;
        }

        void AssertPlayed(SoundCue cue, UnitView view)
        {
            Assert.That(_centre.Calls.Count, Is.EqualTo(1));
            var call = _centre.Calls[0];
            Assert.That(call.Kind, Is.EqualTo(SoundCallKind.PlayOn));
            Assert.That(call.Cue, Is.SameAs(cue));
            Assert.That(call.Unit, Is.SameAs(view.transform));
            Assert.That(call.Category, Is.SameAs(_units), "a categoria das unidades");
        }

        [Test]
        public void FrameEvent_Wav_PlaysOnTheUnit_InTheUnitsCategory()
        {
            var cue = Cue();
            cue.Category = New<SoundCategory>(); // a das unidades vale mais que a da cue
            _centre.Names["Poring_Move.WAV"] = cue;
            _sounds.OnFrameEvent(_view, "Poring_Move.WAV");
            AssertPlayed(cue, _view);
        }

        [Test]
        public void FrameEvent_NotAWav_IsIgnored()
        {
            _centre.Names["atk"] = Cue();
            _centre.Names["atk.txt"] = Cue();
            _sounds.OnFrameEvent(_view, "atk");
            _sounds.OnFrameEvent(_view, "atk.txt");
            Assert.That(_centre.Calls, Is.Empty);
        }

        [Test]
        public void FrameEvent_MissingWav_IsSilent()
        {
            _sounds.OnFrameEvent(_view, "spore_move.wav");
            Assert.That(_centre.Calls, Is.Empty);
        }

        [Test]
        public void PlayHit_PlaysTheRowOnTheTarget()
        {
            _sounds.PlayHit(_view, Sword);
            AssertPlayed(_hits.Rows[Sword].Sound, _view);
        }

        [Test]
        public void PlayHit_NonPlayer_UsesItsRow()
        {
            _sounds.PlayHit(_view, WeaponHitSounds.NonPlayer);
            AssertPlayed(_hits.NonPlayerSound, _view);
        }

        [Test]
        public void PlayHit_EmptyRow_NoTarget_OrNoTable_IsSilent()
        {
            _sounds.PlayHit(_view, Sword + 1);
            _sounds.PlayHit(_view, WeaponHitSounds.None);
            _sounds.PlayHit(null, Sword);
            var mute = new UnitSounds(_centre, _units, null);
            mute.PlayHit(_view, Sword);
            mute.PlayBareSwing(_view);
            Assert.That(_centre.Calls, Is.Empty);
        }

        [Test]
        public void PlayBareSwing_PlaysTheBareSwingCue()
        {
            _sounds.PlayBareSwing(_view);
            AssertPlayed(_hits.BareSwing.Sound, _view);
        }

        [Test]
        [Category("NeedsData")]
        public void Preload_AsksEachAnimationOncePerMap()
        {
            var source = AssetDatabaseUnitAssetSource.Create();
            if (source == null || source.Tables == null) Assert.Ignore("o catálogo de sprites não está importado");
            var loader = new UnitLoader(source);
            var first = View(loader);
            var second = View(loader);
            first.SetLook(UnitLook.ForJob(Poring));
            second.SetLook(UnitLook.ForJob(Poring));

            var expected = new List<SoundCue>();
            foreach (var name in first.AnimationOf(PartSlot.Body).Events)
            {
                if (!name.EndsWith(".wav", System.StringComparison.OrdinalIgnoreCase)) continue;
                var cue = Cue();
                _centre.Names[name] = cue;
                expected.Add(cue);
            }
            Assert.That(expected, Is.Not.Empty, "o poring nomeia sons");

            _sounds.Preload(first);
            _sounds.Preload(first);
            _sounds.Preload(second);
            Assert.That(_centre.Calls.Count, Is.EqualTo(1));
            Assert.That(_centre.Calls[0].Kind, Is.EqualTo(SoundCallKind.Preload));
            Assert.That(_centre.Calls[0].Scope, Is.EqualTo(PreloadScope.Map));
            Assert.That(_centre.Calls[0].Cues, Is.EquivalentTo(expected));

            _centre.Clear();
            _sounds.ForgetPreloads(); // outro mapa
            _sounds.Preload(second);
            Assert.That(_centre.Calls.Count, Is.EqualTo(1));
            Assert.That(_centre.Calls[0].Cues, Is.EquivalentTo(expected));
        }

        [Test]
        public void Playing_Allocates0Bytes()
        {
            var centre = new CountingCentre { Cue = Cue() };
            var sounds = new UnitSounds(centre, _units, _hits);
            // Os nomes saem de fora do delegado: um literal novo seria alocado na compilação dele, dentro da medição.
            string wav = "a.wav", atk = "atk";
            sounds.OnFrameEvent(_view, wav); // aquecimento
            sounds.OnFrameEvent(_view, atk);
            sounds.PlayHit(_view, Sword);
            sounds.PlayBareSwing(_view);
            sounds.Preload(_view);
            centre.Played = 0;

            Assert.That(() => System.GC.KeepAlive(new byte[64]), UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()); // controle: a medição enxerga uma alocação
            Assert.That(() =>
            {
                for (int i = 0; i < 100; i++)
                {
                    sounds.OnFrameEvent(_view, wav);
                    sounds.OnFrameEvent(_view, atk);
                    sounds.PlayHit(_view, Sword);
                    sounds.PlayBareSwing(_view);
                    sounds.Preload(_view);
                }
            }, new NUnit.Framework.Constraints.NotConstraint(UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()));
            Assert.That(centre.Played, Is.EqualTo(300));
        }

        // Só conta os PlayOn: o FakeSoundCentre aloca ao registrar as chamadas.
        sealed class CountingCentre : ISoundCentre
        {
            public SoundCue Cue;
            public int Played;

            public bool TryResolve(string name, out SoundCue cue) { cue = Cue; return true; }
            public void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f) => Played++;
            public void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f) { }
            public void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f) { }
            public SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public void Stop(SoundHandle handle) { }
            public bool IsPlaying(SoundHandle handle) => false;
            public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map) => default;
            public bool IsDone(PreloadHandle handle) => true;
            public Awaitable WaitAsync(PreloadHandle handle) => null;
            public void Release(PreloadHandle handle) { }
        }
    }
}
