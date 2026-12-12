using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.Sprites;
using Uninarok.Units.Editor;
using Object = UnityEngine.Object;

namespace Uninarok.Units.Tests
{
    // TASKS-0017 T1.2 (SPEC-0017 FR-1, FR-2, FR-3; PLAN-0017 4.2) sobre o catálogo importado, avançado à mão. Os eventos dos
    // dados são trocados em cópias das animações: cada parte emite o próprio nome.
    [Category("NeedsData")]
    public class UnitViewSoundEventTests
    {
        AssetDatabaseUnitAssetSource _source;
        UnitView _view;
        readonly List<SpriteAnimation> _copies = new List<SpriteAnimation>();
        readonly List<string> _events = new List<string>();

        [SetUp]
        public void SetUp()
        {
            UnitSystem.ResetForTests();
            _source = UnitTestData.CatalogOrIgnore();
            _view = UnitView.Create(new UnitLoader(_source), null);
            _events.Clear();
            _view.FrameEvent += (_, name) => _events.Add(name);
        }

        [TearDown]
        public void TearDown()
        {
            if (_view != null) Object.DestroyImmediate(_view.gameObject);
            foreach (var copy in _copies) Object.DestroyImmediate(copy);
            _copies.Clear();
            UnitSystem.ResetForTests();
        }

        void Step(float ms, float cameraYaw = 0f) => UnitSystem.StepOne(_view, ms / 1000f, Quaternion.Euler(50f, cameraYaw, 0f));

        // Troca as animações carregadas por cópias em que os quadros escolhidos (índice dentro da ação) emitem o nome da parte.
        void Inject(Func<int, bool> at)
        {
            for (int i = 0; i < UnitParts.SlotCount; i++)
            {
                var original = _view.Parts.Animations[i];
                if (original == null) continue;
                var copy = Object.Instantiate(original);
                _copies.Add(copy);
                copy.Events = new[] { ((PartSlot)i).ToString() };
                for (int f = 0; f < copy.Frames.Length; f++) copy.Frames[f].EventId = -1;
                foreach (var action in copy.Actions)
                    for (int f = 0; f < action.FrameCount; f++)
                        if (at(f)) copy.Frames[action.FirstFrame + f].EventId = 0;
                _view.Parts.Animations[i] = copy;
            }
        }

        SpriteAnimation.ActionData ActionOf(PartSlot slot, PcAnimation animation)
        {
            var data = _view.AnimationOf(slot);
            Assert.That(data.TryGetAction((int)animation, 0, SpriteMissingAction.DrawNothing, out int unique), Is.True, $"{slot} {animation}");
            return data.Actions[unique];
        }

        // As partes desenhadas que têm a ação.
        List<PartSlot> DrawnParts(PcAnimation animation)
        {
            var parts = new List<PartSlot>();
            foreach (var p in _view.Placements)
                if (_view.AnimationOf(p.Slot).TryGetAction((int)animation, 0, SpriteMissingAction.DrawNothing, out _))
                    parts.Add(p.Slot);
            return parts;
        }

        int CountOf(PartSlot slot) => _events.FindAll(e => e == slot.ToString()).Count;

        [Test]
        public void UnitView_EveryDrawnPart_Emits()
        {
            _view.SetLook(UnitTestData.Swordsman());
            _view.Play(PcAnimation.Attack1, PlayMode.OnceHold);
            Inject(f => f == 0);
            Step(0f);
            var parts = DrawnParts(PcAnimation.Attack1);
            Assert.That(parts, Is.SupersetOf(new[] { PartSlot.Body, PartSlot.Head, PartSlot.HeadTop, PartSlot.Garment, PartSlot.Weapon, PartSlot.Shield }));
            foreach (var slot in parts) Assert.That(CountOf(slot), Is.EqualTo(1), slot.ToString());
            Assert.That(_events.Count, Is.EqualTo(parts.Count));
        }

        [Test]
        public void UnitView_ThreeCycles_ThreeEvents()
        {
            _view.SetLook(UnitTestData.Swordsman());
            _view.Play(PcAnimation.Walk);
            Inject(f => f == 2);
            var body = ActionOf(PartSlot.Body, PcAnimation.Walk);
            Step(0f);
            var parts = DrawnParts(PcAnimation.Walk);
            // Até a última posição do terceiro ciclo, em passos de um quarto de quadro.
            for (int i = 0; i < 4 * 3 * body.FrameCount - 2; i++) Step(body.FrameMs / 4f);
            foreach (var slot in parts)
            {
                int perCycle = 0, count = ActionOf(slot, PcAnimation.Walk).FrameCount;
                for (int f = 0; f < body.FrameCount; f++)
                    if (f % count == 2) perCycle++;
                Assert.That(CountOf(slot), Is.EqualTo(3 * perCycle), slot.ToString());
            }
            Assert.That(CountOf(PartSlot.Body), Is.EqualTo(3));
        }

