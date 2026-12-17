using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;
using static Uninarok.World.Tests.EffectDbBuilder;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-8, FR-9 (plano §4.7): WorldSession.ApplyOptions leva as opções às regras do mundo.
    public sealed class WorldSessionOptionsTests
    {
        const int EffectId = 1;

        Rig _rig;
        FakeSkillEffects _fx;
        FakeSkillStage _stage;
        SkillSettings _settings;
        SoundCategory _category;
        CombatSettings _combat;
        readonly List<SkillEvent> _events = new List<SkillEvent>();

        [SetUp]
        public void SetUp()
        {
            _fx = new FakeSkillEffects();
            _stage = new FakeSkillStage();
            _settings = ScriptableObject.CreateInstance<SkillSettings>();
            _category = ScriptableObject.CreateInstance<SoundCategory>();
            _combat = ScriptableObject.CreateInstance<CombatSettings>();
            _settings.EffectsCategory = _category;
            var db = new EffectDbBuilder().Effect(EffectId, Part("bolt.str")).Skill(Bash.Id, new RoleRef(SkillEffectRole.Struck, EffectId)).Build();

            _rig = new Rig().ToInGame(OwnCharacterTests.Character(null));
            _rig.Session.UseSkills(_settings, db, new FakeSoundCentre());
            _rig.Session.UseCombat(_combat);
            _rig.Session.UseSkillView(_fx, _stage);
            _rig.Session.SkillEvent += (in SkillEvent e) => _events.Add(e);
            _rig.Client.Deliver(List(Bash));
            _rig.Client.Deliver(Stand(MonsterA, 152, 200));
            _stage.Place(_rig.Flow.Context.AccountId, new Vector3(150, 0, 200));
            _stage.Place(MonsterA, new Vector3(152, 0, 200));
        }

        [TearDown]
        public void TearDown()
        {
            _stage.Dispose();
            _rig.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_category);
            Object.DestroyImmediate(_combat);
        }

        uint Now => _rig.Clock.Now;

        void Run(int ms)
        {
            for (int t = 0; t < ms; t += FrameMs)
            {
                _rig.Local.AdvanceMs(FrameMs);
                _rig.Model.Advance(Now);
                _fx.Now = Now;
                _rig.Session.SkillTimeline.Advance(Now);
            }
        }

        void Bolt() => _rig.Client.Deliver(SkillTimelineRig.Damage(Bash, _rig.Flow.Context.AccountId, MonsterA, Now));

        [Test]
        public void EffectsLigado_OEfeitoDaSkillEPedido()
        {
            Bolt();
            Run(800);

            Assert.Greater(_fx.Started.Count, 0, "controle: com a opção ligada o efeito é pedido");
        }

        [Test]
        public void EffectsDesligado_OEfeitoNaoEPedido_EODanoSegue()
        {
            _rig.Session.Options.Set(GameOption.Effects, false);
            Assert.IsFalse(_rig.Session.SkillTimeline.Moments.EffectsEnabled);

            Bolt();
            Run(800);

            Assert.AreEqual(0, _fx.Started.Count, "nenhum efeito pedido");
            Assert.IsTrue(_events.Exists(e => e.Kind == SkillEventKind.Hit), "o acerto da skill segue");
        }

        [Test]
        public void Opcoes_ChegamAsRegras_AoCriarTimelinesEAoComecarOMapa()
        {
            var o = _rig.Session.Options;
            o.Set(GameOption.Miss, false);
            o.Set(GameOption.NoCtrl, true);
            o.Set(GameOption.NoShift, true);

            Assert.IsFalse(_rig.Session.Timeline.ShowMiss);
            Assert.IsTrue(_rig.Session.Combat.NoCtrl);
            Assert.IsTrue(_rig.Session.SkillUse.NoShift);

            _rig.Session.UseCombat(_combat);
            Assert.IsFalse(_rig.Session.Timeline.ShowMiss, "a linha do tempo nova nasce com a opção");

            _rig.Session.Combat.NoCtrl = false;
            _rig.Session.SkillUse.NoShift = false;
            _rig.Session.BeginMap(_rig.Grid);
            Assert.IsTrue(_rig.Session.Combat.NoCtrl, "BeginMap reaplica");
            Assert.IsTrue(_rig.Session.SkillUse.NoShift);
        }
    }
}
