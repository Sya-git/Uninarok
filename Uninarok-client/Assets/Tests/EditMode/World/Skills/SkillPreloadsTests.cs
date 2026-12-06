using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-12 (PLAN-0015 4.7, 6.1): os pedidos de preload de som dos efeitos das skills, no centro de som falso.
    // Teste primeiro: pending T4.2. O personagem sabe Bash e Magnum Break; Fire Bolt só aparece por um monstro ou por SKILL_ADD.
    [Ignore("pending T4.2")]
    public class SkillPreloadsTests
    {
        SkillRig _r;
        FakeSoundCentre _sound;
        SkillPreloads _pre;
        SoundCue _bash, _magnum, _fireBolt, _perBlow, _fireWallUnit;

        [SetUp]
        public void SetUp()
        {
            _bash = MomentsRig.Cue("bash");
            _magnum = MomentsRig.Cue("magnum");
            _fireBolt = MomentsRig.Cue("firebolt");
            _perBlow = MomentsRig.Cue("perblow");
            _fireWallUnit = MomentsRig.Cue("firewall unit");
            var db = new EffectDbBuilder()
                .Effect(1, Part("bash.str", cue: _bash))
                .Effect(2, Part("magnum.str", cue: _magnum), Part("magnum2.str"))
                .Effect(3, Part("firebolt.str", cue: _fireBolt))
                .Effect(4, Part("perblow.str", cue: _perBlow))
                .Effect(5, Part("firewall.str", cue: _fireWallUnit, loop: true))
                .Skill(Bash.Id, new RoleRef(SkillEffectRole.Hit, 1))
                .Skill(MagnumBreak.Id, new RoleRef(SkillEffectRole.Target, 2))
                .Skill(FireBolt.Id, new RoleRef(SkillEffectRole.Hit, 3))
                .PerBlow(4)
                .Ground(0x7F, 5)
                .Build();
            _r = new SkillRig(null, Bash, MagnumBreak);
            _sound = new FakeSoundCentre();
            _pre = new SkillPreloads(_sound);
            _pre.UseData(db);
        }

        [TearDown]
        public void TearDown() => _r.Dispose();

        OwnSkills Own => _r.Session.Skills;
        List<SoundCall> Preloads() => _sound.Calls.FindAll(c => c.Kind == SoundCallKind.Preload);
        List<SoundCall> Releases() => _sound.Calls.FindAll(c => c.Kind == SoundCallKind.Release);

        [Test]
        public void SkillPreloads_MapBegun_RequestsOnceWithTheCuesOfTheOwnSkills_ForTheMap()
        {
            _pre.OnMapBegun(Own);
            var calls = Preloads();
            Assert.AreEqual(1, calls.Count, "um só pedido");
            Assert.AreEqual(PreloadScope.Map, calls[0].Scope);
            CollectionAssert.Contains(calls[0].Cues, _bash);
            CollectionAssert.Contains(calls[0].Cues, _magnum);
            CollectionAssert.Contains(calls[0].Cues, _perBlow, "o efeito por golpe");
            CollectionAssert.Contains(calls[0].Cues, _fireWallUnit, "os efeitos de unidade de chão");
            CollectionAssert.DoesNotContain(calls[0].Cues, _fireBolt, "skill que o personagem não tem");
            Assert.AreEqual(0, Releases().Count);
        }

        [Test]
        public void SkillPreloads_SkillsChanged_NewVersion_ReleasesTheOldRequest_AndRequestsAgain()
        {
            _pre.OnMapBegun(Own);
            int version = Own.Version;
            _r.Rig.Client.Deliver(Add(FireBolt));
            Assert.AreNotEqual(version, Own.Version, "a lista mudou");

            _pre.OnSkillsChanged(Own);
            var calls = Preloads();
            Assert.AreEqual(2, calls.Count);
            CollectionAssert.Contains(calls[1].Cues, _fireBolt);
            CollectionAssert.Contains(calls[1].Cues, _bash);
            var releases = Releases();
            Assert.AreEqual(1, releases.Count);
            Assert.AreEqual(calls[0].Preload, releases[0].Preload, "o pedido antigo é o liberado");
        }

        [Test]
        public void SkillPreloads_SkillsChanged_SameVersion_RequestsNothing()
        {
            _pre.OnMapBegun(Own);
            _pre.OnSkillsChanged(Own);
            Assert.AreEqual(1, Preloads().Count);
            Assert.AreEqual(0, Releases().Count);
        }

        [Test]
        public void SkillPreloads_MonsterCast_RequestsTheCuesNotHeld_OncePerSkillPerMap()
        {
            _pre.OnMapBegun(Own);
            _sound.Clear();

            _pre.OnCastStart(FireBolt.Id);
            var calls = Preloads();
            Assert.AreEqual(1, calls.Count);
            Assert.AreEqual(PreloadScope.Map, calls[0].Scope);
            CollectionAssert.AreEqual(new[] { _fireBolt }, calls[0].Cues);

            _pre.OnCastStart(FireBolt.Id);
            Assert.AreEqual(1, Preloads().Count, "uma vez por skill por mapa");
        }

        [Test]
        public void SkillPreloads_CastOfAnOwnSkill_RequestsNothing_TheCuesAreHeld()
        {
            _pre.OnMapBegun(Own);
            _sound.Clear();
            _pre.OnCastStart(Bash.Id);
            Assert.AreEqual(0, Preloads().Count);
        }

        [Test]
        public void SkillPreloads_CastOfASkillWithoutRowOrCue_RequestsNothing()
        {
            _pre.OnMapBegun(Own);
            _sound.Clear();
            _pre.OnCastStart(9999);
            _pre.OnCastStart(Heal.Id);
            Assert.AreEqual(0, Preloads().Count);
        }

        [Test]
        public void SkillPreloads_MapEnded_ForgetsTheHandles_NothingStaysOpenAfterTheSwap()
        {
            _pre.OnMapBegun(Own);
            _pre.OnCastStart(FireBolt.Id);
            _sound.Clear();

            _pre.OnMapEnded();
            Assert.AreEqual(0, _sound.Calls.Count, "o centro de som libera o escopo do mapa; aqui só se esquece");

            _pre.OnMapBegun(Own);
            Assert.AreEqual(1, Preloads().Count, "o mapa novo pede de novo");
            Assert.AreEqual(0, Releases().Count, "e não libera o do mapa velho, que já não é nosso");

            _sound.Clear();
            _pre.OnCastStart(FireBolt.Id);
            Assert.AreEqual(1, Preloads().Count, "uma vez por skill por mapa: o mapa novo conta de novo");
        }

        [Test]
        public void SkillPreloads_SkillsChangedAfterMapEnded_DoesNotReleaseTheForgottenRequest()
        {
            _pre.OnMapBegun(Own);
            _pre.OnMapEnded();
            _sound.Clear();
            _r.Rig.Client.Deliver(Add(FireBolt));
            _pre.OnSkillsChanged(Own);
            Assert.AreEqual(0, Releases().Count);
        }
    }
}