        [Test]
        public void UnitView_SkippedFrame_Emits_AndStandingOnTheLastDoesNot()
        {
            _view.SetLook(UnitTestData.Swordsman());
            _view.PlayFor(PcAnimation.Attack1, 600, PlayMode.OnceEnd);
            Inject(f => f == 2);
            int endedAt = -1;
            _view.AnimationEnded += _ => endedAt = _events.Count;
            Step(0f);
            Assert.That(_events, Is.Empty);
            Step(1000f); // todos os quadros num só passo
            Assert.That(CountOf(PartSlot.Body), Is.EqualTo(1));
            Assert.That(CountOf(PartSlot.Weapon), Is.EqualTo(1));
            Assert.That(endedAt, Is.EqualTo(_events.Count), "os eventos saem antes de AnimationEnded");
            _events.Clear();
            for (int i = 0; i < 10; i++) Step(200f);
            Assert.That(_events, Is.Empty, "parado no último quadro");
        }

        [Test]
        public void UnitView_TurningAndChangingTheLook_DoNotRepeat()
        {
            var look = UnitTestData.Swordsman();
            _view.SetLook(look);
            _view.Play(PcAnimation.Walk);
            Inject(_ => true);
            float ms = ActionOf(PartSlot.Body, PcAnimation.Walk).FrameMs;
            Step(0f);
            Step(1.5f * ms);
            _events.Clear();

            _view.Facing = UninarokDirection.East;
            Step(0f);
            Step(0f, 90f); // a câmera
            Assert.That(_events, Is.Empty, "virar");

            look.Weapon = 1;
            look.WeaponItem = 1201;
            _view.SetLook(look);
            Inject(_ => true);
            Step(0f, 90f);
            Assert.That(_events, Is.Empty, "trocar o visual");

            Step(ms, 90f);
            Assert.That(CountOf(PartSlot.Body), Is.EqualTo(1), "o próximo quadro segue emitindo");
        }

        [Test]
        public void UnitView_Idle_EmitsOnlyOnEntry_ButAnAnimatedHeadgearEveryTick()
        {
            _view.SetLook(UnitTestData.Swordsman());
            _view.Play(PcAnimation.Idle);
            Inject(_ => true);
            AnimateIdle(PartSlot.HeadTop);
            float ms = ActionOf(PartSlot.Body, PcAnimation.Idle).FrameMs;
            Step(0f);
            Assert.That(CountOf(PartSlot.Body), Is.EqualTo(1));
            Assert.That(CountOf(PartSlot.Head), Is.EqualTo(1));
            Assert.That(CountOf(PartSlot.HeadTop), Is.EqualTo(1));
            _events.Clear();

            // Grupos de dois quadros com evento no primeiro: um a cada dois ticks.
            Step(1.5f * ms);
            for (int i = 0; i < 3; i++) Step(ms);
            Assert.That(CountOf(PartSlot.HeadTop), Is.EqualTo(2), "ticks 2 e 4");
            Assert.That(_events.Count, Is.EqualTo(2), "as outras partes, paradas, não emitem");

            _events.Clear();
            Step(2f * ms);
            Assert.That(CountOf(PartSlot.HeadTop), Is.EqualTo(1), "dois ticks num passo: só o 6");

            _events.Clear();
            _view.HeadFacing = HeadFacing.Left;
            Step(0f);
            Assert.That(_events, Is.Empty, "virar a cabeça");
        }

        // Dá à parte seis quadros nas ações de parado (dois por direção da cabeça), com evento no primeiro de cada grupo.
        void AnimateIdle(PartSlot slot)
        {
            var data = _view.AnimationOf(slot); // a cópia de Inject
            var frames = new List<SpriteAnimation.FrameData>(data.Frames);
            for (int direction = 0; direction < SpriteAnimation.Directions; direction++)
            {
                if (!data.TryGetAction((int)PcAnimation.Idle, direction, SpriteMissingAction.DrawNothing, out int unique)) continue;
                var action = data.Actions[unique];
                var first = frames[action.FirstFrame];
                action.FirstFrame = frames.Count;
                action.FrameCount = 6;
                data.Actions[unique] = action;
                for (int f = 0; f < 6; f++)
                {
                    first.EventId = (short)(f % 2 == 0 ? 0 : -1);
                    frames.Add(first);
                }
            }
            data.Frames = frames.ToArray();
        }

        [Test]
        public void UnitView_PlayFrozen_EmitsThePoseOnce()
        {
            _view.SetLook(UnitTestData.Swordsman());
            _view.PlayFrozen(PcAnimation.Cast, 0);
            Inject(f => f == 0);
            Step(0f);
            Assert.That(CountOf(PartSlot.Body), Is.EqualTo(1));
            _events.Clear();
            Step(5000f);
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void UnitView_PartsLoaded_AndAnimationOf()
        {
            int loaded = 0;
            _view.PartsLoaded += v =>
            {
                Assert.That(v.AnimationOf(PartSlot.Body), Is.Not.Null);
                loaded++;
            };
            Assert.That(_view.AnimationOf(PartSlot.Body), Is.Null);
            _view.SetLook(UnitLook.ForJob(1002));
            Assert.That(loaded, Is.EqualTo(1));
            Assert.That(_view.AnimationOf(PartSlot.Head), Is.Null);
        }
    }
}
